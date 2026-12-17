namespace Revora.Domain.Common;

public interface ITenantOwned
{ 
    int TenantId { get; set; }
}
