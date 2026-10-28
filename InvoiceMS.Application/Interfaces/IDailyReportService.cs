using InvoiceMS.Application.DTOs.DailyReport;

namespace InvoiceMS.Application.Interfaces;

public interface IDailyReportService
{
    Task<List<DailyReportDto>> GetAllAsync(Guid? employeeId = null, DateTime? dateFrom = null, DateTime? dateTo = null);
    Task<DailyReportDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(CreateDailyReportDto dto);
    Task UpdateAsync(EditDailyReportDto dto);
    Task DeleteAsync(Guid id);
}
