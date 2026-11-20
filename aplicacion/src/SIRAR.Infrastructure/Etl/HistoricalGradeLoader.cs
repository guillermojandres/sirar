using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NpgsqlTypes;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Etl;

// validated csv rows -> staging -> dw dimensions and facts
public sealed class HistoricalGradeLoader(
    SirarDbContext db,
    SqlExecutor sql,
    EtlOptions options,
    ILogger<HistoricalGradeLoader> logger) : IHistoricalGradeLoader
{
    public async Task<HistoricalLoadResult> LoadAsync(HistoricalGradeRow[] rows, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await sql.ExecuteAsync("""
            CREATE TEMP TABLE IF NOT EXISTS staging_notas_historicas (
                carnet_hash VARCHAR(64), cohorte INT, codigo_carrera VARCHAR(20),
                codigo_ciclo VARCHAR(10), codigo_modulo VARCHAR(15), nota_final NUMERIC(4,2), estado VARCHAR(15)
            ) ON COMMIT DROP
            """, cancellationToken);

        // binary copy: allowed on managed postgres such as neon
        var connection = await sql.GetOpenConnectionAsync(cancellationToken);
        await using (var importer = await connection.BeginBinaryImportAsync(
            "COPY staging_notas_historicas FROM STDIN (FORMAT BINARY)", cancellationToken))
        {
            foreach (var row in rows)
            {
                await importer.StartRowAsync(cancellationToken);
                await importer.WriteAsync(Hash(row.Carnet), NpgsqlDbType.Varchar, cancellationToken);
                await importer.WriteAsync(row.Cohort, NpgsqlDbType.Integer, cancellationToken);
                await importer.WriteAsync(row.CareerCode, NpgsqlDbType.Varchar, cancellationToken);
                await importer.WriteAsync(row.CycleCode, NpgsqlDbType.Varchar, cancellationToken);
                await importer.WriteAsync(row.ModuleCode, NpgsqlDbType.Varchar, cancellationToken);
                await importer.WriteAsync(row.Grade, NpgsqlDbType.Numeric, cancellationToken);
                await importer.WriteAsync(row.Status, NpgsqlDbType.Varchar, cancellationToken);
            }

            await importer.CompleteAsync(cancellationToken);
        }

        await sql.ExecuteAsync("""
            INSERT INTO dw.dim_estudiante (carnet_hash, cohorte)
            SELECT DISTINCT ON (carnet_hash) carnet_hash, cohorte FROM staging_notas_historicas
            ON CONFLICT (carnet_hash) DO NOTHING
            """, cancellationToken);

        await sql.ExecuteAsync("""
            INSERT INTO dw.dim_tiempo (anio, ciclo_codigo, ciclo_numero)
            SELECT DISTINCT split_part(codigo_ciclo, '-', 1)::int, codigo_ciclo, split_part(codigo_ciclo, '-', 2)::int
            FROM staging_notas_historicas
            ON CONFLICT (ciclo_codigo) DO NOTHING
            """, cancellationToken);

        var loaded = await sql.ExecuteAsync("""
            INSERT INTO dw.fact_rendimiento (estudiante_key, modulo_key, tiempo_key, carrera_key, nota_final, es_aprobado, es_reprobado, es_retirado)
            SELECT DISTINCT ON (de.estudiante_key, dm.modulo_key, dt.tiempo_key)
                   de.estudiante_key, dm.modulo_key, dt.tiempo_key, dc.carrera_key, s.nota_final,
                   CASE WHEN s.estado = 'APROBADO' THEN 1 ELSE 0 END,
                   CASE WHEN s.estado = 'REPROBADO' THEN 1 ELSE 0 END,
                   CASE WHEN s.estado = 'RETIRADO' THEN 1 ELSE 0 END
            FROM staging_notas_historicas s
            JOIN dw.dim_estudiante de ON de.carnet_hash = s.carnet_hash
            JOIN dw.dim_modulo dm ON dm.codigo = s.codigo_modulo
            JOIN dw.dim_tiempo dt ON dt.ciclo_codigo = s.codigo_ciclo
            JOIN dw.dim_carrera dc ON dc.codigo = s.codigo_carrera
            ON CONFLICT (estudiante_key, modulo_key, tiempo_key) DO UPDATE SET
                nota_final = EXCLUDED.nota_final, es_aprobado = EXCLUDED.es_aprobado,
                es_reprobado = EXCLUDED.es_reprobado, es_retirado = EXCLUDED.es_retirado
            """, cancellationToken);

        await DwMaintenance.RefreshSummaryAsync(sql, cancellationToken);
        var totalFacts = await DwMaintenance.CountFactsAsync(sql, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Historical load: {Loaded} facts upserted, {Total} total", loaded, totalFacts);
        return new HistoricalLoadResult(loaded, totalFacts);
    }

    private string Hash(string carnet)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(options.HashSalt + carnet));
        return Convert.ToHexStringLower(bytes);
    }
}
