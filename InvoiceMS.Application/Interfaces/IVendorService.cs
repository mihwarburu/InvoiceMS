using InvoiceMS.Application.DTOs.Vendor;

namespace InvoiceMS.Application.Interfaces;

public interface IVendorService
{
    Task<List<VendorDto>> GetAllAsync(string? search = null);
    Task<VendorDto?> GetByIdAsync(Guid id);
    Task CreateAsync(CreateVendorDto dto);
    Task UpdateAsync(EditVendorDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task SetOpeningBalanceAsync(Guid id, decimal amount);
}