using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Filters;
using SIRAR.Web.Security;
using SIRAR.Web.ViewModels;

namespace SIRAR.Web.Controllers;

[Route("cuenta")]
[AllowPendingPassword]
public sealed class AccountController(AuthService authService, UserService userService) : AppController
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

        await SignInAsync(account);
        if (account.MustChangePassword)
        {
            return Redirect(PasswordChangeFilter.ChangePath);
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet("contrasena")]
    [Authorize]
    public IActionResult ChangePassword() =>
        View(new ChangePasswordViewModel { Required = User.MustChangePassword() });

    [HttpPost("contrasena")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        model.Required = User.MustChangePassword();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var account = await userService.ChangePasswordAsync(User.GetUserId() ?? 0, model.CurrentPassword, model.NewPassword, model.ConfirmPassword, cancellationToken);
            await SignInAsync(account);
            TempData[SuccessKey] = "Contraseña actualizada.";
            return RedirectToAction("Index", "Home");
        }
        catch (Exception exception) when (exception is BusinessRuleException or NotFoundException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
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

    private Task SignInAsync(UserAccount account) =>
        HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            SecuritySetup.CreatePrincipal(account, CookieAuthenticationDefaults.AuthenticationScheme));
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
    [AllowPendingPassword]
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
