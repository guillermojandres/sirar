using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Etl;

public sealed class EtlOptions
{
    public string HashSalt { get; set; } = string.Empty;
}

// oltp -> dw synchronization
public sealed class EtlService(
    SirarDbContext db,
    SqlExecutor sql,
    CurriculumGraphService graphService,
    ParameterService parameterService,
    EtlOptions options,
    ILogger<EtlService> logger) : IEtlService
{
    public async Task<EtlResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var watch = Stopwatch.StartNew();
        var settings = await parameterService.GetSettingsAsync(cancellationToken);
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var careers = await sql.ExecuteAsync("""
            INSERT INTO dw.dim_carrera (codigo, nombre)
            SELECT codigo, nombre FROM carrera
            ON CONFLICT (codigo) DO UPDATE SET nombre = EXCLUDED.nombre
            """, cancellationToken);

        var cycles = await sql.ExecuteAsync("""
            INSERT INTO dw.dim_tiempo (anio, ciclo_codigo, ciclo_numero)
            SELECT split_part(codigo, '-', 1)::int, codigo, split_part(codigo, '-', 2)::int FROM cicloacademico
            ON CONFLICT (ciclo_codigo) DO NOTHING
            """, cancellationToken);

        // dependents computed with the B1 graph
        var modules = 0;
        foreach (var module in snapshot.Modules)
        {
            modules += await sql.ExecuteAsync("""
                INSERT INTO dw.dim_modulo (codigo, nombre, creditos, cantidad_dependientes)
                VALUES (@code, @name, @credits, @dependents)
                ON CONFLICT (codigo) DO UPDATE SET nombre = EXCLUDED.nombre, creditos = EXCLUDED.creditos,
                    cantidad_dependientes = EXCLUDED.cantidad_dependientes
                """, cancellationToken,
                new NpgsqlParameter("code", module.Code),
                new NpgsqlParameter("name", module.Name),
                new NpgsqlParameter("credits", module.Credits),
                new NpgsqlParameter("dependents", snapshot.Graph.CountReachable(module.Code)));
        }

        // pseudonymized students
        var students = await sql.ExecuteAsync("""
            INSERT INTO dw.dim_estudiante (carnet_hash, cohorte)
            SELECT encode(sha256(convert_to(@salt || carnet, 'UTF8')), 'hex'), cohorte FROM estudiante
            ON CONFLICT (carnet_hash) DO UPDATE SET cohorte = EXCLUDED.cohorte
            """, cancellationToken, new NpgsqlParameter("salt", options.HashSalt));

        var oltpFacts = await sql.ExecuteAsync("""
            INSERT INTO dw.fact_rendimiento (estudiante_key, modulo_key, tiempo_key, carrera_key, nota_final, es_aprobado, es_reprobado, es_retirado)
            SELECT de.estudiante_key, dm.modulo_key, dt.tiempo_key, dc.carrera_key,
                   CASE WHEN g.estado_evaluacion = 'RETIRADO' THEN 0 ELSE COALESCE(g.nota_final, 0) END,
                   CASE WHEN g.estado_evaluacion <> 'RETIRADO' AND g.nota_final >= @minGrade THEN 1 ELSE 0 END,
                   CASE WHEN g.estado_evaluacion <> 'RETIRADO' AND COALESCE(g.nota_final, 0) < @minGrade THEN 1 ELSE 0 END,
                   CASE WHEN g.estado_evaluacion = 'RETIRADO' THEN 1 ELSE 0 END
            FROM inscripcion i
            JOIN calificacion g ON g.inscripcion_id = i.inscripcion_id
            JOIN estudiante e ON e.estudiante_id = i.estudiante_id
            JOIN carrera c ON c.carrera_id = e.carrera_id
            JOIN modulo m ON m.modulo_id = i.modulo_id
            JOIN cicloacademico ca ON ca.ciclo_id = i.ciclo_id
            JOIN dw.dim_estudiante de ON de.carnet_hash = encode(sha256(convert_to(@salt || e.carnet, 'UTF8')), 'hex')
            JOIN dw.dim_modulo dm ON dm.codigo = m.codigo
            JOIN dw.dim_tiempo dt ON dt.ciclo_codigo = ca.codigo
            JOIN dw.dim_carrera dc ON dc.codigo = c.codigo
            WHERE g.estado_evaluacion <> 'CURSANDO'
            ON CONFLICT (estudiante_key, modulo_key, tiempo_key) DO UPDATE SET
                nota_final = EXCLUDED.nota_final, es_aprobado = EXCLUDED.es_aprobado,
                es_reprobado = EXCLUDED.es_reprobado, es_retirado = EXCLUDED.es_retirado, carrera_key = EXCLUDED.carrera_key
            """, cancellationToken,
            new NpgsqlParameter("minGrade", settings.MinimumGrade),
            new NpgsqlParameter("salt", options.HashSalt));

        await DwMaintenance.RefreshSummaryAsync(sql, cancellationToken);
        var totalFacts = await DwMaintenance.CountFactsAsync(sql, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        watch.Stop();

        logger.LogInformation("ETL finished: {OltpFacts} oltp facts, {TotalFacts} total", oltpFacts, totalFacts);
        return new EtlResult(careers, cycles, modules, students, oltpFacts, totalFacts, watch.ElapsedMilliseconds);
    }
}

internal static class DwMaintenance
{
    public static async Task RefreshSummaryAsync(SqlExecutor sql, CancellationToken cancellationToken)
    {
        var hasView = await sql.ScalarAsync<bool>("SELECT to_regclass('dw.mv_resumen_rendimiento') IS NOT NULL", cancellationToken);
        if (hasView)
        {
            await sql.ExecuteAsync("REFRESH MATERIALIZED VIEW dw.mv_resumen_rendimiento", cancellationToken);
        }
    }

    public static Task<int> CountFactsAsync(SqlExecutor sql, CancellationToken cancellationToken) =>
        sql.ScalarAsync<int>("SELECT COUNT(*)::int FROM dw.fact_rendimiento", cancellationToken);
}
