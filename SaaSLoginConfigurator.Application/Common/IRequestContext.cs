namespace SaaSLoginConfigurator.Application.Common;

public interface IRequestContext
{
    string? UserId { get; }
    Guid? TenantId { get; }
    bool IsAuthenticated { get; }
    bool IsHostAdmin { get; }
    bool IsTenantAdmin { get; }
}