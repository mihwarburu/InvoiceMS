using InvoiceMS.Application.DTOs.CostCenter;

namespace InvoiceMS.Application.Interfaces;

public interface ICostCenterService
{
    Task<List<CostCenterDto>> GetAllAsync();
    Task<CostCenterDto?>      GetByIdAsync(Guid id);
    Task<Guid>                CreateAsync(SaveCostCenterDto dto);
    Task                      UpdateAsync(SaveCostCenterDto dto);
    Task                      DeleteAsync(Guid id);
}
