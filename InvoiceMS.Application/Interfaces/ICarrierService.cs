using InvoiceMS.Application.DTOs.Carrier;

namespace InvoiceMS.Application.Interfaces;

public interface ICarrierService
{
    Task<List<CarrierDto>> GetAllAsync(string? search = null);
    Task<CarrierDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(CreateCarrierDto dto);
    Task UpdateAsync(EditCarrierDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task SetOpeningBalanceAsync(Guid id, decimal amount);
    Task SetTaxModeAsync(Guid id, bool useAfterTax);
}