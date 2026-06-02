using InvoiceMS.Application.DTOs.Reports;

namespace InvoiceMS.Application.Interfaces;

public interface IReportService
{
    Task<ReportResultDto> GetReportAsync(ReportFilterDto filter);
}