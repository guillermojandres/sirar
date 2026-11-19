using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Etl;

public sealed class EtlOptions
{
    public string CsvPath { get; set; } = "data/notas_historicas.csv";
    public string HashSalt { get; set; } = string.Empty;
}

public sealed class EtlService(
    SirarDbContext db,
    SqlExecutor sql,
    CurriculumGraphService graphService,
    ParameterService parameterService,
    EtlOptions options,
    ILogger<EtlService> logger) : IEtlService
{
    private sealed record CsvRow(string CarnetHash, int Cohort, string CareerCode, string CycleCode, string ModuleCode, decimal Grade, string Status);

    public async Task<EtlResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var watch = Stopwatch.StartNew();
        var settings = await parameterService.GetSettingsAsync(cancellationToken);
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        var salt = new NpgsqlParameter("salt", options.HashSalt);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // load dimensions from oltp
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
            """, cancellationToken, salt);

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

        var careerCodes = await sql.QueryAsync("SELECT codigo FROM dw.dim_carrera", r => r.GetString(0), cancellationToken);
        var (rows, rejected) = ReadCsv(snapshot, careerCodes, settings.MinimumGrade);
        var csvFacts = rows.Length == 0 ? 0 : await LoadCsvAsync(rows, cancellationToken);

        var hasView = await sql.ScalarAsync<bool>("SELECT to_regclass('dw.mv_resumen_rendimiento') IS NOT NULL", cancellationToken);
        if (hasView)
        {
            await sql.ExecuteAsync("REFRESH MATERIALIZED VIEW dw.mv_resumen_rendimiento", cancellationToken);
        }

        var totalFacts = await sql.ScalarAsync<int>("SELECT COUNT(*)::int FROM dw.fact_rendimiento", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        watch.Stop();

        logger.LogInformation("ETL finished: {OltpFacts} oltp facts, {CsvFacts} csv facts, {Rejected} rejected", oltpFacts, csvFacts, rejected);
        return new EtlResult(careers, cycles, modules, students, oltpFacts, csvFacts, rejected, totalFacts, watch.ElapsedMilliseconds);
    }

    private (CsvRow[] Rows, int Rejected) ReadCsv(CurriculumSnapshot snapshot, string[] careerCodes, decimal minimumGrade)
    {
        var path = ResolvePath(options.CsvPath);
        if (path is null)
        {
            logger.LogWarning("CSV file not found at {Path}", options.CsvPath);
            return ([], 0);
        }

        var rows = new List<CsvRow>();
        var rejected = 0;
        foreach (var line in File.ReadLines(path).Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var row = ParseRow(line, snapshot, careerCodes, minimumGrade);
            if (row is null) rejected++;
            else rows.Add(row);
        }

        return ([.. rows], rejected);
    }

    // data quality rules from the csv spec
    private CsvRow? ParseRow(string line, CurriculumSnapshot snapshot, string[] careerCodes, decimal minimumGrade)
    {
        var parts = line.Split(',');
        if (parts.Length < 7)
        {
            return null;
        }

        var carnet = parts[0].Trim();
        var careerCode = parts[2].Trim();
        var cycleCode = parts[3].Trim();
        var moduleCode = parts[4].Trim().ToUpperInvariant();
        var status = parts[6].Trim().ToUpperInvariant();

        if (carnet.Length == 0
            || !int.TryParse(parts[1], out var cohort)
            || !decimal.TryParse(parts[5], NumberStyles.Number, CultureInfo.InvariantCulture, out var grade)
            || grade is < 0 or > 10
            || cycleCode.Length < 7
            || !snapshot.ByCode.Contains(moduleCode)
            || Array.IndexOf(careerCodes, careerCode) < 0
            || status is not (GradeStatus.Approved or GradeStatus.Failed or GradeStatus.Withdrawn))
        {
            return null;
        }

        if (status == GradeStatus.Withdrawn)
        {
            grade = 0;
        }
        else
        {
            status = grade >= minimumGrade ? GradeStatus.Approved : GradeStatus.Failed;
        }

        return new CsvRow(Hash(carnet), cohort, careerCode, cycleCode, moduleCode, grade, status);
    }

    private async Task<int> LoadCsvAsync(CsvRow[] rows, CancellationToken cancellationToken)
    {
        await sql.ExecuteAsync("""
            CREATE TEMP TABLE IF NOT EXISTS staging_notas_historicas (
                carnet_hash VARCHAR(64), cohorte INT, codigo_carrera VARCHAR(20),
                codigo_ciclo VARCHAR(10), codigo_modulo VARCHAR(15), nota_final NUMERIC(4,2), estado VARCHAR(15)
            ) ON COMMIT DROP
            """, cancellationToken);

        var connection = await sql.GetOpenConnectionAsync(cancellationToken);
        await using (var importer = await connection.BeginBinaryImportAsync(
            "COPY staging_notas_historicas FROM STDIN (FORMAT BINARY)", cancellationToken))
        {
            foreach (var row in rows)
            {
                await importer.StartRowAsync(cancellationToken);
                await importer.WriteAsync(row.CarnetHash, NpgsqlDbType.Varchar, cancellationToken);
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

        return await sql.ExecuteAsync("""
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
    }

    private string Hash(string carnet)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(options.HashSalt + carnet));
        return Convert.ToHexStringLower(bytes);
    }

    private static string? ResolvePath(string path)
    {
        if (File.Exists(path))
        {
            return path;
        }

        var fromBase = Path.Combine(AppContext.BaseDirectory, path);
        return File.Exists(fromBase) ? fromBase : null;
    }
}
