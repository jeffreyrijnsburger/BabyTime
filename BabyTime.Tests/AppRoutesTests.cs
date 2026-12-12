using BabyTime.Services;

namespace BabyTime.Tests;

public sealed class AppRoutesTests
{
    [Theory]
    [InlineData("/feeding", "/voeding")]
    [InlineData("/feeding/week", "/voeding/week")]
    [InlineData("/feeding/month", "/voeding/maand")]
    [InlineData("/PHOTOS/", "/fotos")]
    [InlineData("/purchases", "/aankopen")]
    [InlineData("/files", "/bestanden")]
    [InlineData("/babies", "/babyprofielen")]
    [InlineData("/checklist", "/taken")]
    [InlineData("/login", "/inloggen")]
    [InlineData("/logout", "/uitloggen")]
    [InlineData("/language", "/taal")]
    [InlineData("/files/download/42", "/bestanden/downloaden/42")]
    public void LegacyPathsHaveDutchCanonicalDestinations(string original, string expected) => Assert.Equal(expected, AppRoutes.CanonicalPath(original));

    [Theory]
    [InlineData("/voeding")]
    [InlineData("/inloggen")]
    [InlineData("/fotos")]
    [InlineData("/")]
    [InlineData("/uploads/files/photo.jpg")]
    [InlineData("/files/download/not-a-number")]
    public void CanonicalAndAssetPathsDoNotRedirect(string path) => Assert.Null(AppRoutes.CanonicalPath(path));
}
