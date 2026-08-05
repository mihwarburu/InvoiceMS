namespace InvoiceMS.Domain.Entities;

public class BreakEvenSettings
{
    public int     Id               { get; set; }
    public decimal TruckCapacity    { get; set; } = 29;
    public int     WorkingDays      { get; set; } = 26;
    public decimal TotalFixedCost   { get; set; } = 0;
}
