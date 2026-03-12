namespace SaaSLoginConfigurator.Domain.Entities;

public class GlobalLoginPolicy
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public bool AllowTenantToDisableLocalLogin { get; private set; }
    public bool AllowGoogleLogin { get; private set; }
    public bool AllowMicrosoftLogin { get; private set; }

    public int MinPasswordLengthFloor { get; private set; }
    public int MaxFailedLoginAttemptsCeiling { get; private set; }

    public bool RequireDigitMandatory { get; private set; }
    public bool RequireSpecialCharMandatory { get; private set; }

    public int MaxExternalProvidersPerTenant { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;

    private GlobalLoginPolicy()
    {
    }

    public GlobalLoginPolicy(
        bool allowTenantToDisableLocalLogin,
        bool allowGoogleLogin,
        bool allowMicrosoftLogin,
        int minPasswordLengthFloor,
        int maxFailedLoginAttemptsCeiling,
        bool requireDigitMandatory,
        bool requireSpecialCharMandatory,
        int maxExternalProvidersPerTenant)
    {
        Update(
            allowTenantToDisableLocalLogin,
            allowGoogleLogin,
            allowMicrosoftLogin,
            minPasswordLengthFloor,
            maxFailedLoginAttemptsCeiling,
            requireDigitMandatory,
            requireSpecialCharMandatory,
            maxExternalProvidersPerTenant);
    }

    public void Update(
        bool allowTenantToDisableLocalLogin,
        bool allowGoogleLogin,
        bool allowMicrosoftLogin,
        int minPasswordLengthFloor,
        int maxFailedLoginAttemptsCeiling,
        bool requireDigitMandatory,
        bool requireSpecialCharMandatory,
        int maxExternalProvidersPerTenant)
    {
        if (minPasswordLengthFloor < 1)
            throw new ArgumentException("Min password length must be >= 1.");

        if (maxFailedLoginAttemptsCeiling < 1)
            throw new ArgumentException("Max failed login attempts must be >= 1.");

        if (maxExternalProvidersPerTenant < 0)
            throw new ArgumentException("Max external providers must be >= 0.");

        AllowTenantToDisableLocalLogin = allowTenantToDisableLocalLogin;
        AllowGoogleLogin = allowGoogleLogin;
        AllowMicrosoftLogin = allowMicrosoftLogin;
        MinPasswordLengthFloor = minPasswordLengthFloor;
        MaxFailedLoginAttemptsCeiling = maxFailedLoginAttemptsCeiling;
        RequireDigitMandatory = requireDigitMandatory;
        RequireSpecialCharMandatory = requireSpecialCharMandatory;
        MaxExternalProvidersPerTenant = maxExternalProvidersPerTenant;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}