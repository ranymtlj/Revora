using Revora.Domain.Common;

public class User : ITenantOwned
{
    public int UserId { get; set; }
    public int TenantId { get; set; }
    public string FullName { get; set; } =  string.Empty;
    public string Email { get; set; } =  string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}