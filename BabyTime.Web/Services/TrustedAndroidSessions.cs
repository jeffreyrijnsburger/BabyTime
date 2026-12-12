using System.Security.Claims;
using BabyTime.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Services;

public static class TrustedAndroidSessions
{
    public const string DeviceClaim = "babytime:android-device";

    public static Task<bool> IsTrustedAsync(ApplicationDbContext db, ClaimsPrincipal? user)
    {
        if (user?.FindFirstValue(DeviceClaim) is not { } trustedId) return Task.FromResult(true);
        var accountId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return accountId is not null && Guid.TryParse(trustedId, out var id)
            ? db.TrustedAndroidDevices.AnyAsync(device => device.Id == id && device.UserId == accountId)
            : Task.FromResult(false);
    }
}

public sealed class TrustedAndroidAuthenticationStateProvider(
    ILoggerFactory loggerFactory, IServiceScopeFactory scopes)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromSeconds(20);

    protected override async Task<bool> ValidateAuthenticationStateAsync(AuthenticationState state, CancellationToken cancellationToken)
    {
        if (!state.User.HasClaim(claim => claim.Type == TrustedAndroidSessions.DeviceClaim)) return true;

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await TrustedAndroidSessions.IsTrustedAsync(db, state.User);
    }
}
