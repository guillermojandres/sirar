using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Web.Filters;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

[ApiController]
[Authorize]
[Produces("application/json")]
[TypeFilter(typeof(ApiExceptionFilter))]
[TypeFilter(typeof(CookieAntiforgeryFilter))]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult? EnsureStudentAccess(string carnet) =>
        User.CanAccessStudent(carnet)
            ? null
            : Problem(statusCode: StatusCodes.Status403Forbidden, title: "Acceso denegado", detail: "Un estudiante solo puede consultar su propio avance.");
}
