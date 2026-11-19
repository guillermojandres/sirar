using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Enums;
using SIRAR.Core.Services;
using SIRAR.Web.Security;
using SIRAR.Web.ViewModels;

namespace SIRAR.Web.Controllers;

[Route("estudiante")]
[Authorize(Policy = Policies.Student)]
public sealed class StudentController(
    AcademicPathService academicPathService,
    EnrollmentSimulatorService simulatorService,
    AlertService alertService) : AppController
{
    private string Carnet => User.GetCarnet() ?? throw new InvalidOperationException("Student without carnet.");

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var progress = await academicPathService.GetProgressAsync(Carnet, cancellationToken);
        var alerts = await alertService.GetByStudentAsync(progress.StudentId, cancellationToken);
        var pending = alerts.FirstOrDefault(a => a.Status == AlertStatus.Pending);
        return View(new StudentDashboardViewModel(progress, alerts, pending?.RiskLevel ?? RiskLevel.Low));
    }

    [HttpGet("malla")]
    public async Task<IActionResult> Curriculum(CancellationToken cancellationToken) =>
        View(new CurriculumViewModel(await academicPathService.GetCurriculumMapAsync(Carnet, cancellationToken), false));

    [HttpGet("simulador")]
    public async Task<IActionResult> Simulator(CancellationToken cancellationToken)
    {
        var map = await academicPathService.GetCurriculumMapAsync(Carnet, cancellationToken);
        var available = map.Modules.Where(m => AcademicPathService.IsEnrollable(m.State)).ToArray();
        var state = await simulatorService.GetStateAsync(Carnet);
        return View(new SimulatorViewModel(map.Progress, available, map.Modules, state));
    }

    [HttpGet("historial")]
    public async Task<IActionResult> History(CancellationToken cancellationToken)
    {
        var progress = await academicPathService.GetProgressAsync(Carnet, cancellationToken);
        var history = await academicPathService.GetHistoryAsync(Carnet, cancellationToken);
        return View(new HistoryViewModel(progress, history.ToArray()));
    }
}
