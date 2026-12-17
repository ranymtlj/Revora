using Revora.Domain.Common;

namespace Revora.Domain.Entities;

public class AuditLog : ITenantOwned
{
    public int AuditLogId { get; set; }
    public int TenantId { get; set; }
    public int UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public DateTime Timestamp { get; set; } =  DateTime.UtcNow;
}

