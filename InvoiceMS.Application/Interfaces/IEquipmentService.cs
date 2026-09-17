using InvoiceMS.Application.DTOs.Equipment;

namespace InvoiceMS.Application.Interfaces;

public interface IEquipmentService
{
    Task<List<EquipmentDto>> GetAllAsync(Guid? companyId = null, string? search = null);
    Task<EquipmentDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(CreateEquipmentDto dto);
    Task UpdateAsync(EditEquipmentDto dto);
    Task ToggleActiveAsync(Guid id);
    Task DeleteAsync(Guid id);
}
