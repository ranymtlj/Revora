using Revora.Domain.Common;
using Revora.Domain.Enums;

namespace Revora.Domain.Entities;

public class Payment : ITenantOwned
{
    public int PaymentId { get; set; }
    public int TenantId { get; set; }
    public int InvoiceId { get; set; }
    public int RecordedBy { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Other;
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Valid;
}