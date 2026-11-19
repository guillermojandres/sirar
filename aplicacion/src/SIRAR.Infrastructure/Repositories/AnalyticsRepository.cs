using Npgsql;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Repositories;

// reads the dw star schema
public sealed class AnalyticsRepository(SqlExecutor sql) : IAnalyticsRepository
{
    public Task<ApprovalRateRow[]> GetApprovalRatesAsync(CancellationToken cancellationToken = default) =>
        sql.QueryAsync("""
            SELECT m.codigo, m.nombre,
                   COUNT(*)::int AS total,
                   SUM(f.es_aprobado)::int AS aprobados,
                   SUM(f.es_reprobado)::int AS reprobados,
                   ROUND(SUM(f.es_aprobado)::numeric * 100 / NULLIF(COUNT(*), 0), 2) AS tasa
            FROM dw.fact_rendimiento f
            JOIN dw.dim_modulo m ON m.modulo_key = f.modulo_key
            GROUP BY m.codigo, m.nombre
            ORDER BY m.codigo
            """,
            r => new ApprovalRateRow(r.GetString(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4), r.IsDBNull(5) ? 0 : r.GetDecimal(5)),
            cancellationToken);

    public Task<CohortAverageRow[]> GetCohortAveragesAsync(CancellationToken cancellationToken = default) =>
        sql.QueryAsync("""
            SELECT e.cohorte, t.ciclo_codigo,
                   ROUND(AVG(f.nota_final), 2) AS promedio,
                   COUNT(*)::int AS total
            FROM dw.fact_rendimiento f
            JOIN dw.dim_estudiante e ON e.estudiante_key = f.estudiante_key
            JOIN dw.dim_tiempo t ON t.tiempo_key = f.tiempo_key
            WHERE f.es_retirado = 0
            GROUP BY e.cohorte, t.ciclo_codigo
            ORDER BY e.cohorte, t.ciclo_codigo
            """,
            r => new CohortAverageRow(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetInt32(3)),
            cancellationToken);

    public Task<BottleneckRow[]> GetBottlenecksAsync(decimal minFailureRate, int minDependents, CancellationToken cancellationToken = default) =>
        sql.QueryAsync("""
            WITH rates AS (
                SELECT m.codigo, m.nombre, m.cantidad_dependientes AS dependientes,
                       COUNT(*)::int AS total,
                       ROUND(SUM(f.es_reprobado)::numeric * 100 / NULLIF(COUNT(*), 0), 2) AS tasa_reprobacion
                FROM dw.fact_rendimiento f
                JOIN dw.dim_modulo m ON m.modulo_key = f.modulo_key
                GROUP BY m.codigo, m.nombre, m.cantidad_dependientes
            )
            SELECT codigo, nombre, dependientes, total, tasa_reprobacion,
                   ROUND(tasa_reprobacion * dependientes / 100, 2) AS indice
            FROM rates
            WHERE tasa_reprobacion >= @minRate AND dependientes >= @minDependents
            ORDER BY indice DESC, tasa_reprobacion DESC
            """,
            r => new BottleneckRow(r.GetString(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3), r.GetDecimal(4), r.GetDecimal(5)),
            cancellationToken,
            new NpgsqlParameter("minRate", minFailureRate),
            new NpgsqlParameter("minDependents", minDependents));

    public async Task<DashboardKpis> GetKpisAsync(CancellationToken cancellationToken = default)
    {
        var rows = await sql.QueryAsync("""
            SELECT (SELECT COUNT(*) FROM estudiante)::int,
                   (SELECT COUNT(*) FROM modulo)::int,
                   (SELECT COUNT(*) FROM dw.fact_rendimiento)::int,
                   COALESCE((SELECT ROUND(SUM(es_aprobado)::numeric * 100 / NULLIF(COUNT(*), 0), 2) FROM dw.fact_rendimiento), 0),
                   (SELECT COUNT(*) FROM alerta WHERE estado = @pending)::int,
                   (SELECT COUNT(*) FROM alerta WHERE estado = @pending AND nivel_riesgo = @high)::int
            """,
            r => new DashboardKpis(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetDecimal(3), r.GetInt32(4), r.GetInt32(5)),
            cancellationToken,
            new NpgsqlParameter("pending", AlertStatus.Pending),
            new NpgsqlParameter("high", RiskLevel.High));
        return rows[0];
    }
}
