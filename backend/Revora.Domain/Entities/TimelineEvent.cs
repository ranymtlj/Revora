using Revora.Domain.Common;

namespace Revora.Domain.Entities;

public class TimelineEvent : ITenantOwned
{
    public int TimelineEventId { get; set; }
    public int TenantId { get; set; }
    public int CustomerId { get; set; }
    public int? UserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SourceModule { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

