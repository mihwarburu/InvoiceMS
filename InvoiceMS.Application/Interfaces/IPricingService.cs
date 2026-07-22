using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.Interfaces;

public interface IPricingService
{
    Task<Dictionary<(Guid CustomerId, MaterialType MaterialType), decimal>> GetAllAsync();
    Task SaveAllAsync(List<(Guid CustomerId, MaterialType MaterialType, decimal Price)> entries);
}
