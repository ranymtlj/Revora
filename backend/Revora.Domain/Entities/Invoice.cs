using Revora.Domain.Common;
using Revora.Domain.Enums;

namespace Revora.Domain.Entities;

public class Invoice : ITenantOwned
{
    public int InvoiceId { get; set; }
    public int TenantId { get; set; }
    public int CustomerId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    // An invoice contains lines and receives payments
    public List<InvoiceLine> Lines { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
    
    public decimal Balance =>
        TotalAmount - Payments
            .Where(p => p.Status == PaymentStatus.Valid)
            .Sum(p => p.Amount);
}