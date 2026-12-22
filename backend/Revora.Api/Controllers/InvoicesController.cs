using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Revora.Api.Models;
using Revora.Api.Security;
using Revora.Application.Common;
using Revora.Application.Invoicing;
using Revora.Domain.Entities;
using Revora.Domain.Enums;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Controllers;

[Authorize(Roles = "Tenant Admin,Finance Agent")]
[RequireModule("CASHFLOW AI")]
public class InvoicesController : Controller
{
    private readonly RevoraDbContext _db;
    private readonly ICurrentTenant _tenant;

    public InvoicesController(RevoraDbContext db, ICurrentTenant tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ---------- list ----------
    public async Task<IActionResult> Index()
    {
        var rows = await (from i in _db.Invoices
                          join c in _db.Customers on i.CustomerId equals c.CustomerId
                          orderby i.InvoiceId descending
                          select new InvoiceRow
                          {
                              InvoiceId = i.InvoiceId,
                              InvoiceNumber = i.InvoiceNumber,
                              CustomerName = c.Name,
                              DueDate = i.DueDate,
                              Total = i.TotalAmount,
                              Balance = i.TotalAmount
                                  - i.Payments.Where(p => p.Status == PaymentStatus.Valid).Sum(p => p.Amount),
                              Status = i.Status
                          }).ToListAsync();

        return View(rows);
    }

    // ---------- create ----------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new InvoiceFormViewModel();
        for (var i = 0; i < 5; i++) model.Lines.Add(new InvoiceLineForm());
        await FillCustomers(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InvoiceFormViewModel model)
    {
        // 1. turn the filled form rows into calculator inputs
        var inputs = new List<LineInput>();
        var descriptions = new List<string>();

        for (var i = 0; i < model.Lines.Count; i++)
        {
            var l = model.Lines[i];
            if (l.IsBlank) continue;

            if (l.Quantity is null || l.UnitPrice is null || string.IsNullOrWhiteSpace(l.Description))
            {
                ModelState.AddModelError("", $"Row {i + 1}: description, quantity and unit price are required.");
                continue;
            }

            inputs.Add(new LineInput(l.Quantity.Value, l.UnitPrice.Value, l.DiscountPercent, l.DiscountAmount, l.TaxRate ?? 0m));
            descriptions.Add(l.Description.Trim());
        }

        // 2. business-rule validation (M5, M6, D2)
        foreach (var error in InvoiceCalculator.Validate(inputs))
            ModelState.AddModelError("", error);

        if (model.DueDate.Date < DateTime.UtcNow.Date)
            ModelState.AddModelError(nameof(model.DueDate), "The due date cannot be in the past.");

        // 3. the tenant filter makes this false for another company's customer
        if (model.CustomerId > 0 && !await _db.Customers.AnyAsync(c => c.CustomerId == model.CustomerId))
            ModelState.AddModelError(nameof(model.CustomerId), "Customer not found.");

        if (!ModelState.IsValid)
        {
            await FillCustomers(model);
            return View(model);
        }

        // 4. calculate and save as Draft
        var totals = InvoiceCalculator.Calculate(inputs);
        var number = $"INV-{DateTime.UtcNow.Year}-{(await _db.Invoices.CountAsync()) + 1:D4}";

        var invoice = new Invoice
        {
            TenantId = _tenant.TenantId,
            CustomerId = model.CustomerId,
            InvoiceNumber = number,
            IssueDate = DateTime.UtcNow.Date,
            // PostgreSQL "timestamptz" only accepts UTC dates
            DueDate = DateTime.SpecifyKind(model.DueDate.Date, DateTimeKind.Utc),
            TotalAmount = totals.Total,
            Status = InvoiceStatus.Draft
        };

        for (var i = 0; i < inputs.Count; i++)
        {
            invoice.Lines.Add(new InvoiceLine
            {
                Description = descriptions[i],
                Quantity = inputs[i].Quantity,
                UnitPrice = inputs[i].UnitPrice,
                DiscountPercent = inputs[i].DiscountPercent,
                DiscountAmount = inputs[i].DiscountAmount,
                TaxRate = inputs[i].TaxRate
            });
        }

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        AddAudit("InvoiceCreated", invoice.InvoiceId);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = invoice.InvoiceId });
    }

    // ---------- details ----------
    public async Task<IActionResult> Details(int id)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.InvoiceId == id);
        if (invoice is null) return NotFound();

        var customerName = await _db.Customers
            .Where(c => c.CustomerId == invoice.CustomerId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync();

        var rows = invoice.Lines.Select(l => new InvoiceLineRow
        {
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            Result = InvoiceCalculator.CalculateLine(
                new LineInput(l.Quantity, l.UnitPrice, l.DiscountPercent, l.DiscountAmount, l.TaxRate))
        }).ToList();

        return View(new InvoiceDetailsViewModel
        {
            Invoice = invoice,
            CustomerName = customerName ?? "(unknown)",
            Lines = rows,
            Subtotal = rows.Sum(r => r.Result.Net),
            TaxTotal = rows.Sum(r => r.Result.Tax)
        });
    }

    // ---------- issue ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(int id)
    {
        var invoice = await _db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.InvoiceId == id);
        if (invoice is null) return NotFound();

        if (invoice.Status != InvoiceStatus.Draft || invoice.Lines.Count == 0)
        {
            TempData["Error"] = "Only a draft invoice with at least one line can be issued.";
            return RedirectToAction(nameof(Details), new { id });
        }

                invoice.Status = InvoiceStatusCalculator.Evaluate(
            InvoiceStatus.Issued, invoice.TotalAmount, 0m, invoice.DueDate, DateTime.UtcNow.Date);
        invoice.IssueDate = DateTime.UtcNow.Date;

        _db.TimelineEvents.Add(new TimelineEvent
        {
            TenantId = _tenant.TenantId,
            CustomerId = invoice.CustomerId,
            UserId = CurrentUserId,
            EventType = "InvoiceIssued",
            Description = $"Invoice {invoice.InvoiceNumber} issued for {invoice.TotalAmount:0.00}",
            SourceModule = "CASHFLOW_AI"
        });
        AddAudit("InvoiceIssued", invoice.InvoiceId);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- cancel (D7) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var invoice = await _db.Invoices.Include(i => i.Payments).FirstOrDefaultAsync(i => i.InvoiceId == id);
        if (invoice is null) return NotFound();

        if (invoice.Status is not (InvoiceStatus.Draft or InvoiceStatus.Issued or InvoiceStatus.Overdue))
        {
            TempData["Error"] = $"An invoice that is {invoice.Status} cannot be cancelled.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (invoice.Payments.Any(p => p.Status == PaymentStatus.Valid))
        {
            TempData["Error"] = "This invoice has valid payments. Cancel the payments first.";
            return RedirectToAction(nameof(Details), new { id });
        }

        invoice.Status = InvoiceStatus.Cancelled;
        AddAudit("InvoiceCancelled", invoice.InvoiceId);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- helpers ----------
    private void AddAudit(string action, int invoiceId)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = _tenant.TenantId,
            UserId = CurrentUserId,
            Action = action,
            EntityName = "Invoice",
            EntityId = invoiceId
        });
    }

    private async Task FillCustomers(InvoiceFormViewModel model)
    {
        model.Customers = await _db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.CustomerId.ToString()))
            .ToListAsync();
    }
}