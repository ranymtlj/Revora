using Revora.Domain.Common;
using Revora.Domain.Enums;

namespace Revora.Domain.Entities;

public class ChurnPrediction : ITenantOwned
{
    public int ChurnPredictionId { get; set; }
    public int TenantId { get; set; }
    public int CustomerId { get; set; }
    public decimal churnProbability { get; set; }
    public RiskLevel RiskLievel { get; set; }
    public DateTime PredictionDate { get; set; } =  DateTime.UtcNow;
    public string ModelVersion { get; set; } = string.Empty; //the property starts with an empty box instead of null 
}
