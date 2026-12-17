namespace Revora.Application.Common;

public interface ICurrentTenant
{
    int TenantId { get; }
}