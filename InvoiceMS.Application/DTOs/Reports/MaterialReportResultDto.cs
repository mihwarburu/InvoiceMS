namespace InvoiceMS.Application.DTOs.Reports;

public class MaterialReportResultDto
{
    public MaterialReportFilterDto Filter { get; set; } = new();
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public List<MaterialReportRowDto> ByCustomer { get; set; } = new();
    public List<MaterialReportRowDto> ByVendor { get; set; } = new();
    public List<MaterialReportRowDto> ByCarrier { get; set; } = new();
}
