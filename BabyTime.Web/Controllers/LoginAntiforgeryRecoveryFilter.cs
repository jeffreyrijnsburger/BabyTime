using BabyTime.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;

namespace BabyTime.Controllers;

// A stale login tab can hold a token for the anonymous identity after another
// tab signs in, or for an expired key after IIS recycles. Keep validation and
// recover with a fresh GET instead of a bare browser HTTP 400 page.
public sealed class LoginAntiforgeryRecoveryFilter(ILogger<LoginAntiforgeryRecoveryFilter> logger)
    : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not AntiforgeryValidationFailedResult ||
            !AppRoutes.IsLoginPath(context.HttpContext.Request.Path)) return;
        var urls = context.HttpContext.RequestServices.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(context);
        var requested = context.HttpContext.Request.Query["returnUrl"].FirstOrDefault();
        var returnUrl = urls.IsLocalUrl(requested) ? requested : "/";
        logger.LogInformation("Recovering an expired login antiforgery token with a fresh login page");
        var expired = context.HttpContext.User.Identity?.IsAuthenticated == true ? "false" : "true";
        context.Result = new LocalRedirectResult($"{AppRoutes.Login}?expired={expired}&returnUrl={Uri.EscapeDataString(returnUrl!)}");
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
