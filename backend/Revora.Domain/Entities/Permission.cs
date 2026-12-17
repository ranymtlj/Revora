namespace Revora.Domain.Entities;

public class Permission 
{
    public int PermissionId { get; set; }
    public String PermissionName { get; set; } =  string.Empty;    
    public String Description { get; set; } = string.Empty;
}

