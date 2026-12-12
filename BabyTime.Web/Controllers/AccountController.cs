using System.Security.Claims;
using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using BabyTime.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Controllers;

[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[TypeFilter(typeof(LoginAntiforgeryRecoveryFilter))]
public sealed class AccountController(SignInManager<ApplicationUser> signInManager, UiText text, ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    [HttpGet("/inloggen")]
    [HttpGet("/login")]
    public async Task<IActionResult> Login(string? returnUrl = null, bool expired = false)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectAfterLogin(returnUrl, await signInManager.UserManager.GetUserAsync(User));
        }

        if (expired) ViewData["LoginNotice"] = text["LoginExpired"];
        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl,
            RememberMe = AppRoutes.IsAndroidApp(Request.Headers.UserAgent.ToString())
        });
    }

    [AllowAnonymous]
    [HttpPost("/inloggen")]
    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var account = await signInManager.UserManager.FindByNameAsync(model.Email);
        var result = account is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signInManager.PasswordSignInAsync(account, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return RedirectAfterLogin(model.ReturnUrl, account);
        }

        ModelState.AddModelError(string.Empty, text["InvalidLogin"]);
        return View(model);
    }

    [Authorize]
    [HttpPost("/uitloggen")]
    [HttpPost("/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        if (Guid.TryParse(User.FindFirstValue(TrustedAndroidSessions.DeviceClaim), out var deviceId) &&
            signInManager.UserManager.GetUserId(User) is { } userId)
        {
            await db.TrustedAndroidDevices.Where(device => device.Id == deviceId && device.UserId == userId).ExecuteDeleteAsync();
        }

        await signInManager.SignOutAsync();
        return LocalRedirect(AppRoutes.Login);
    }

    private IActionResult RedirectAfterLogin(string? returnUrl, ApplicationUser? account)
    {
        if (Url.IsLocalUrl(returnUrl) && Url.Content(returnUrl) is { } target &&
            target != AppRoutes.Dashboard && !AppRoutes.IsLoginPath(target.Split('?', '#')[0].TrimEnd('/')))
        {
            return LocalRedirect(target);
        }

        return LocalRedirect(AppRoutes.PreferredStartPage(account?.LoginStartPage));
    }
}
