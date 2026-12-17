namespace Revora.Domain.Entities;
public class Plan
{
    public int PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public float Prc { get; set; }
    public string BillingPeriod { get; set; } = string.Empty;
}