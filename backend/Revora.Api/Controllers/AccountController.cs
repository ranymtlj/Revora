using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Revora.Api.Models;
using Revora.Infrastructure.Persistence;
using Revora.Domain.Entities;   // controllers already have a property called "User"

namespace Revora.Api.Controllers;

public class AccountController : Controller
{
    private readonly RevoraDbContext _db;

    public AccountController(RevoraDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        // the ONE place we skip the tenant filter: we don't know the tenant yet
        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == model.Email && u.IsActive);

        var passwordOk = user is not null &&
            new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, model.Password)
                != PasswordVerificationResult.Failed;

        if (!passwordOk || user is null)
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.TenantId == user.TenantId);
        if (tenant is null || tenant.status != "Active")
        {
            ModelState.AddModelError("", "This company account is not active.");
            return View(model);
        }

        var roles = await (from ur in _db.UserRoles
                           join r in _db.Roles on ur.RoleId equals r.RoleId
                           where ur.UserId == user.UserId
                           select r.RoleName).ToListAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new("tenant_id", user.TenantId.ToString())
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }
}