using BabyTime.Data;
using BabyTime.Models;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Services;

public sealed class BabyDashboardService(ApplicationDbContext db)
{
    public async Task<DashboardSummary> GetSummaryAsync(DateOnly today)
    {
        var profiles = await db.BabyProfiles
            .OrderBy(profile => profile.DueDate)
            .ThenBy(profile => profile.Id)
            .ToListAsync();
        var openQuery = db.ChecklistItems.Where(item => item.Status == ChecklistStatus.Open);
        var next = await openQuery
            .Where(item => item.DueDate != null)
            .OrderBy(item => item.DueDate)
            .ThenBy(item => item.SortOrder)
            .FirstOrDefaultAsync();

        var babies = profiles
            .Select(profile => new BabyProgressSummary(profile, PregnancyCalculator.Calculate(profile, today)))
            .ToList();

        return new DashboardSummary(
            babies,
            await openQuery.CountAsync(),
            await openQuery.CountAsync(item => item.DueDate != null && item.DueDate < today),
            next);
    }
}

public sealed record DashboardSummary(
    IReadOnlyList<BabyProgressSummary> Babies,
    int OpenChecklistCount,
    int OverdueChecklistCount,
    ChecklistItem? NextDueItem);

public sealed record BabyProgressSummary(
    BabyProfile BabyProfile,
    PregnancyProgress Progress);
