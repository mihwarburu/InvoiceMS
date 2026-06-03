using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Reports;

public class ReportFilterDto
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public InvoiceType? InvoiceType { get; set; }
}
