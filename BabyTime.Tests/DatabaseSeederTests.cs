using BabyTime.Data;

namespace BabyTime.Tests;

public sealed class DatabaseSeederTests
{
    [Fact]
    public void ValidateParentAccounts_AllowsExactlyTwoParents()
    {
        var parents = new[]
        {
            new SeedParentAccount { Email = "one@example.com", Password = "LongPassword!1", DisplayName = "One" },
            new SeedParentAccount { Email = "two@example.com", Password = "LongPassword!2", DisplayName = "Two" }
        };

        DatabaseSeeder.ValidateParentAccounts(parents);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void ValidateParentAccounts_RejectsAnythingOtherThanTwoParents(int count)
    {
        var parents = Enumerable.Range(1, count)
            .Select(index => new SeedParentAccount
            {
                Email = $"parent{index}@example.com",
                Password = "LongPassword!1",
                DisplayName = $"Parent {index}"
            })
            .ToArray();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            DatabaseSeeder.ValidateParentAccounts(parents));

        Assert.Contains("exactly two", exception.Message);
    }
}
