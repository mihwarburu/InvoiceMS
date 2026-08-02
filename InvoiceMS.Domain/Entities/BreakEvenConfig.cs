using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class BreakEvenConfig
{
    public Guid         Id           { get; set; }
    public Guid         VendorId     { get; set; }
    public Vendor       Vendor       { get; set; } = null!;
    public MaterialType MaterialType { get; set; }
    public decimal      FixedCost    { get; set; }
    public int          SortOrder    { get; set; }
    public DateTime     CreatedAt    { get; set; }
}
