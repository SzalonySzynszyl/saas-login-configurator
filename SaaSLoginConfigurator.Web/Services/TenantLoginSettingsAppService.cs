using Microsoft.EntityFrameworkCore;
using SaaSLoginConfigurator.Application.Common;
using SaaSLoginConfigurator.Application.Tenant;
using SaaSLoginConfigurator.Domain.Entities;
using SaaSLoginConfigurator.Infrastructure.Persistence;

namespace SaaSLoginConfigurator.Web.Services;

public class TenantLoginSettingsAppService
{
    private readonly ApplicationDbContext _db;
    private readonly IRequestContext _requestContext;

    public TenantLoginSettingsAppService(
        ApplicationDbContext db,
        IRequestContext requestContext)
    {
        _db = db;
        _requestContext = requestContext;
    }

    public async Task<TenantLoginSettingsEditorDto> GetEditorAsync(CancellationToken ct = default)
    {
        var tenantId = EnsureTenantAccess();

        var settings = await _db.TenantLoginSettings
            .SingleOrDefaultAsync(x => x.TenantId == tenantId, ct);

        if (settings is null)
            throw new InvalidOperationException("Nie znaleziono ustawień logowania dla tenanta.");

        var globalPolicy = await _db.GlobalLoginPolicies.SingleOrDefaultAsync(ct);

        if (globalPolicy is null)
            throw new InvalidOperationException("Nie znaleziono globalnej polityki logowania.");

        return new TenantLoginSettingsEditorDto
        {
            LocalLoginEnabled = settings.LocalLoginEnabled,
            GoogleLoginEnabled = settings.GoogleLoginEnabled,
            MicrosoftLoginEnabled = settings.MicrosoftLoginEnabled,
            PasswordMinLength = settings.PasswordMinLength,
            MaxFailedLoginAttempts = settings.MaxFailedLoginAttempts,
            RequireDigit = settings.RequireDigit,
            RequireSpecialChar = settings.RequireSpecialChar,

            AllowTenantToDisableLocalLogin = globalPolicy.AllowTenantToDisableLocalLogin,
            AllowGoogleLogin = globalPolicy.AllowGoogleLogin,
            AllowMicrosoftLogin = globalPolicy.AllowMicrosoftLogin,
            MinPasswordLengthFloor = globalPolicy.MinPasswordLengthFloor,
            MaxFailedLoginAttemptsCeiling = globalPolicy.MaxFailedLoginAttemptsCeiling,
            RequireDigitMandatory = globalPolicy.RequireDigitMandatory,
            RequireSpecialCharMandatory = globalPolicy.RequireSpecialCharMandatory,
            MaxExternalProvidersPerTenant = globalPolicy.MaxExternalProvidersPerTenant
        };
    }

    public async Task UpdateAsync(UpdateTenantLoginSettingsCommand cmd, CancellationToken ct = default)
    {
        var tenantId = EnsureTenantAccess();

        var settings = await _db.TenantLoginSettings
            .SingleOrDefaultAsync(x => x.TenantId == tenantId, ct);

        if (settings is null)
            throw new InvalidOperationException("Nie znaleziono ustawień logowania dla tenanta.");

        var globalPolicy = await _db.GlobalLoginPolicies.SingleOrDefaultAsync(ct);

        if (globalPolicy is null)
            throw new InvalidOperationException("Nie znaleziono globalnej polityki logowania.");

        ValidateAgainstHostPolicy(cmd, globalPolicy);

        settings.Update(
            cmd.LocalLoginEnabled,
            cmd.GoogleLoginEnabled,
            cmd.MicrosoftLoginEnabled,
            cmd.PasswordMinLength,
            cmd.MaxFailedLoginAttempts,
            cmd.RequireDigit,
            cmd.RequireSpecialChar);

        await _db.SaveChangesAsync(ct);
    }

    private Guid EnsureTenantAccess()
    {
        if (_requestContext.IsHostAdmin)
            throw new UnauthorizedAccessException("Ta sekcja jest przeznaczona dla TenantAdmin.");

        if (_requestContext.TenantId is null || _requestContext.TenantId == Guid.Empty)
            throw new UnauthorizedAccessException("Brak kontekstu tenanta.");

        return _requestContext.TenantId.Value;
    }

    private static void ValidateAgainstHostPolicy(
        UpdateTenantLoginSettingsCommand cmd,
        GlobalLoginPolicy globalPolicy)
    {
        if (!globalPolicy.AllowTenantToDisableLocalLogin && !cmd.LocalLoginEnabled)
            throw new InvalidOperationException("Host wymaga włączonego local login.");

        if (!globalPolicy.AllowGoogleLogin && cmd.GoogleLoginEnabled)
            throw new InvalidOperationException("Host zablokował Google login.");

        if (!globalPolicy.AllowMicrosoftLogin && cmd.MicrosoftLoginEnabled)
            throw new InvalidOperationException("Host zablokował Microsoft login.");

        if (cmd.PasswordMinLength < globalPolicy.MinPasswordLengthFloor)
            throw new InvalidOperationException(
                $"Minimalna długość hasła nie może być mniejsza niż {globalPolicy.MinPasswordLengthFloor}.");

        if (cmd.MaxFailedLoginAttempts > globalPolicy.MaxFailedLoginAttemptsCeiling)
            throw new InvalidOperationException(
                $"Maksymalna liczba błędnych prób nie może być większa niż {globalPolicy.MaxFailedLoginAttemptsCeiling}.");

        if (globalPolicy.RequireDigitMandatory && !cmd.RequireDigit)
            throw new InvalidOperationException("Host wymaga cyfry w haśle.");

        if (globalPolicy.RequireSpecialCharMandatory && !cmd.RequireSpecialChar)
            throw new InvalidOperationException("Host wymaga znaku specjalnego w haśle.");

        var enabledExternalProviders =
            (cmd.GoogleLoginEnabled ? 1 : 0) +
            (cmd.MicrosoftLoginEnabled ? 1 : 0);

        if (enabledExternalProviders > globalPolicy.MaxExternalProvidersPerTenant)
            throw new InvalidOperationException(
                $"Tenant może mieć maksymalnie {globalPolicy.MaxExternalProvidersPerTenant} zewnętrznych providerów.");
    }
}