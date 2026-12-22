using Microsoft.EntityFrameworkCore;
using Revora.Domain.Entities;
using Revora.Domain.Enums;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Services;

// Marks late invoices Overdue. It checks every hour: the check is cheap and harmless to repeat.
public class OverdueJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<OverdueJob> _log;

    public OverdueJob(IServiceScopeFactory scopes, ILogger<OverdueJob> log)
    {
        _scopes = scopes;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await RunOnce(ct);
                await Task.Delay(TimeSpan.FromHours(1), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Overdue job failed");
                await Task.Delay(TimeSpan.FromMinutes(5), ct);
            }
        }
    }

    private async Task RunOnce(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RevoraDbContext>();
        var today = DateTime.UtcNow.Date;

        // no logged-in company here, so the tenant filter is skipped on purpose
        var late = await db.Invoices.IgnoreQueryFilters()
            .Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid)
                        && i.DueDate < today)
            .ToListAsync(ct);

        foreach (var invoice in late)
        {
            invoice.Status = InvoiceStatus.Overdue;
            db.TimelineEvents.Add(new TimelineEvent
            {
                TenantId = invoice.TenantId,
                CustomerId = invoice.CustomerId,
                EventType = "InvoiceOverdue",
                Description = $"Invoice {invoice.InvoiceNumber} is overdue",
                SourceModule = "CASHFLOW_AI"
            });
        }

        if (late.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            _log.LogInformation("{Count} invoice(s) marked Overdue", late.Count);
        }
    }
}