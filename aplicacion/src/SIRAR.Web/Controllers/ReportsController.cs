using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers;

// pdf downloads; data and layout live in ReportService and the renderer
[Route("reportes")]
[Authorize]
public sealed class ReportsController(ReportService reportService) : AppController
{
    [HttpGet("indicadores/{seccion?}")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Indicators(string? seccion, CancellationToken cancellationToken)
    {
        IndicatorSection? section = seccion?.ToLowerInvariant() switch
        {
            null or "" => IndicatorSection.All,
            "aprobacion" => IndicatorSection.Approval,
            "cohortes" => IndicatorSection.Cohorts,
            "cuellos-botella" => IndicatorSection.Bottlenecks,
            "actividad" => IndicatorSection.Activity,
            _ => null
        };

        return section is null
            ? NotFound()
            : Pdf(await reportService.IndicatorsAsync(User.GetDisplayName(), section.Value, cancellationToken));
    }

    [HttpGet("alertas")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Alerts(CancellationToken cancellationToken) =>
        Pdf(await reportService.AlertsAsync(User.GetDisplayName(), cancellationToken));

    [HttpGet("benchmark")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Benchmark(CancellationToken cancellationToken) =>
        Pdf(await reportService.BenchmarkAsync(User.GetDisplayName(), cancellationToken));

    [HttpGet("ingestas/{id:int}")]
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Ingestion(int id, CancellationToken cancellationToken) =>
        await SafePdfAsync(() => reportService.IngestionAsync(id, User.GetDisplayName(), cancellationToken));

    [HttpGet("expediente/{carnet}")]
    public async Task<IActionResult> StudentRecord(string carnet, CancellationToken cancellationToken)
    {
        if (!User.CanAccessStudent(carnet))
        {
            return Forbid();
        }

        return await SafePdfAsync(() => reportService.StudentRecordAsync(carnet, User.GetDisplayName(), cancellationToken));
    }

    private async Task<IActionResult> SafePdfAsync(Func<Task<ReportFile>> build)
    {
        try
        {
            return Pdf(await build());
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    private FileContentResult Pdf(ReportFile report) => File(report.Content, "application/pdf", report.FileName);
}
