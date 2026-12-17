using Revora.Domain.Common;

namespace Revora.Domain.Entities;

public class Customer : ITenantOwned //puts the badge in the class 
{
    public int CustomerId { get; set; }
    public int TenantId { get; set; }
    public string Name { get; set; } = string.Empty; //stops C# warning that a string might be null 
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
