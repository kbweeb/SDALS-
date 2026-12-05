using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using CARD_system.Services;

namespace CARD_system.Filters;

/// <summary>
/// Global safety net so no controller needs try/catch around backend calls:
/// rejected token -> sign out and go to login; backend unreachable -> friendly "backend down" page.
/// </summary>
public class BackendExceptionFilter : IAsyncExceptionFilter
{
    public async Task OnExceptionAsync(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case BackendUnauthorizedException:
                await context.HttpContext.SignOutAsync();
                context.Result = new RedirectToActionResult("Login", "Account", new { expired = true });
                context.ExceptionHandled = true;
                break;

            case HttpRequestException:
            case TaskCanceledException:
                context.Result = new RedirectToActionResult("BackendDown", "Home", null);
                context.ExceptionHandled = true;
                break;
        }
    }
}
