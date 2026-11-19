using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Exceptions;

namespace SIRAR.Web.Controllers;

[AutoValidateAntiforgeryToken]
public abstract class AppController : Controller
{
    protected const string SuccessKey = "Success";
    protected const string ErrorKey = "Error";

    // run a write action and flash the outcome
    protected async Task<IActionResult> RunAsync(Func<Task<string>> action, string redirectAction, object? routeValues = null)
    {
        try
        {
            TempData[SuccessKey] = await action();
        }
        catch (Exception exception) when (exception is BusinessRuleException or ConflictException or NotFoundException)
        {
            TempData[ErrorKey] = exception.Message;
        }

        return RedirectToAction(redirectAction, routeValues);
    }
}
