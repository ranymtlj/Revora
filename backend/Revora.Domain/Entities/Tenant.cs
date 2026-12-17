namespace Revora.Domain.Entities;

public class Tenant
{
    public int TenantId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyEmail { get; set; } = string.Empty;
    public string status {get; set;} = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}