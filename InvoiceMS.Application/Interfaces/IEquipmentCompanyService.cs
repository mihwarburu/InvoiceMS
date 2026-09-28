using InvoiceMS.Application.DTOs.EquipmentCompany;

namespace InvoiceMS.Application.Interfaces;

public interface IEquipmentCompanyService
{
    Task<List<EquipmentCompanyDto>> GetAllAsync(string? search = null);
    Task<EquipmentCompanyDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(CreateEquipmentCompanyDto dto);
    Task UpdateAsync(EditEquipmentCompanyDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task SetOpeningBalanceAsync(Guid id, decimal balance);
    Task SetTaxModeAsync(Guid id, bool useAfterTax);
}
