using Revora.Domain.Common;

namespace Revora.Domain.Entities;

public class Subscription : ITenantOwned
{
    public int SubscriptionId { get; set; }
    public int TenantId { get; set; }
    public int PlanId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; } //because an active subscription has no end date yet 
    public string Status { get; set; } = "Active";
}
