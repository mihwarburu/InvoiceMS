using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Reports;

public class MaterialReportFilterDto
{
    public int? Year { get; set; }
    public int? Month { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }

    public Guid? CustomerId { get; set; }
    public Guid? VendorId { get; set; }
    public Guid? CarrierId { get; set; }
    public MaterialType? MaterialType { get; set; }

    public (DateTime from, DateTime to) GetDateRange()
    {
        if (Year.HasValue && Month.HasValue)
        {
            var from = new DateTime(Year.Value, Month.Value, 1);
            var to = from.AddMonths(1).AddDays(-1);
            return (from, to);
        }
        var defaultFrom = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var defaultTo = defaultFrom.AddMonths(1).AddDays(-1);
        return (DateFrom ?? defaultFrom, DateTo ?? defaultTo);
    }
}
