using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Revora.Application.Common;
using Revora.Infrastructure.Persistence;
using Revora.Api.Security;

namespace  Revora.Api.Controllers;

public class HomeController : Controller
{
    private readonly RevoraDbContext _db;
    private readonly ICurrentTenant _tenant;

    public HomeController(RevoraDbContext db, ICurrentTenant tenant)
    {
        _db = db;
        _tenant = tenant;
    }
    public IActionResult Index()
    {
        return View();
    }

    [Authorize]
    public async Task<IActionResult> Secure()
    {
        var customers = await _db.Customers.CountAsync();
        return Content($"CurrentTenant.TenantId = {_tenant.TenantId}. Customers visible to this company: {customers}");
    }
    [Authorize(Roles = "Tenant Admin")]
    public IActionResult AdminOnly()
    {
        return Content("Admin area");
    }

    [Authorize(Roles = "Finance Agent")]
    public IActionResult FinanceOnly()
    {
        return Content("Finance area");
    }

    [Authorize]
    [RequireModule("CASHFLOW AI")]
    public IActionResult Cashflow()
    {
        return Content("CASHFLOW AI is enabled for your company");
    }
}

