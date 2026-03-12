namespace SaaSLoginConfigurator.Application.Host;

public class UpdateGlobalLoginPolicyCommand
{
    public bool AllowTenantToDisableLocalLogin { get; set; }
    public bool AllowGoogleLogin { get; set; }
    public bool AllowMicrosoftLogin { get; set; }

    public int MinPasswordLengthFloor { get; set; }
    public int MaxFailedLoginAttemptsCeiling { get; set; }

    public bool RequireDigitMandatory { get; set; }
    public bool RequireSpecialCharMandatory { get; set; }

    public int MaxExternalProvidersPerTenant { get; set; }
}