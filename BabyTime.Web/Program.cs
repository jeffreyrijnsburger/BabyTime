using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using BabyTime.Components;
using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

var protection = builder.Services.AddDataProtection().SetApplicationName("BabyTime");
if (builder.Configuration["DataProtection:KeyPath"] is { Length: > 0 } keyPath)
{
    protection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
    if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi(protectToLocalMachine: true);
}

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'Postgres' was not found.");

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
var dataSource = dataSourceBuilder.Build();
builder.Services.AddSingleton(dataSource);
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(dataSource));
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(dataSource), ServiceLifetime.Scoped);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AndroidBrowserFlows>();
builder.Services.AddScoped<FeedingService>();
builder.Services.AddScoped<PumpingLog>();

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = AppRoutes.Login;
    options.AccessDeniedPath = AppRoutes.Login;
    options.Cookie.Name = "BabyTime.Auth";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.SlidingExpiration = true;
    options.Events.OnValidatePrincipal = async context =>
    {
        if (context.Principal?.HasClaim(claim => claim.Type == TrustedAndroidSessions.DeviceClaim) == true)
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            if (!await TrustedAndroidSessions.IsTrustedAsync(db, context.Principal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                return;
            }
        }

        await SecurityStampValidator.ValidatePrincipalAsync(context);
    };
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.OnRefreshingPrincipal = context =>
    {
        if (context.CurrentPrincipal?.FindFirstValue(TrustedAndroidSessions.DeviceClaim) is { } deviceId &&
            context.NewPrincipal?.Identity is ClaimsIdentity identity &&
            !identity.HasClaim(claim => claim.Type == TrustedAndroidSessions.DeviceClaim))
            identity.AddClaim(new Claim(TrustedAndroidSessions.DeviceClaim, deviceId));
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddLocalization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddControllersWithViews();
builder.Services.Configure<HubOptions>(options =>
{
    options.MaximumReceiveMessageSize = 25 * 1024 * 1024;
});
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<AuthenticationStateProvider, TrustedAndroidAuthenticationStateProvider>();
builder.Services.AddScoped<BabyDashboardService>();
builder.Services.AddScoped<ChecklistPhotoStorage>();
builder.Services.AddScoped<FileStorage>();
builder.Services.AddScoped<UiText>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

var supportedCultures = UiText.Languages
    .Select(language => CultureInfo.GetCultureInfo(language.Culture))
    .ToArray();

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(UiText.DefaultCulture),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive, noimageindex";
    await next();
});

app.Use(async (context, next) =>
{
    if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) &&
        AppRoutes.CanonicalPath(context.Request.Path.Value ?? "/") is { } canonical)
    {
        context.Response.Redirect(canonical + context.Request.QueryString, permanent: true);
        return;
    }
    await next();
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/uploads", out var uploadedPath))
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            uploadedPath.StartsWithSegments("/files") ||
            !string.Equals(Path.GetExtension(uploadedPath.Value), ".jpg", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.Headers.CacheControl = "private, no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    }

    await next();
});
app.UseStaticFiles();
app.UseAuthorization();
app.UseAntiforgery();

IResult SwitchLanguage(
    string culture,
    string? returnUrl,
    HttpContext httpContext)
{
    if (!supportedCultures.Any(supported => supported.Name == culture))
    {
        culture = UiText.DefaultCulture;
    }

    httpContext.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = !app.Environment.IsDevelopment()
        });

    return Results.LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
}

app.MapGet(AppRoutes.Language, SwitchLanguage).AllowAnonymous();
app.MapGet("/language", SwitchLanguage).AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

try
{
    await DatabaseSeeder.SeedAsync(app.Services);
}
catch (NpgsqlException ex) when (app.Environment.IsDevelopment())
{
    app.Logger.LogWarning(
        ex,
        "PostgreSQL is unavailable. Skipping database migration and seeding in Development. Start it with `docker compose up -d`.");
}

app.Run();
