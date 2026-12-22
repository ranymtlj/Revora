using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Revora.Api.Security;
using Revora.Application.Common;
using Revora.Application.Invoicing;
using Revora.Domain.Entities;
using Revora.Domain.Enums;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Controllers;

[Authorize(Roles = "Tenant Admin,Finance Agent")]
[RequireModule("CASHFLOW AI")]
public class PaymentsController : Controller
{
    private readonly RevoraDbContext _db;
    private readonly ICurrentTenant _tenant;

    public PaymentsController(RevoraDbContext db, ICurrentTenant tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // lock the invoice row until the transaction ends. A second payment on the
    // same invoice waits here, then sees the updated balance.
    private async Task LockInvoice(int invoiceId)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM \"Invoices\" WHERE \"InvoiceId\" = {invoiceId} AND \"TenantId\" = {_tenant.TenantId} FOR UPDATE");
    }

    // ---------- record a payment ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Record(int invoiceId, decimal amount, DateTime? paymentDate, PaymentMethod method)
    {
        var today = DateTime.UtcNow.Date;
        var date = DateTime.SpecifyKind((paymentDate ?? today).Date, DateTimeKind.Utc);

        await using var tx = await _db.Database.BeginTransactionAsync();
        await LockInvoice(invoiceId);

        // filtered query: another company's invoice is "not found" (RG6)
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.InvoiceId == invoiceId);
        if (invoice is null) return NotFound();

        // P1: balance is computed from valid payments
        var validPaid = await _db.Payments
            .Where(p => p.InvoiceId == invoiceId && p.Status == PaymentStatus.Valid)
            .SumAsync(p => p.Amount);
        var balance = invoice.TotalAmount - validPaid;

        var error = PaymentRules.Validate(amount, date, today, balance, invoice.Status);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Details", "Invoices", new { id = invoiceId });   // transaction rolls back
        }

        var payment = new Payment
        {
            TenantId = _tenant.TenantId,
            InvoiceId = invoiceId,
            RecordedBy = CurrentUserId,
            PaymentDate = date,
            PaymentMethod = method,
            Amount = amount,
            Status = PaymentStatus.Valid
        };
        _db.Payments.Add(payment);

        invoice.Status = InvoiceStatusCalculator.Evaluate(
            invoice.Status, invoice.TotalAmount, validPaid + amount, invoice.DueDate, today);

        _db.TimelineEvents.Add(new TimelineEvent
        {
            TenantId = _tenant.TenantId,
            CustomerId = invoice.CustomerId,
            UserId = CurrentUserId,
            EventType = "PaymentRecorded",
            Description = $"Payment of {amount:0.00} recorded on {invoice.InvoiceNumber}",
            SourceModule = "CASHFLOW_AI"
        });
        await _db.SaveChangesAsync();   // payment now has its id

        AddAudit("PaymentRecorded", payment.PaymentId);
        await _db.SaveChangesAsync();

        await tx.CommitAsync();
        return RedirectToAction("Details", "Invoices", new { id = invoiceId });
    }

    // ---------- cancel a payment  ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        // read-only lookup first, just to know which invoice to lock
        var invoiceId = await _db.Payments
            .Where(p => p.PaymentId == id)
            .Select(p => (int?)p.InvoiceId)
            .FirstOrDefaultAsync();
        if (invoiceId is null) return NotFound();

        await using var tx = await _db.Database.BeginTransactionAsync();
        await LockInvoice(invoiceId.Value);

        var payment = await _db.Payments.FirstAsync(p => p.PaymentId == id);
        var invoice = await _db.Invoices.FirstAsync(i => i.InvoiceId == invoiceId.Value);

        if (payment.Status != PaymentStatus.Valid)
        {
            TempData["Error"] = "This payment is already cancelled.";
            return RedirectToAction("Details", "Invoices", new { id = invoiceId.Value });
        }

        payment.Status = PaymentStatus.Cancelled;

        // valid payments that remain (this one is not saved as Cancelled yet, so exclude it)
        var remaining = await _db.Payments
            .Where(p => p.InvoiceId == invoiceId.Value && p.Status == PaymentStatus.Valid && p.PaymentId != id)
            .SumAsync(p => p.Amount);

        invoice.Status = InvoiceStatusCalculator.Evaluate(
            invoice.Status, invoice.TotalAmount, remaining, invoice.DueDate, DateTime.UtcNow.Date);

        _db.TimelineEvents.Add(new TimelineEvent
        {
            TenantId = _tenant.TenantId,
            CustomerId = invoice.CustomerId,
            UserId = CurrentUserId,
            EventType = "PaymentCancelled",
            Description = $"Payment of {payment.Amount:0.00} cancelled on {invoice.InvoiceNumber}",
            SourceModule = "CASHFLOW_AI"
        });
        AddAudit("PaymentCancelled", payment.PaymentId);
        await _db.SaveChangesAsync();

        await tx.CommitAsync();
        return RedirectToAction("Details", "Invoices", new { id = invoiceId.Value });
    }

    private void AddAudit(string action, int paymentId)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = _tenant.TenantId,
            UserId = CurrentUserId,
            Action = action,
            EntityName = "Payment",
            EntityId = paymentId
        });
    }
}