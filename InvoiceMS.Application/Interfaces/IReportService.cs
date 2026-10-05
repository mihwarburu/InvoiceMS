using InvoiceMS.Application.DTOs.Reports;

namespace InvoiceMS.Application.Interfaces;

public interface IReportService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync();
    Task<ReportResultDto> GetReportAsync(ReportFilterDto filter);
    Task<MaterialReportResultDto> GetMaterialReportAsync(MaterialReportFilterDto filter);
    Task<EntityReportResultDto> GetEntityReportAsync(EntityReportFilterDto filter);
    Task<KpiDashboardDto> GetKpiDashboardAsync(int year, int month);
}