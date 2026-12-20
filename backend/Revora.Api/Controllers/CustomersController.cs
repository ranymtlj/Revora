using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Revora.Api.Models;
using Revora.Api.Security;
using Revora.Application.Common;
using Revora.Domain.Entities;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Controllers;

[Authorize(Roles = "Tenant Admin,Support Agent")]
[RequireModule("SERVIQ")]
public class CustomersController : Controller
{
    private readonly RevoraDbContext _db;
    private readonly ICurrentTenant _tenant;

    public CustomersController(RevoraDbContext db, ICurrentTenant tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ---------- list + search ----------
    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Customers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(term) || c.Email.ToLower().Contains(term));
        }

        ViewData["Query"] = q;
        var customers = await query.OrderBy(c => c.Name).ToListAsync();
        return View(customers);
    }

    // ---------- create ----------
    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new CustomerFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);

        var customer = new Customer
        {
            TenantId = _tenant.TenantId,   // from the login, never from the form
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Phone = model.Phone?.Trim() ?? string.Empty,
            CompanyName = model.CompanyName?.Trim() ?? string.Empty
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();   // now customer.CustomerId exists

        _db.TimelineEvents.Add(new TimelineEvent
        {
            TenantId = _tenant.TenantId,
            CustomerId = customer.CustomerId,
            UserId = CurrentUserId,
            EventType = "CustomerCreated",
            Description = $"Customer {customer.Name} created",
            SourceModule = "SERVIQ"
        });
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // ---------- edit ----------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // FirstOrDefaultAsync keeps the tenant filter. FindAsync would not.
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.CustomerId == id);
        if (customer is null) return NotFound();

        return View("Form", new CustomerFormViewModel
        {
            CustomerId = customer.CustomerId,
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            CompanyName = customer.CompanyName
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.CustomerId == model.CustomerId);
        if (customer is null) return NotFound();

        customer.Name = model.Name.Trim();
        customer.Email = model.Email.Trim();
        customer.Phone = model.Phone?.Trim() ?? string.Empty;
        customer.CompanyName = model.CompanyName?.Trim() ?? string.Empty;
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}