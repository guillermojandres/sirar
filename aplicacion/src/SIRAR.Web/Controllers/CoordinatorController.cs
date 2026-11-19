using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Services;
using SIRAR.Web.Security;
using SIRAR.Web.ViewModels;

namespace SIRAR.Web.Controllers;

[Route("coordinacion")]
[Authorize(Policy = Policies.Staff)]
public sealed class CoordinatorController(
    IAnalyticsRepository analyticsRepository,
    IEtlService etlService,
    AlertService alertService,
    AlertEngineService alertEngineService,
    AcademicPathService academicPathService,
    StudentDirectoryService studentDirectoryService) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var kpis = await analyticsRepository.GetKpisAsync(cancellationToken);
        var queue = await alertService.GetQueueAsync(cancellationToken);
        var ranking = AlertService.RankByRisk(queue);
        var stats = await studentDirectoryService.GetStatsAsync(cancellationToken);
        return View(new CoordinatorDashboardViewModel(kpis, ranking, queue.FirstOrDefault(), queue.Length, stats));
    }

    [HttpPost("alertas/generar")]
    public Task<IActionResult> GenerateAlerts(string? returnTo, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            var result = await alertEngineService.GenerateAsync(cancellationToken);
            return $"Motor de alertas: {result.Evaluated} estudiantes evaluados, {result.Generated} alertas activas ({result.High} alto, {result.Medium} medio), {result.Cleared} resueltas en {result.Milliseconds} ms.";
        }, returnTo == "alerts" ? nameof(Alerts) : nameof(Index));

    [HttpPost("etl/ejecutar")]
    public Task<IActionResult> RunEtl(string? returnTo, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            var result = await etlService.RunAsync(cancellationToken);
            return $"ETL completado: {result.OltpFacts} hechos desde OLTP, {result.CsvRows} desde CSV ({result.CsvRejected} rechazados), {result.TotalFacts} hechos en dw ({result.Milliseconds} ms).";
        }, returnTo == "indicators" ? nameof(Indicators) : nameof(Index));

    [HttpGet("alertas")]
    public async Task<IActionResult> Alerts(CancellationToken cancellationToken)
    {
        var queue = await alertService.GetQueueAsync(cancellationToken);
        var attended = await alertService.GetAsync("atendida", cancellationToken);
        return View(new AlertQueueViewModel(queue.FirstOrDefault(), queue, attended.Take(15).ToArray()));
    }

    [HttpPost("alertas/{id:int}/atender")]
    [Authorize(Policy = Policies.Coordinator)]
    public Task<IActionResult> AttendAlert(int id, string? notes, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            var alert = await alertService.AttendAsync(id, User.GetUserId(), notes, cancellationToken);
            return $"Alerta #{alert.Id} de {alert.StudentName} atendida.";
        }, nameof(Alerts));

    [HttpGet("indicadores")]
    public IActionResult Indicators() => View();

    [HttpGet("estudiantes")]
    public async Task<IActionResult> Students(string? carnet, CancellationToken cancellationToken)
    {
        var stats = await studentDirectoryService.GetStatsAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(carnet))
        {
            var all = await studentDirectoryService.GetAllAsync(cancellationToken);
            return View(new StudentSearchViewModel(null, all, stats, false));
        }

        var found = await studentDirectoryService.FindByCarnetAsync(carnet, cancellationToken);
        if (found is not null)
        {
            return RedirectToAction(nameof(StudentDetail), new { carnet = found.Carnet });
        }

        return View(new StudentSearchViewModel(carnet, [], stats, true));
    }

    [HttpGet("estudiantes/{carnet}")]
    public async Task<IActionResult> StudentDetail(string carnet, CancellationToken cancellationToken)
    {
        try
        {
            var map = await academicPathService.GetCurriculumMapAsync(carnet, cancellationToken);
            var history = await academicPathService.GetHistoryAsync(carnet, cancellationToken);
            var alerts = await alertService.GetByStudentAsync(map.Progress.StudentId, cancellationToken);
            return View(new StudentDetailViewModel(map, history.ToArray(), alerts));
        }
        catch (NotFoundException exception)
        {
            TempData[ErrorKey] = exception.Message;
            return RedirectToAction(nameof(Students));
        }
    }

    [HttpGet("benchmark")]
    public IActionResult Benchmark() => View();
}
