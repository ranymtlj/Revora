using Revora.Domain.Common;
using Revora.Domain.Enums;

namespace Revora.Domain.Entities;
public  class PaymentRiskPrediction : ITenantOwned
{
    public int PaymentRiskPredictionId { get; set; }
    public int TenantId { get; set; }
    public int InvoiceId { get; set; }
    public decimal RiskProbability { get; set; }
    public RiskLevel RiskLevel  { get; set; }
    public string ModelVersion { get; set; } = string.Empty;
    public DateTime PredictionDate { get; set; } =  DateTime.UtcNow;
}

