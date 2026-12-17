using Revora.Domain.Common;
using Revora.Domain.Enums;

namespace Revora.Domain.Entities;

public class Alert : ITenantOwned
{
    public int AlertId { get; set; }
    public int  TenantId { get; set; }
    public int CustomerId { get; set; }
    public String AlertType { get; set; } = string.Empty;
    public int? TicketId { get; set; }
    public int? InvoiceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; } = AlertSeverity.Medium;
    public bool IsRead { get; set; } 
    public bool IsResolved { get; set; }
    public DateTime CreatedAt { get; set; } =  DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}

