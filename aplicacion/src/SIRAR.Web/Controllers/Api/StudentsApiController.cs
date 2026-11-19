using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

[Route("api/estudiantes")]
public sealed class StudentsApiController(
    AcademicPathService academicPathService,
    StudentDirectoryService studentDirectoryService,
    AlertService alertService) : ApiControllerBase
{
    /// <summary>Lists students or finds one by carnet: metodo = bst (B3), binaria o secuencial (B7).</summary>
    [HttpGet]
    [Authorize(Policy = Policies.Staff)]
    public async Task<ActionResult<StudentSummary[]>> GetAll([FromQuery] string? carnet, [FromQuery] string metodo = "bst", CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(carnet))
        {
            return await studentDirectoryService.GetAllAsync(cancellationToken);
        }

        var method = metodo.Trim().ToLowerInvariant() switch
        {
            "binaria" => SearchMethod.Binary,
            "secuencial" => SearchMethod.Sequential,
            _ => SearchMethod.Bst
        };
        var student = await studentDirectoryService.FindByCarnetAsync(carnet, method, cancellationToken);
        return student is null ? NotFound() : new[] { student };
    }

    /// <summary>Academic progress of a student.</summary>
    [HttpGet("{carnet}/avance")]
    [ProducesResponseType<StudentProgress>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentProgress>> GetProgress(string carnet, CancellationToken cancellationToken) =>
        EnsureStudentAccess(carnet) ?? (ActionResult<StudentProgress>)await academicPathService.GetProgressAsync(carnet, cancellationToken);

    /// <summary>Modules the student can enroll next (R1).</summary>
    [HttpGet("{carnet}/modulos-disponibles")]
    public async Task<ActionResult<ModuleStatus[]>> GetAvailable(string carnet, CancellationToken cancellationToken) =>
        EnsureStudentAccess(carnet) ?? (ActionResult<ModuleStatus[]>)await academicPathService.GetAvailableModulesAsync(carnet, cancellationToken);

    /// <summary>Curriculum map with the state of every module.</summary>
    [HttpGet("{carnet}/malla")]
    public async Task<ActionResult<CurriculumMap>> GetCurriculum(string carnet, CancellationToken cancellationToken) =>
        EnsureStudentAccess(carnet) ?? (ActionResult<CurriculumMap>)await academicPathService.GetCurriculumMapAsync(carnet, cancellationToken);

    /// <summary>Academic history ordered by cycle (linked list).</summary>
    [HttpGet("{carnet}/historial")]
    public async Task<ActionResult<HistoryRecord[]>> GetHistory(string carnet, CancellationToken cancellationToken)
    {
        var denied = EnsureStudentAccess(carnet);
        if (denied is not null)
        {
            return denied;
        }

        return (await academicPathService.GetHistoryAsync(carnet, cancellationToken)).ToArray();
    }

    /// <summary>Alerts of a student.</summary>
    [HttpGet("{carnet}/alertas")]
    public async Task<ActionResult<AlertView[]>> GetAlerts(string carnet, CancellationToken cancellationToken)
    {
        var denied = EnsureStudentAccess(carnet);
        if (denied is not null)
        {
            return denied;
        }

        var progress = await academicPathService.GetProgressAsync(carnet, cancellationToken);
        return await alertService.GetByStudentAsync(progress.StudentId, cancellationToken);
    }
}
