namespace SaaSLoginConfigurator.Application.Tenant;

public class TenantLoginSettingsEditorDto
{
    public bool LocalLoginEnabled { get; set; }
    public bool GoogleLoginEnabled { get; set; }
    public bool MicrosoftLoginEnabled { get; set; }

    public int PasswordMinLength { get; set; }
    public int MaxFailedLoginAttempts { get; set; }

    public bool RequireDigit { get; set; }
    public bool RequireSpecialChar { get; set; }

    public bool AllowTenantToDisableLocalLogin { get; set; }
    public bool AllowGoogleLogin { get; set; }
    public bool AllowMicrosoftLogin { get; set; }

    public int MinPasswordLengthFloor { get; set; }
    public int MaxFailedLoginAttemptsCeiling { get; set; }

    public bool RequireDigitMandatory { get; set; }
    public bool RequireSpecialCharMandatory { get; set; }

    public int MaxExternalProvidersPerTenant { get; set; }
}