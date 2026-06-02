using InvoiceMS.Application.DTOs.Invoice;

namespace InvoiceMS.Application.DTOs.Reports;

public class ReportResultDto
{
    public List<InvoiceDto> PendingInvoices { get; set; } = new();
    public List<InvoiceDto> MatchedInvoices { get; set; } = new();
    public List<InvoiceSummaryDto> ByVendor { get; set; } = new();
    public List<InvoiceSummaryDto> ByCarrier { get; set; } = new();
    public List<InvoiceSummaryDto> ByCustomer { get; set; } = new();
    public ReportFilterDto Filter { get; set; } = new();
}