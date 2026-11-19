using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

public sealed record SimulatorPushRequest([Required] string Codigo, string? Carnet);

public sealed record SimulatorValidateRequest(string? Carnet, [Required] string[] Modulos);

[Route("api/simulador")]
public sealed class SimulatorApiController(EnrollmentSimulatorService simulatorService) : ApiControllerBase
{
    /// <summary>Current simulation stack.</summary>
    [HttpGet]
    public async Task<ActionResult<SimulationResult>> Get([FromQuery] string? carnet)
    {
        var target = ResolveCarnet(carnet);
        if (target is null) return Forbidden();
        return await simulatorService.GetStateAsync(target);
    }

    /// <summary>Pushes a module after validating R1.</summary>
    [HttpPost("agregar")]
    [ProducesResponseType<SimulationResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<SimulationResult>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SimulationResult>> Push(SimulatorPushRequest request, CancellationToken cancellationToken)
    {
        var target = ResolveCarnet(request.Carnet);
        if (target is null) return Forbidden();
        var result = await simulatorService.PushAsync(target, request.Codigo.Trim(), cancellationToken);
        return result.IsValid ? result : UnprocessableEntity(result);
    }

    /// <summary>Undoes the last step (pop).</summary>
    [HttpPost("deshacer")]
    public async Task<ActionResult<SimulationResult>> Undo([FromQuery] string? carnet)
    {
        var target = ResolveCarnet(carnet);
        if (target is null) return Forbidden();
        return await simulatorService.UndoAsync(target);
    }

    [HttpDelete]
    public async Task<ActionResult<SimulationResult>> Clear([FromQuery] string? carnet)
    {
        var target = ResolveCarnet(carnet);
        if (target is null) return Forbidden();
        return await simulatorService.ClearAsync(target);
    }

    /// <summary>Validates a full selection without saving it.</summary>
    [HttpPost("validar")]
    public async Task<ActionResult<SimulationResult>> Validate(SimulatorValidateRequest request, CancellationToken cancellationToken)
    {
        var target = ResolveCarnet(request.Carnet);
        if (target is null) return Forbidden();
        var result = await simulatorService.ValidateAsync(target, request.Modulos, cancellationToken);
        return result.IsValid ? result : UnprocessableEntity(result);
    }

    private string? ResolveCarnet(string? carnet)
    {
        var target = string.IsNullOrWhiteSpace(carnet) ? User.GetCarnet() : carnet.Trim();
        return target is not null && User.CanAccessStudent(target) ? target : null;
    }

    private ObjectResult Forbidden() =>
        Problem(statusCode: StatusCodes.Status403Forbidden, title: "Acceso denegado", detail: "Solo puede simular su propia matrícula.");
}
