using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

public sealed record AttendRequest(string? Observacion);

[Route("api/alertas")]
[Authorize(Policy = Policies.Staff)]
public sealed class AlertsApiController(AlertService alertService, AlertEngineService alertEngineService) : ApiControllerBase
{
    /// <summary>Alerts filtered by state (pendiente | atendida).</summary>
    [HttpGet]
    [ProducesResponseType<AlertView[]>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AlertView[]>> Get([FromQuery] string? estado, CancellationToken cancellationToken) =>
        await alertService.GetAsync(estado, cancellationToken);

    /// <summary>Pending alerts in FIFO queue order (B4).</summary>
    [HttpGet("cola")]
    public async Task<ActionResult<AlertView[]>> GetQueue(CancellationToken cancellationToken) =>
        await alertService.GetQueueAsync(cancellationToken);

    /// <summary>Marks an alert as attended.</summary>
    [HttpPut("{id:int}/atender")]
    [Authorize(Policy = Policies.Coordinator)]
    [ProducesResponseType<AlertView>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AlertView>> Attend(int id, [FromBody] AttendRequest? request, CancellationToken cancellationToken) =>
        await alertService.AttendAsync(id, User.GetUserId(), request?.Observacion, cancellationToken);

    /// <summary>Attends the alert at the front of the queue (dequeue).</summary>
    [HttpPut("cola/atender-siguiente")]
    [Authorize(Policy = Policies.Coordinator)]
    public async Task<ActionResult<AlertView>> AttendNext([FromBody] AttendRequest? request, CancellationToken cancellationToken) =>
        await alertService.AttendNextAsync(User.GetUserId(), request?.Observacion, cancellationToken);

    /// <summary>Risk ranking of pending alerts sorted with burbuja, quicksort or heapsort (B7).</summary>
    [HttpGet("ranking")]
    public async Task<ActionResult<StudentRisk[]>> GetRanking([FromQuery] string algoritmo = "quicksort", CancellationToken cancellationToken = default)
    {
        SortAlgorithm? algorithm = algoritmo.Trim().ToLowerInvariant() switch
        {
            "burbuja" => SortAlgorithm.Bubble,
            "heapsort" => SortAlgorithm.HeapSort,
            "quicksort" => SortAlgorithm.QuickSort,
            _ => null
        };

        if (algorithm is null)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Algoritmo inválido", detail: "Use burbuja, quicksort o heapsort.");
        }

        return AlertService.RankByRisk(await alertService.GetAsync("pendiente", cancellationToken), algorithm.Value);
    }

    /// <summary>Runs the alert engine (R4-R7).</summary>
    [HttpPost("generar")]
    public async Task<ActionResult<AlertGenerationResult>> Generate(CancellationToken cancellationToken) =>
        await alertEngineService.GenerateAsync(cancellationToken);
}
