namespace SaaSLoginConfigurator.Domain.Models;

public class EffectiveLoginPolicy
{
    public bool LocalLoginEnabled { get; init; }
    public bool GoogleLoginEnabled { get; init; }
    public bool MicrosoftLoginEnabled { get; init; }

    public int PasswordMinLength { get; init; }
    public int MaxFailedLoginAttempts { get; init; }

    public bool RequireDigit { get; init; }
    public bool RequireSpecialChar { get; init; }
}