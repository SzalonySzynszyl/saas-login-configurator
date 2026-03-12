using System.Security.Claims;
using SaaSLoginConfigurator.Application.Common;

namespace SaaSLoginConfigurator.Web.Auth;

public class RequestContext : IRequestContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public RequestContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public Guid? TenantId
    {
        get
        {
            var raw = User?.FindFirstValue("tenant_id");
            return Guid.TryParse(raw, out var tenantId) ? tenantId : null;
        }
    }

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public bool IsHostAdmin => User?.IsInRole("HostAdmin") ?? false;
    public bool IsTenantAdmin => User?.IsInRole("TenantAdmin") ?? false;
}