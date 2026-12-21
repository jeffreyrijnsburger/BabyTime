using BabyTime.Data;
using BabyTime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Controllers;

[ApiController, Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AndroidRemindersController(ApplicationDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet("/android/herinneringen")]
    public async Task<IActionResult> Get(CancellationToken cancellation)
    {
        // Keep recently due items available to a second phone that was briefly offline.
        var rows = await ReminderSchedule.Active(db, clock.GetUtcNow().AddHours(-1)).ToListAsync(cancellation);
        return Ok(new { reminders = rows.Select(r => new
        {
            r.Id, r.Revision, r.Title, start = r.StartsAt.ToUnixTimeMilliseconds(), repeat = r.Repeat.ToString()
        }) });
    }
}
