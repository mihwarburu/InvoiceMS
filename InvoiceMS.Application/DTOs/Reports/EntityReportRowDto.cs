namespace InvoiceMS.Application.DTOs.Reports;

public class EntityReportRowDto
{
    public string MaterialLabel { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal Weight { get; set; }
    public decimal Total { get; set; }
    public decimal Tax { get; set; }
    public decimal TotalAfterTax { get; set; }
}
