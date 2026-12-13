using BabyTime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BabyTime.Controllers;

[ApiController]
[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AndroidFeedingController(FeedingService feedings) : ControllerBase
{
    [HttpGet("/android/volgende-voeding")]
    public async Task<IActionResult> NextFeeding([FromQuery] int baby, CancellationToken cancellation)
    {
        if (baby <= 0) return BadRequest();
        var last = await feedings.LastStartedAtAsync(baby, cancellation);
        var times = last is { } start
            ? FeedingTime.NextFeedingIntervals.Select(minutes => new { minutes, at = start.AddMinutes(minutes) }).ToArray()
            : [];
        return Ok(new { times });
    }
}
