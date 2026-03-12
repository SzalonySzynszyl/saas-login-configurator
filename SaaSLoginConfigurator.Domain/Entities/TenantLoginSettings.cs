namespace SaaSLoginConfigurator.Domain.Entities;

public class TenantLoginSettings
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; }

    public bool LocalLoginEnabled { get; private set; } = true;
    public bool GoogleLoginEnabled { get; private set; }
    public bool MicrosoftLoginEnabled { get; private set; }

    public int PasswordMinLength { get; private set; } = 10;
    public int MaxFailedLoginAttempts { get; private set; } = 5;

    public bool RequireDigit { get; private set; } = true;
    public bool RequireSpecialChar { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    private TenantLoginSettings()
    {
    }

    public TenantLoginSettings(
        Guid tenantId,
        bool localLoginEnabled,
        bool googleLoginEnabled,
        bool microsoftLoginEnabled,
        int passwordMinLength,
        int maxFailedLoginAttempts,
        bool requireDigit,
        bool requireSpecialChar)
    {
        TenantId = tenantId;

        Update(
            localLoginEnabled,
            googleLoginEnabled,
            microsoftLoginEnabled,
            passwordMinLength,
            maxFailedLoginAttempts,
            requireDigit,
            requireSpecialChar);
    }

    public void Update(
        bool localLoginEnabled,
        bool googleLoginEnabled,
        bool microsoftLoginEnabled,
        int passwordMinLength,
        int maxFailedLoginAttempts,
        bool requireDigit,
        bool requireSpecialChar)
    {
        LocalLoginEnabled = localLoginEnabled;
        GoogleLoginEnabled = googleLoginEnabled;
        MicrosoftLoginEnabled = microsoftLoginEnabled;
        PasswordMinLength = passwordMinLength;
        MaxFailedLoginAttempts = maxFailedLoginAttempts;
        RequireDigit = requireDigit;
        RequireSpecialChar = requireSpecialChar;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}