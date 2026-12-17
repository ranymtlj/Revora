using Revora.Domain.Common;

namespace Revora.Domain.Entities;

public class Interaction : ITenantOwned
{
    public int InteractionId { get; set; }
    public int TenantId { get; set; }
    public int CustomerId { get; set; }
    public int UserId { get; set; }
    public string InteractionType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime InteractionDate { get; set; } =  DateTime.UtcNow;
}

