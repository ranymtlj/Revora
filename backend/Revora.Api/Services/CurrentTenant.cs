using Revora.Application.Common;

namespace Revora.Api.Services;

public class CurrentTenant : ICurrentTenant
{
    private readonly IHttpContextAccessor _http;

    public CurrentTenant(IHttpContextAccessor http)
    {
        _http = http;
    }

    public int TenantId
    {
        get
        {
            var claim = _http.HttpContext?.User.FindFirst("tenant_id")?.Value;
            return int.TryParse(claim, out var id) ? id : 0;
        }
    }
}

