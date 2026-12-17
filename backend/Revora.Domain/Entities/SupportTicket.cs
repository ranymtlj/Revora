using Revora.Domain.Common;
using Revora.Domain.Enums;

namespace Revora.Domain.Entities;

public class SupportTicket : ITenantOwned
{
    public int SupportTicketId { get; set; }
    public int TenantId { get; set; }
    public int CustomerId { get; set; }
    public int CreatedBy { get; set; }
    public int? AssignedTo { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}