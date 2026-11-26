using CardapioAdmin.Models;
using CardapioAdmin.Data;
using CardapioAdmin.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);
var bootstrapAdministrator = args.Any(argument =>
    argument.Equals("--bootstrap-admin", StringComparison.OrdinalIgnoreCase)
    || argument.StartsWith("--bootstrap-admin=", StringComparison.OrdinalIgnoreCase));
var isDevelopment = builder.Environment.IsDevelopment();
var cookieSecurePolicy = isDevelopment
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;
var adminCookieName = isDevelopment
    ? "CardapioAdmin.Dev"
    : "__Host-CardapioAdmin";
var antiforgeryCookieName = isDevelopment
    ? "CardapioAntiforgery.Dev"
    : "__Host-CardapioAntiforgery";

// Add services to the container.
builder.Services.AddControllersWithViews();

var cardapioConnectionString = GetRequiredConnectionString(builder.Configuration, "CardapioOnline");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(cardapioConnectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = adminCookieName;
    options.Cookie.HttpOnly = true;
    options.Cookie.Path = "/";
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
});

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = antiforgeryCookieName;
    options.Cookie.HttpOnly = true;
    options.Cookie.Path = "/";
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentLoja, CurrentLoja>();
builder.Services.AddScoped<IAuthorizationHandler, StoreAccessHandler>();

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole(AdminRoles.SystemAdministrator, AdminRoles.StoreAdministrator)
        .Build();

    options.AddPolicy(AdminPolicies.SystemAdministration, policy =>
        policy.RequireRole(AdminRoles.SystemAdministrator));

    options.AddPolicy(AdminPolicies.StoreAccess, policy =>
        policy.AddRequirements(new StoreAccessRequirement()));
});

if (!bootstrapAdministrator)
{
    var legacyConnectionString = GetRequiredConnectionString(builder.Configuration, "LegacyCardapio");
    builder.Services.AddDbContext<CardapioBebidasContext>(options =>
        options.UseSqlServer(legacyConnectionString));
}

var app = builder.Build();

if (bootstrapAdministrator)
{
    await IdentityBootstrapper.CreateFirstAdministratorAsync(app.Services, builder.Configuration);
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

var cultura = new CultureInfo("pt-BR");

var opcoesCultura = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new[] { cultura },
    SupportedUICultures = new[] { cultura }
};

app.UseRequestLocalization(opcoesCultura);

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static string GetRequiredConnectionString(IConfiguration configuration, string name)
{
    var connectionString = configuration.GetConnectionString(name);
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            $"Connection string 'ConnectionStrings:{name}' is missing. Configure it using User Secrets or environment variables.");
    }

    return connectionString;
}
