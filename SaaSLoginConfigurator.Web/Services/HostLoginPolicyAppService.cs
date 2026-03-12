using Microsoft.EntityFrameworkCore;
using SaaSLoginConfigurator.Application.Common;
using SaaSLoginConfigurator.Application.Host;
using SaaSLoginConfigurator.Domain.Entities;
using SaaSLoginConfigurator.Infrastructure.Persistence;

namespace SaaSLoginConfigurator.Web.Services;

public class HostLoginPolicyAppService
{
    private readonly ApplicationDbContext _db;
    private readonly IRequestContext _requestContext;

    public HostLoginPolicyAppService(
        ApplicationDbContext db,
        IRequestContext requestContext)
    {
        _db = db;
        _requestContext = requestContext;
    }

    public async Task<GlobalLoginPolicy> GetAsync(CancellationToken ct = default)
    {
        EnsureHostAccess();

        var policy = await _db.GlobalLoginPolicies.SingleOrDefaultAsync(ct);

        if (policy is null)
            throw new InvalidOperationException("Nie znaleziono globalnej polityki logowania.");

        return policy;
    }

    public async Task UpdateAsync(UpdateGlobalLoginPolicyCommand cmd, CancellationToken ct = default)
    {
        EnsureHostAccess();

        var policy = await _db.GlobalLoginPolicies.SingleOrDefaultAsync(ct);

        if (policy is null)
            throw new InvalidOperationException("Nie znaleziono globalnej polityki logowania.");

        policy.Update(
            cmd.AllowTenantToDisableLocalLogin,
            cmd.AllowGoogleLogin,
            cmd.AllowMicrosoftLogin,
            cmd.MinPasswordLengthFloor,
            cmd.MaxFailedLoginAttemptsCeiling,
            cmd.RequireDigitMandatory,
            cmd.RequireSpecialCharMandatory,
            cmd.MaxExternalProvidersPerTenant);

        var tenantSettingsList = await _db.TenantLoginSettings.ToListAsync(ct);

        foreach (var settings in tenantSettingsList)
        {
            var normalized = NormalizeTenantSettings(settings, policy);

            settings.Update(
                normalized.LocalLoginEnabled,
                normalized.GoogleLoginEnabled,
                normalized.MicrosoftLoginEnabled,
                normalized.PasswordMinLength,
                normalized.MaxFailedLoginAttempts,
                normalized.RequireDigit,
                normalized.RequireSpecialChar);
        }

        await _db.SaveChangesAsync(ct);
    }

    private void EnsureHostAccess()
    {
        if (!_requestContext.IsHostAdmin)
            throw new UnauthorizedAccessException("Dostęp tylko dla HostAdmin.");
    }

    private static NormalizedTenantSettings NormalizeTenantSettings(
        TenantLoginSettings settings,
        GlobalLoginPolicy policy)
    {
        var localLoginEnabled =
            policy.AllowTenantToDisableLocalLogin
                ? settings.LocalLoginEnabled
                : true;

        var googleLoginEnabled =
            policy.AllowGoogleLogin && settings.GoogleLoginEnabled;

        var microsoftLoginEnabled =
            policy.AllowMicrosoftLogin && settings.MicrosoftLoginEnabled;

        var passwordMinLength =
            Math.Max(settings.PasswordMinLength, policy.MinPasswordLengthFloor);

        var maxFailedLoginAttempts =
            Math.Min(settings.MaxFailedLoginAttempts, policy.MaxFailedLoginAttemptsCeiling);

        var requireDigit =
            policy.RequireDigitMandatory || settings.RequireDigit;

        var requireSpecialChar =
            policy.RequireSpecialCharMandatory || settings.RequireSpecialChar;

        var enabledExternalProviders =
            (googleLoginEnabled ? 1 : 0) +
            (microsoftLoginEnabled ? 1 : 0);

        if (enabledExternalProviders > policy.MaxExternalProvidersPerTenant)
        {
            if (policy.MaxExternalProvidersPerTenant <= 0)
            {
                googleLoginEnabled = false;
                microsoftLoginEnabled = false;
            }
            else if (policy.MaxExternalProvidersPerTenant == 1)
            {
                if (googleLoginEnabled && microsoftLoginEnabled)
                {
                    microsoftLoginEnabled = false;
                }
            }
        }

        return new NormalizedTenantSettings
        {
            LocalLoginEnabled = localLoginEnabled,
            GoogleLoginEnabled = googleLoginEnabled,
            MicrosoftLoginEnabled = microsoftLoginEnabled,
            PasswordMinLength = passwordMinLength,
            MaxFailedLoginAttempts = maxFailedLoginAttempts,
            RequireDigit = requireDigit,
            RequireSpecialChar = requireSpecialChar
        };
    }

    private sealed class NormalizedTenantSettings
    {
        public bool LocalLoginEnabled { get; set; }
        public bool GoogleLoginEnabled { get; set; }
        public bool MicrosoftLoginEnabled { get; set; }
        public int PasswordMinLength { get; set; }
        public int MaxFailedLoginAttempts { get; set; }
        public bool RequireDigit { get; set; }
        public bool RequireSpecialChar { get; set; }
    }
}