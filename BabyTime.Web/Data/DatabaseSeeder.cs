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

        if (!await context.BabyProfiles.AnyAsync())
        {
            var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(-7 * 12);
            context.BabyProfiles.Add(new BabyProfile
            {
                Nickname = configuration["BabyProfile:Nickname"] ?? "Kleintje",
                PregnancyStartDate = configuration.GetValue<DateOnly?>("BabyProfile:PregnancyStartDate") ?? startDate,
                DueDate = configuration.GetValue<DateOnly?>("BabyProfile:DueDate") ?? startDate.AddDays(280),
                Notes = configuration["BabyProfile:Notes"]
            });
        }

        if (!await context.ChecklistItems.AnyAsync())
        {
            var firstParent = await users.FindByEmailAsync(parents[0].Email)
                ?? throw new InvalidOperationException("First parent account was not created.");
            context.ChecklistItems.AddRange(CreateChecklistSeed(firstParent.Id));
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

    private static IEnumerable<ChecklistItem> CreateChecklistSeed(string createdByUserId)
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
            Item("Verloskundige of gynaecoloog kiezen", ChecklistCategory.Medisch, 6, ChecklistPriority.High),
            Item("Eerste echo plannen", ChecklistCategory.Medisch, 8, ChecklistPriority.High),
            Item("Termijnecho en bloedonderzoek afronden", ChecklistCategory.Medisch, 11, ChecklistPriority.High),
            Item("Kraamzorg regelen", ChecklistCategory.Administratie, 12, ChecklistPriority.High),
            Item("Zwangerschap melden bij werkgever", ChecklistCategory.Administratie, 14),
            Item("Kinderopvang orienteren en inschrijven", ChecklistCategory.Administratie, 16, ChecklistPriority.High),
            Item("Kinderwagen vergelijken", ChecklistCategory.Spullen, 18),
            Item("Autostoel uitzoeken", ChecklistCategory.Spullen, 20, ChecklistPriority.High),
            Item("Commode en ledikant regelen", ChecklistCategory.Babykamer, 22),
            Item("Babykamer verven en ventileren", ChecklistCategory.Babykamer, 24),
            Item("Geboorteplan bespreken", ChecklistCategory.Geboorte, 30),
            Item("Vluchttas klaarzetten", ChecklistCategory.Geboorte, 34, ChecklistPriority.High),
            Item("Geboortekaartje voorbereiden", ChecklistCategory.Algemeen, 32),
            Item("Zorgverzekering baby controleren", ChecklistCategory.NaGeboorte, 36),
            Item("Aangifte geboorte voorbereiden", ChecklistCategory.NaGeboorte, 37, ChecklistPriority.High),
            Item("Noodnummers en oppascontacten verzamelen", ChecklistCategory.Algemeen, 28)
        ];
    }
}
