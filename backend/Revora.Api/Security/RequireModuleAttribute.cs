using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Security;

// usage: [RequireModule("CASHFLOW AI")]
public class RequireModuleAttribute : TypeFilterAttribute
{
    public RequireModuleAttribute(string moduleName) : base(typeof(RequireModuleFilter))
    {
        Arguments = new object[] { moduleName };
    }
}

public class RequireModuleFilter : IAsyncAuthorizationFilter
{
    private readonly RevoraDbContext _db;
    private readonly string _moduleName;

    public RequireModuleFilter(RevoraDbContext db, string moduleName)
    {
        _db = db;
        _moduleName = moduleName;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // not signed in: leave it to [Authorize], which redirects to the login page
        if (context.HttpContext.User.Identity?.IsAuthenticated != true) return;

        // TenantModules wears the ITenantOwned badge, so the tenant filter
        // already limits this query to the signed-in company
        var enabled = await (from tm in _db.TenantModules
            join m in _db.Modules on tm.ModuleId equals m.ModuleId
            where m.ModuleName == _moduleName && tm.IsEnabled
            select tm).AnyAsync();

        if (!enabled) context.Result = new ForbidResult();
    }
}