using InvoiceMS.Application.DTOs.DailyReport;

namespace InvoiceMS.Application.Interfaces;

public interface IDailyReportService
{
    Task<List<DailyReportDto>> GetAllAsync(string? userId = null, DateTime? dateFrom = null, DateTime? dateTo = null);
    Task<DailyReportDto?> GetByIdAsync(Guid id);
    Task<Guid> CreateAsync(CreateDailyReportDto dto);
    Task UpdateAsync(EditDailyReportDto dto);
    Task DeleteAsync(Guid id);
    Task SaveAdminCommentAsync(Guid id, string comment);
    Task SaveAttachmentAsync(Guid id, string path, string fileName);
}
