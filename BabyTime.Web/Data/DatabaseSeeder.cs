using BabyTime.Services;
using BabyTime.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        var parents = configuration.GetSection("SeedParents").Get<List<SeedParentAccount>>() ?? [];
        ValidateParentAccounts(parents);

        foreach (var parent in parents)
        {
            var existing = await users.FindByEmailAsync(parent.Email);
            if (existing is not null)
            {
                if (existing.DisplayName != parent.DisplayName)
                {
                    existing.DisplayName = parent.DisplayName;
                    await users.UpdateAsync(existing);
                }

                continue;
            }

            var user = new ApplicationUser
            {
                UserName = parent.Email,
                Email = parent.Email,
                EmailConfirmed = true,
                DisplayName = parent.DisplayName
            };

            var result = await users.CreateAsync(user, parent.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Could not seed parent account {parent.Email}: {errors}");
            }
        }

        var seedCulture = UiText.SupportedCulture(configuration["SeedCulture"]);
        if (!await context.BabyProfiles.AnyAsync())
        {
            var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(-7 * 12);
            context.BabyProfiles.Add(new BabyProfile
            {
                Nickname = configuration["BabyProfile:Nickname"] ?? UiText.Get("DefaultBabyName", seedCulture),
                PregnancyStartDate = configuration.GetValue<DateOnly?>("BabyProfile:PregnancyStartDate") ?? startDate,
                DueDate = configuration.GetValue<DateOnly?>("BabyProfile:DueDate") ?? startDate.AddDays(280),
                Notes = configuration["BabyProfile:Notes"]
            });
        }

        if (!await context.ChecklistItems.AnyAsync())
        {
            var firstParent = await users.FindByEmailAsync(parents[0].Email)
                ?? throw new InvalidOperationException("First parent account was not created.");
            context.ChecklistItems.AddRange(CreateChecklistSeed(firstParent.Id, seedCulture));
        }

        await context.SaveChangesAsync();
    }

    public static void ValidateParentAccounts(IReadOnlyCollection<SeedParentAccount> parents)
    {
        if (parents.Count != 2)
        {
            throw new InvalidOperationException("SeedParents must contain exactly two parent accounts.");
        }
    }

    private static IEnumerable<ChecklistItem> CreateChecklistSeed(string createdByUserId, string culture)
    {
        var order = 10;
        ChecklistItem Item(string title, ChecklistCategory category, int week, ChecklistPriority priority = ChecklistPriority.Normal, string? description = null)
        {
            order += 10;
            return new ChecklistItem
            {
                Title = title,
                Description = description,
                Category = category,
                PregnancyWeek = week,
                Priority = priority,
                CreatedByUserId = createdByUserId,
                SortOrder = order
            };
        }

        return
        [
            Item(UiText.Get("SeedMidwife", culture), ChecklistCategory.Medisch, 6, ChecklistPriority.High),
            Item(UiText.Get("SeedUltrasound", culture), ChecklistCategory.Medisch, 8, ChecklistPriority.High),
            Item(UiText.Get("SeedDatingScan", culture), ChecklistCategory.Medisch, 11, ChecklistPriority.High),
            Item(UiText.Get("SeedPostnatalCare", culture), ChecklistCategory.Administratie, 12, ChecklistPriority.High),
            Item(UiText.Get("SeedEmployer", culture), ChecklistCategory.Administratie, 14),
            Item(UiText.Get("SeedChildcare", culture), ChecklistCategory.Administratie, 16, ChecklistPriority.High),
            Item(UiText.Get("SeedStroller", culture), ChecklistCategory.Spullen, 18),
            Item(UiText.Get("SeedCarSeat", culture), ChecklistCategory.Spullen, 20, ChecklistPriority.High),
            Item(UiText.Get("SeedFurniture", culture), ChecklistCategory.Babykamer, 22),
            Item(UiText.Get("SeedNursery", culture), ChecklistCategory.Babykamer, 24),
            Item(UiText.Get("SeedBirthPlan", culture), ChecklistCategory.Geboorte, 30),
            Item(UiText.Get("SeedHospitalBag", culture), ChecklistCategory.Geboorte, 34, ChecklistPriority.High),
            Item(UiText.Get("SeedAnnouncement", culture), ChecklistCategory.Algemeen, 32),
            Item(UiText.Get("SeedHealthInsurance", culture), ChecklistCategory.NaGeboorte, 36),
            Item(UiText.Get("SeedBirthRegistration", culture), ChecklistCategory.NaGeboorte, 37, ChecklistPriority.High),
            Item(UiText.Get("SeedContacts", culture), ChecklistCategory.Algemeen, 28)
        ];
    }
}
