using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Entities;
using SIRAR.Core.Services;
using SIRAR.Web.Security;
using SIRAR.Web.ViewModels;

namespace SIRAR.Web.Controllers;

[Route("admin")]
[Authorize(Policy = Policies.Admin)]
public sealed class AdminController(
    CurriculumGraphService graphService,
    CurriculumAdminService adminService,
    ParameterService parameterService,
    UserService userService) : AppController
{
    [HttpGet("usuarios")]
    public async Task<IActionResult> Users(string? q, string? rol, int pagina = 1, CancellationToken cancellationToken = default)
    {
        var page = await userService.SearchAsync(q, rol, pagina, cancellationToken);
        var stats = await userService.GetStatsAsync(cancellationToken);
        return View(new UsersViewModel(page, stats, q, rol?.ToUpperInvariant(), User.GetUserId()));
    }

    [HttpGet("modulos")]
    public async Task<IActionResult> Modules(CancellationToken cancellationToken)
    {
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        return View(new ModulesViewModel(snapshot.Modules, snapshot.Edges));
    }

    [HttpPost("modulos")]
    public Task<IActionResult> CreateModule(ModuleFormModel form, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            var module = await adminService.CreateModuleAsync(ToEntity(form), cancellationToken);
            return $"Módulo {module.Code} creado.";
        }, nameof(Modules));

    [HttpPost("modulos/{code}/editar")]
    public Task<IActionResult> UpdateModule(string code, ModuleFormModel form, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await adminService.UpdateModuleAsync(code, ToEntity(form), cancellationToken);
            return $"Módulo {code} actualizado.";
        }, nameof(Modules));

    [HttpPost("modulos/{code}/eliminar")]
    public Task<IActionResult> DeleteModule(string code, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await adminService.DeleteModuleAsync(code, cancellationToken);
            return $"Módulo {code} eliminado.";
        }, nameof(Modules));

    [HttpGet("prerrequisitos")]
    public async Task<IActionResult> Prerequisites(CancellationToken cancellationToken)
    {
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        return View(new PrerequisitesViewModel(snapshot.Modules, snapshot.Edges, snapshot.Graph.HasCycle()));
    }

    [HttpPost("prerrequisitos")]
    public Task<IActionResult> AddPrerequisite(string module, string prerequisite, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await adminService.AddPrerequisiteAsync(module, prerequisite, cancellationToken);
            return $"Prerrequisito registrado: {prerequisite} → {module}. El grafo sigue libre de ciclos.";
        }, nameof(Prerequisites));

    [HttpPost("prerrequisitos/eliminar")]
    public Task<IActionResult> RemovePrerequisite(string module, string prerequisite, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await adminService.RemovePrerequisiteAsync(module, prerequisite, cancellationToken);
            return $"Prerrequisito {prerequisite} → {module} eliminado.";
        }, nameof(Prerequisites));

    [HttpGet("parametros")]
    public async Task<IActionResult> Parameters(CancellationToken cancellationToken) =>
        View(new ParametersViewModel(await parameterService.GetAllAsync(cancellationToken), true));

    [HttpPost("parametros")]
    public Task<IActionResult> UpdateParameter(string key, decimal value, CancellationToken cancellationToken) =>
        RunAsync(async () =>
        {
            await parameterService.UpdateAsync(key, value, cancellationToken);
            return $"Parámetro {key} actualizado a {value}.";
        }, nameof(Parameters));

    private static Module ToEntity(ModuleFormModel form) => new()
    {
        Code = form.Code,
        Name = form.Name,
        Credits = form.Credits,
        SuggestedCycle = form.SuggestedCycle
    };
}
