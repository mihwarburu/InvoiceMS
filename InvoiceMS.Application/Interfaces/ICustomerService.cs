using InvoiceMS.Application.DTOs.Customer;

namespace InvoiceMS.Application.Interfaces;

public interface ICustomerService
{
    Task<List<CustomerDto>> GetAllAsync(string? search = null);
    Task<CustomerDto?> GetByIdAsync(Guid id);
    Task CreateAsync(CreateCustomerDto dto);
    Task UpdateAsync(EditCustomerDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task SetOpeningBalanceAsync(Guid id, decimal amount);
}