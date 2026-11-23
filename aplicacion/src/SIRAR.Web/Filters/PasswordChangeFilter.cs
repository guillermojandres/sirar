using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SIRAR.Web.Security;

namespace SIRAR.Web.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowPendingPasswordAttribute : Attribute;

// temporary password gate
public sealed class PasswordChangeFilter : IActionFilter
{
    public const string ChangePath = "/cuenta/contrasena";

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.HttpContext.User.MustChangePassword()
            || context.ActionDescriptor.EndpointMetadata.OfType<AllowPendingPasswordAttribute>().Any())
        {
            return;
        }

        if (context.HttpContext.Request.Path.StartsWithSegments("/api"))
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Cambio de contraseña requerido",
                Instance = context.HttpContext.Request.Path
            };
            context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        context.Result = new RedirectResult(ChangePath);
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
