using System.Security.Claims;
using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BabyTime.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AndroidBrowserController(
    ApplicationDbContext db, AndroidBrowserFlows flows, SignInManager<ApplicationUser> signInManager,
    UiText text, TimeProvider clock) : Controller
{
    [AllowAnonymous]
    [HttpPost("/android/start")]
    [Consumes("application/json")]
    [RequestSizeLimit(2048)]
    public IActionResult Start([FromBody] StartRequest? input)
    {
        if (!AndroidBrowserFlows.IsToken(input?.Challenge)) return BadRequest();
        var name = new string((input!.Device ?? "").Take(96).Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (name.Length == 0) name = text["AndroidDefaultDevice"];
        var flow = flows.Start(input.Challenge!, name);
        return Json(new { flow });
    }

    [AllowAnonymous]
    [HttpGet("/android/browser")]
    public IActionResult StartBrowser(string? flow)
    {
        if (!AndroidBrowserFlows.IsToken(flow) || flows.GetDeviceName(flow!) is null) return View("Expired");
        return View("StartBrowser", flow!);
    }

    [HttpGet("/android/aanmelden")]
    public IActionResult Approve(string? flow)
    {
        if (!AndroidBrowserFlows.IsToken(flow) || flows.GetDeviceName(flow!) is not { } name)
            return View("Expired");
        return View(new Approval(flow!, name, User.Identity?.Name));
    }

    [HttpPost("/android/aanmelden")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4096)]
    public IActionResult ApproveDevice(string? flow)
    {
        if (!AndroidBrowserFlows.IsToken(flow) || signInManager.UserManager.GetUserId(User) is not { } userId ||
            !flows.Approve(flow!, userId))
            return View("Expired");
        return View("Approved");
    }

    [AllowAnonymous]
    [HttpPost("/android/sessie")]
    [Consumes("application/json")]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Session([FromBody] SessionRequest? input, CancellationToken cancellation)
    {
        if (!AndroidBrowserFlows.IsToken(input?.Flow) || !AndroidBrowserFlows.IsToken(input!.Verifier))
            return BadRequest();

        var grant = flows.Redeem(input!.Flow!, input.Verifier!, out var pending);
        if (pending) return StatusCode(StatusCodes.Status202Accepted);
        if (grant is not { } approved) return StatusCode(StatusCodes.Status410Gone);

        var user = await signInManager.UserManager.FindByIdAsync(approved.UserId);
        if (user is null || !await signInManager.CanSignInAsync(user) || await signInManager.UserManager.IsLockedOutAsync(user))
            return Unauthorized();

        var device = new TrustedAndroidDevice { Id = Guid.NewGuid(), UserId = user.Id, Name = approved.Name, TrustedAt = clock.GetUtcNow() };
        db.TrustedAndroidDevices.Add(device);
        await db.SaveChangesAsync(cancellation);
        await signInManager.SignInWithClaimsAsync(user,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = clock.GetUtcNow().AddDays(90) },
            [new Claim(TrustedAndroidSessions.DeviceClaim, device.Id.ToString("D"))]);
        return NoContent();
    }

    public sealed record StartRequest(string? Challenge, string? Device);
    public sealed record SessionRequest(string? Flow, string? Verifier);
    public sealed record Approval(string Flow, string Device, string? Account);
}
