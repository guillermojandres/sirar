using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Enums;
using SIRAR.Core.Services;
using SIRAR.Web.Security;
using SIRAR.Web.ViewModels;

namespace SIRAR.Web.Controllers;

[Route("cuenta")]
public sealed class AccountController(AuthService authService) : AppController
{
    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var account = await authService.AuthenticateAsync(model.Username, model.Password, cancellationToken);
        if (account is null)
        {
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
            return View(model);
        }

        var principal = SecuritySetup.CreatePrincipal(account, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost("salir")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("denegado")]
    [AllowAnonymous]
    public IActionResult Denied() => View();
}

public sealed class HomeController : AppController
{
    [Authorize]
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Student)) return RedirectToAction("Index", "Student");
        return RedirectToAction("Index", "Coordinator");
    }

    [Route("error/{code?}")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Error(int? code)
    {
        var feature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        if (feature?.OriginalPath.StartsWith("/api", StringComparison.OrdinalIgnoreCase) == true)
        {
            return StatusCode(code ?? 500);
        }

        ViewData["Code"] = code ?? 500;
        return View();
    }
}
