namespace InvoiceMS.Application.DTOs.Reports;

public class InvoiceSummaryDto
{
    public string Name { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalWeight { get; set; }
}
