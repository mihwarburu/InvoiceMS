using InvoiceMS.Application.DTOs.WeeklyReport;

namespace InvoiceMS.Application.Interfaces;

public interface IWeeklyReportService
{
    Task<List<WeeklyReportDto>> GetAllAsync(string? userId = null, DateTime? dateFrom = null, DateTime? dateTo = null);
    Task<WeeklyReportDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(SaveWeeklyReportDto dto);
    Task UpdateAsync(SaveWeeklyReportDto dto);
    Task DeleteAsync(Guid id);
    Task ApproveAsync(Guid id, string approvedByName);
    Task RejectAsync(Guid id, string rejectedByName, string reason);
}
