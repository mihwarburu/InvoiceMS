using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Reports;

public class EntityReportFilterDto
{
    public InvoiceType? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }

    public (DateTime from, DateTime to) GetDateRange()
    {
        if (Year.HasValue && Month.HasValue)
        {
            var from = new DateTime(Year.Value, Month.Value, 1);
            var to = from.AddMonths(1).AddDays(-1);
            return (from, to);
        }
        return (DateFrom ?? DateTime.MinValue, DateTo ?? DateTime.Today);
    }
}
