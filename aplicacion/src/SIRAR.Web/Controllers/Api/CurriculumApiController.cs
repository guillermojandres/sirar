using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Entities;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

public sealed record ModuleRequest(
    [Required, StringLength(15)] string Codigo,
    [Required, StringLength(150)] string Nombre,
    [Range(1, 10)] int Creditos,
    [Range(1, 12)] int CicloSugerido);

public sealed record PrerequisiteRequest([Required] string Modulo, [Required] string Prerrequisito);

public sealed record GraphResponse(Module[] Modules, CurriculumEdge[] Edges, bool HasCycle);

[Route("api/modulos")]
public sealed class ModulesApiController(CurriculumGraphService graphService, CurriculumAdminService adminService) : ApiControllerBase
{
    /// <summary>All modules with prerequisite edges.</summary>
    [HttpGet]
    public async Task<ActionResult<GraphResponse>> GetAll(CancellationToken cancellationToken)
    {
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        return new GraphResponse(snapshot.Modules, snapshot.Edges, snapshot.Graph.HasCycle());
    }

    /// <summary>Direct prerequisites and full recursive chain (B2).</summary>
    [HttpGet("{codigo}/prerrequisitos")]
    [ProducesResponseType<ModulePrerequisites>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ModulePrerequisites>> GetPrerequisites(string codigo, CancellationToken cancellationToken) =>
        await graphService.GetModulePrerequisitesAsync(codigo, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    public async Task<ActionResult<Module>> Create(ModuleRequest request, CancellationToken cancellationToken)
    {
        var module = await adminService.CreateModuleAsync(new Module
        {
            Code = request.Codigo,
            Name = request.Nombre,
            Credits = request.Creditos,
            SuggestedCycle = request.CicloSugerido
        }, cancellationToken);
        return CreatedAtAction(nameof(GetPrerequisites), new { codigo = module.Code }, module);
    }

    [HttpPut("{codigo}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Update(string codigo, ModuleRequest request, CancellationToken cancellationToken)
    {
        await adminService.UpdateModuleAsync(codigo, new Module
        {
            Name = request.Nombre,
            Credits = request.Creditos,
            SuggestedCycle = request.CicloSugerido
        }, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{codigo}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Delete(string codigo, CancellationToken cancellationToken)
    {
        await adminService.DeleteModuleAsync(codigo, cancellationToken);
        return NoContent();
    }
}

[Route("api/prerrequisitos")]
[Authorize(Policy = Policies.Admin)]
public sealed class PrerequisitesApiController(CurriculumAdminService adminService) : ApiControllerBase
{
    /// <summary>Registers a prerequisite; rejects cycles (R3).</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(PrerequisiteRequest request, CancellationToken cancellationToken)
    {
        await adminService.AddPrerequisiteAsync(request.Modulo.Trim().ToUpperInvariant(), request.Prerrequisito.Trim().ToUpperInvariant(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { request.Modulo, request.Prerrequisito });
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery, Required] string modulo, [FromQuery, Required] string prerrequisito, CancellationToken cancellationToken)
    {
        await adminService.RemovePrerequisiteAsync(modulo.Trim().ToUpperInvariant(), prerrequisito.Trim().ToUpperInvariant(), cancellationToken);
        return NoContent();
    }
}
