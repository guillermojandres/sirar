using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

public sealed record TokenRequest([Required] string Usuario, [Required] string Contrasena);

public sealed record TokenResponse(string Token, DateTime ExpiresAt, string Role, string? Carnet);

[Route("api/auth")]
public sealed class AuthApiController(AuthService authService, TokenService tokenService) : ApiControllerBase
{
    /// <summary>Issues a JWT for API access.</summary>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> CreateToken(TokenRequest request, CancellationToken cancellationToken)
    {
        var account = await authService.AuthenticateAsync(request.Usuario, request.Contrasena, cancellationToken);
        if (account is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciales inválidas");
        }

        var (token, expiresAt) = tokenService.Create(account);
        return new TokenResponse(token, expiresAt, account.Role, account.Carnet);
    }
}
