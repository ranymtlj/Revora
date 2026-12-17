using Revora.Domain.Common;
namespace Revora.Domain.Entities;
public class TenantModule
{
    public int TenantId { get; set; }
    public int ModuleId { get; set; }
    public bool IsEnabled { get; set; } =  true;
}