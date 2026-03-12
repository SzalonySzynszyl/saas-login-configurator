using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SaaSLoginConfigurator.Application.Common;
using SaaSLoginConfigurator.Application.Host;
using SaaSLoginConfigurator.Application.Tenant;
using SaaSLoginConfigurator.Domain.Entities;
using SaaSLoginConfigurator.Domain.Services;
using SaaSLoginConfigurator.Infrastructure.Identity;
using SaaSLoginConfigurator.Infrastructure.Persistence;
using SaaSLoginConfigurator.Web.Auth;
using SaaSLoginConfigurator.Web.Components;
using SaaSLoginConfigurator.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=app.db"));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IRequestContext, RequestContext>();
builder.Services.AddScoped<LoginPolicyDomainService>();
builder.Services.AddScoped<TenantLoginSettingsAppService>();
builder.Services.AddScoped<HostLoginPolicyAppService>();

var app = builder.Build();

// Seed + migrate
await SeedDataAsync(app);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/account/login", async (
    [FromForm] string email,
    [FromForm] string password,
    [FromForm] string? rememberMe,
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) =>
{
    var login = (email ?? string.Empty).Trim();

    if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
    {
        var url = QueryHelpers.AddQueryString("/login", "error", "Uzupełnij login i hasło.");
        return Results.Redirect(url);
    }

    var user = await userManager.FindByNameAsync(login)
               ?? await userManager.FindByEmailAsync(login);

    if (user is null)
    {
        var url = QueryHelpers.AddQueryString("/login", "error", "Nie znaleziono użytkownika.");
        return Results.Redirect(url);
    }

    var result = await signInManager.PasswordSignInAsync(
        user,
        password,
        isPersistent: !string.IsNullOrWhiteSpace(rememberMe),
        lockoutOnFailure: true);

    if (result.Succeeded)
        return Results.Redirect("/");

    if (result.IsLockedOut)
    {
        var url = QueryHelpers.AddQueryString("/login", "error", "Konto jest zablokowane.");
        return Results.Redirect(url);
    }

    {
        var url = QueryHelpers.AddQueryString("/login", "error", "Nieprawidłowy login lub hasło.");
        return Results.Redirect(url);
    }
});

app.MapGet("/account/logout", async (SignInManager<ApplicationUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.Redirect("/");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static async Task SeedDataAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    await db.Database.MigrateAsync();

    var roles = new[] { "HostAdmin", "TenantAdmin" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    var globalPolicy = await db.GlobalLoginPolicies.SingleOrDefaultAsync();
    if (globalPolicy is null)
    {
        globalPolicy = new GlobalLoginPolicy(
            allowTenantToDisableLocalLogin: true,
            allowGoogleLogin: true,
            allowMicrosoftLogin: true,
            minPasswordLengthFloor: 10,
            maxFailedLoginAttemptsCeiling: 5,
            requireDigitMandatory: true,
            requireSpecialCharMandatory: false,
            maxExternalProvidersPerTenant: 2);

        db.GlobalLoginPolicies.Add(globalPolicy);
        await db.SaveChangesAsync();
    }

    var tenant = await db.Tenants.SingleOrDefaultAsync(x => x.Name == "Acme");
    if (tenant is null)
    {
        tenant = new Tenant("Acme");
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
    }

    var tenantSettings = await db.TenantLoginSettings
        .SingleOrDefaultAsync(x => x.TenantId == tenant.Id);

    if (tenantSettings is null)
    {
        tenantSettings = new TenantLoginSettings(
            tenantId: tenant.Id,
            localLoginEnabled: true,
            googleLoginEnabled: false,
            microsoftLoginEnabled: false,
            passwordMinLength: 10,
            maxFailedLoginAttempts: 5,
            requireDigit: true,
            requireSpecialChar: false);

        db.TenantLoginSettings.Add(tenantSettings);
        await db.SaveChangesAsync();
    }

    const string hostEmail = "host@local";
    const string hostPassword = "Host123!";

    var hostUser = await userManager.FindByEmailAsync(hostEmail);
    if (hostUser is null)
    {
        hostUser = new ApplicationUser
        {
            UserName = hostEmail,
            Email = hostEmail,
            EmailConfirmed = true,
            IsHostUser = true,
            TenantId = null
        };

        var createHostResult = await userManager.CreateAsync(hostUser, hostPassword);
        if (!createHostResult.Succeeded)
        {
            throw new Exception("Failed to create host admin: " +
                string.Join("; ", createHostResult.Errors.Select(e => e.Description)));
        }

        var addRoleResult = await userManager.AddToRoleAsync(hostUser, "HostAdmin");
        if (!addRoleResult.Succeeded)
        {
            throw new Exception("Failed to assign HostAdmin role.");
        }
    }

    const string tenantAdminEmail = "tenantadmin@acme.local";
    const string tenantAdminPassword = "Tenant123!";

    var tenantAdmin = await userManager.FindByEmailAsync(tenantAdminEmail);
    if (tenantAdmin is null)
    {
        tenantAdmin = new ApplicationUser
        {
            UserName = tenantAdminEmail,
            Email = tenantAdminEmail,
            EmailConfirmed = true,
            IsHostUser = false,
            TenantId = tenant.Id
        };

        var createTenantAdminResult = await userManager.CreateAsync(tenantAdmin, tenantAdminPassword);
        if (!createTenantAdminResult.Succeeded)
        {
            throw new Exception("Failed to create tenant admin: " +
                string.Join("; ", createTenantAdminResult.Errors.Select(e => e.Description)));
        }

        var addRoleResult = await userManager.AddToRoleAsync(tenantAdmin, "TenantAdmin");
        if (!addRoleResult.Succeeded)
        {
            throw new Exception("Failed to assign TenantAdmin role.");
        }

        var claimResult = await userManager.AddClaimAsync(
            tenantAdmin,
            new System.Security.Claims.Claim("tenant_id", tenant.Id.ToString()));

        if (!claimResult.Succeeded)
        {
            throw new Exception("Failed to add tenant_id claim.");
        }
    }
}