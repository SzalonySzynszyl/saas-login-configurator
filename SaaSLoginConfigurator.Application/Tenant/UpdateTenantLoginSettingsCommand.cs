namespace SaaSLoginConfigurator.Application.Tenant;

public class UpdateTenantLoginSettingsCommand
{
    public bool LocalLoginEnabled { get; set; }
    public bool GoogleLoginEnabled { get; set; }
    public bool MicrosoftLoginEnabled { get; set; }
    public int PasswordMinLength { get; set; }
    public int MaxFailedLoginAttempts { get; set; }
    public bool RequireDigit { get; set; }
    public bool RequireSpecialChar { get; set; }
}