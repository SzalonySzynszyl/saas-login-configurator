using SaaSLoginConfigurator.Domain.Entities;
using SaaSLoginConfigurator.Domain.Models;
using System.Text.RegularExpressions;

namespace SaaSLoginConfigurator.Domain.Services;

public class LoginPolicyDomainService
{
    public IReadOnlyList<string> ValidateTenantSettings(
        GlobalLoginPolicy host,
        TenantLoginSettings tenant)
    {
        var errors = new List<string>();

        if (!host.AllowTenantToDisableLocalLogin && !tenant.LocalLoginEnabled)
            errors.Add("Host nie pozwala wyłączyć logowania lokalnego.");

        if (!host.AllowGoogleLogin && tenant.GoogleLoginEnabled)
            errors.Add("Google login jest globalnie wyłączony przez Host.");

        if (!host.AllowMicrosoftLogin && tenant.MicrosoftLoginEnabled)
            errors.Add("Microsoft login jest globalnie wyłączony przez Host.");

        if (tenant.PasswordMinLength < host.MinPasswordLengthFloor)
            errors.Add($"Minimalna długość hasła musi być >= {host.MinPasswordLengthFloor}.");

        if (tenant.MaxFailedLoginAttempts > host.MaxFailedLoginAttemptsCeiling)
            errors.Add($"Maksymalna liczba prób logowania musi być <= {host.MaxFailedLoginAttemptsCeiling}.");

        if (host.RequireDigitMandatory && !tenant.RequireDigit)
            errors.Add("Host wymaga cyfry w haśle.");

        if (host.RequireSpecialCharMandatory && !tenant.RequireSpecialChar)
            errors.Add("Host wymaga znaku specjalnego w haśle.");

        var externalProvidersCount =
            (tenant.GoogleLoginEnabled ? 1 : 0) +
            (tenant.MicrosoftLoginEnabled ? 1 : 0);

        if (externalProvidersCount > host.MaxExternalProvidersPerTenant)
            errors.Add($"Liczba zewnętrznych providerów nie może przekraczać {host.MaxExternalProvidersPerTenant}.");

        return errors;
    }

    public EffectiveLoginPolicy BuildEffectivePolicy(
        GlobalLoginPolicy host,
        TenantLoginSettings tenant)
    {
        return new EffectiveLoginPolicy
        {
            LocalLoginEnabled = host.AllowTenantToDisableLocalLogin
                ? tenant.LocalLoginEnabled
                : true,

            GoogleLoginEnabled = host.AllowGoogleLogin && tenant.GoogleLoginEnabled,
            MicrosoftLoginEnabled = host.AllowMicrosoftLogin && tenant.MicrosoftLoginEnabled,

            PasswordMinLength = Math.Max(host.MinPasswordLengthFloor, tenant.PasswordMinLength),

            MaxFailedLoginAttempts = Math.Min(
                host.MaxFailedLoginAttemptsCeiling,
                tenant.MaxFailedLoginAttempts),

            RequireDigit = host.RequireDigitMandatory || tenant.RequireDigit,
            RequireSpecialChar = host.RequireSpecialCharMandatory || tenant.RequireSpecialChar
        };
    }

    public IReadOnlyList<string> ValidatePassword(EffectiveLoginPolicy policy, string password)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add("Hasło jest wymagane.");
            return errors;
        }

        if (password.Length < policy.PasswordMinLength)
            errors.Add($"Hasło musi mieć co najmniej {policy.PasswordMinLength} znaków.");

        if (policy.RequireDigit && !password.Any(char.IsDigit))
            errors.Add("Hasło musi zawierać cyfrę.");

        if (policy.RequireSpecialChar && !Regex.IsMatch(password, @"[^a-zA-Z0-9]"))
            errors.Add("Hasło musi zawierać znak specjalny.");

        return errors;
    }
}