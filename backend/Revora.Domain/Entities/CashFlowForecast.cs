using Revora.Domain.Common;

namespace Revora.Domain.Entities;

public class CashFlowForecast : ITenantOwned
{
    public int CashFlowForecastId  { get; set; }
    public int TenantId  { get; set ; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal PredictAmount { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

