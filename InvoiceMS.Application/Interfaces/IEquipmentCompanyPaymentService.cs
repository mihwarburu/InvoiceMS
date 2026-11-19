using InvoiceMS.Application.DTOs.EquipmentCompanyPayment;

namespace InvoiceMS.Application.Interfaces;

public interface IEquipmentCompanyPaymentService
{
    Task<List<EquipmentCompanyPaymentDto>> GetAllAsync(int page = 0);
    Task<List<EquipmentCompanyPaymentDto>> GetByCompanyAsync(Guid companyId, int page = 0);
    Task<int>     CountAsync(Guid? companyId = null);
    Task<decimal> SumAmountAsync(Guid? companyId = null);
    Task<EquipmentCompanyPaymentDto?> GetByIdAsync(Guid id);
    Task<EquipmentCompanyPaymentDto> CreateAsync(CreateEquipmentCompanyPaymentDto dto);
    Task UpdateAsync(Guid id, CreateEquipmentCompanyPaymentDto dto);
    Task DeleteAsync(Guid id);
}
