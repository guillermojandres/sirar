using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Core.Structures;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

public sealed record ParameterRequest(decimal Valor);

[Route("api/reportes")]
[Authorize(Policy = Policies.Staff)]
public sealed class ReportsApiController(IAnalyticsRepository analyticsRepository, IActivityRepository activityRepository, ParameterService parameterService) : ApiControllerBase
{
    [HttpGet("kpis")]
    public async Task<ActionResult<DashboardKpis>> GetKpis(CancellationToken cancellationToken) =>
        await analyticsRepository.GetKpisAsync(cancellationToken);

    /// <summary>Report 1: approval rate per module.</summary>
    [HttpGet("tasa-aprobacion")]
    public async Task<ActionResult<ApprovalRateRow[]>> GetApprovalRates(CancellationToken cancellationToken) =>
        await analyticsRepository.GetApprovalRatesAsync(cancellationToken);

    /// <summary>Report 2: average grade per cohort over time.</summary>
    [HttpGet("promedio-cohorte")]
    public async Task<ActionResult<CohortAverageRow[]>> GetCohortAverages(CancellationToken cancellationToken) =>
        await analyticsRepository.GetCohortAveragesAsync(cancellationToken);

    /// <summary>Report 3: bottleneck modules (failure rate x dependents).</summary>
    [HttpGet("cuellos-botella")]
    public async Task<ActionResult<BottleneckRow[]>> GetBottlenecks([FromQuery] decimal tasaMinima = 0, [FromQuery] int? dependientesMinimos = null, CancellationToken cancellationToken = default)
    {
        var settings = await parameterService.GetSettingsAsync(cancellationToken);
        return await analyticsRepository.GetBottlenecksAsync(tasaMinima, dependientesMinimos ?? settings.BlockingThreshold, cancellationToken);
    }

    /// <summary>NoSQL aggregation: activity per module.</summary>
    [HttpGet("actividad-modulos")]
    public async Task<ActionResult<ModuleActivity[]>> GetModuleActivity(CancellationToken cancellationToken) =>
        await activityRepository.GetModuleActivityAsync(cancellationToken);

    /// <summary>NoSQL aggregation: weekly activity of a student id.</summary>
    [HttpGet("actividad-semanal/{estudianteId:int}")]
    public async Task<ActionResult<WeeklyActivity[]>> GetWeeklyActivity(int estudianteId, [FromQuery] int semanas = 4, CancellationToken cancellationToken = default) =>
        await activityRepository.GetWeeklyActivityByStudentAsync(estudianteId, Math.Clamp(semanas, 1, 26), cancellationToken);
}

[Route("api/etl")]
[Authorize(Policy = Policies.Staff)]
public sealed class EtlApiController(IEtlService etlService) : ApiControllerBase
{
    /// <summary>Runs the ETL (OLTP + CSV -> dw).</summary>
    [HttpPost("ejecutar")]
    public async Task<ActionResult<EtlResult>> Run(CancellationToken cancellationToken) =>
        await etlService.RunAsync(cancellationToken);
}

[Route("api/parametros")]
[Authorize(Policy = Policies.Staff)]
public sealed class ParametersApiController(ParameterService parameterService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SystemParameter[]>> GetAll(CancellationToken cancellationToken) =>
        await parameterService.GetAllAsync(cancellationToken);

    [HttpPut("{clave}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Update(string clave, ParameterRequest request, CancellationToken cancellationToken)
    {
        await parameterService.UpdateAsync(clave.Trim().ToUpperInvariant(), request.Valor, cancellationToken);
        return NoContent();
    }
}

[Route("api/benchmark")]
[Authorize(Policy = Policies.Staff)]
public sealed class BenchmarkApiController : ApiControllerBase
{
    /// <summary>B7 benchmark: sorting and searching times in ms.</summary>
    [HttpGet]
    public ActionResult<BenchmarkRow[]> Run([FromQuery] int[]? tamanos)
    {
        var sizes = tamanos is { Length: > 0 } ? tamanos : BenchmarkRunner.DefaultSizes;
        foreach (var size in sizes)
        {
            if (size is < 10 or > 50000)
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Tamaño inválido", detail: "Use tamaños entre 10 y 50000.");
            }
        }

        return BenchmarkRunner.Run(sizes).ToArray();
    }
}
