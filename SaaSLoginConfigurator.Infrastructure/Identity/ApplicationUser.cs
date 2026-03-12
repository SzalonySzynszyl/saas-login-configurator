using Microsoft.AspNetCore.Identity;

namespace SaaSLoginConfigurator.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public Guid? TenantId { get; set; }
    public bool IsHostUser { get; set; }
}