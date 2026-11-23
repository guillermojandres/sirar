using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

public sealed record UserRequest(string Usuario, string Rol, string? Carnet, string? Contrasena);

public sealed record PasswordRequest(string Contrasena);

[Route("api/usuarios")]
[Authorize(Policy = Policies.Admin)]
public sealed class UsersApiController(UserService userService) : ApiControllerBase
{
    /// <summary>Paged user search by text and role.</summary>
    [HttpGet]
    public async Task<ActionResult<UserPage>> Search([FromQuery] string? q, [FromQuery] string? rol, [FromQuery] int pagina = 1, CancellationToken cancellationToken = default) =>
        await userService.SearchAsync(q, rol, pagina, cancellationToken);

    /// <summary>Totals by role.</summary>
    [HttpGet("resumen")]
    public async Task<ActionResult<UserStats>> Stats(CancellationToken cancellationToken) =>
        await userService.GetStatsAsync(cancellationToken);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserListItem>> Get(int id, CancellationToken cancellationToken) =>
        await userService.GetAsync(id, cancellationToken);

    /// <summary>Creates a user; students require an unlinked carnet.</summary>
    [HttpPost]
    [ProducesResponseType<UserListItem>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<UserListItem>> Create(UserRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.CreateAsync(ToInput(request), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserListItem>> Update(int id, UserRequest request, CancellationToken cancellationToken) =>
        await userService.UpdateAsync(id, ToInput(request), User.GetUserId(), cancellationToken);

    [HttpPut("{id:int}/contrasena")]
    public async Task<IActionResult> ResetPassword(int id, PasswordRequest request, CancellationToken cancellationToken)
    {
        await userService.ResetPasswordAsync(id, request.Contrasena, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await userService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    private static UserInput ToInput(UserRequest request) =>
        new(request.Usuario, request.Rol, request.Carnet, request.Contrasena);
}
