using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Reports;

public class EntityReportResultDto
{
    public EntityReportFilterDto Filter { get; set; } = new();
    public string EntityName { get; set; } = string.Empty;
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public List<EntityReportRowDto> Rows { get; set; } = new();

    public int TotalInvoices => Rows.Sum(r => r.InvoiceCount);
    public decimal TotalWeight => Rows.Sum(r => r.Weight);
    public decimal TotalBeforeTax => Rows.Sum(r => r.Total);
    public decimal TotalTax => Rows.Sum(r => r.Tax);
    public decimal TotalAfterTax => Rows.Sum(r => r.TotalAfterTax);
}
