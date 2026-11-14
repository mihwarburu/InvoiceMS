namespace InvoiceMS.Domain.Entities;

public class SystemSettings
{
    public int     Id                    { get; set; } = 1;
    public int     DepreciationDayOfMonth { get; set; } = 31;
    public int     DepreciationMonths     { get; set; } = 60;
    public decimal VatRate               { get; set; } = 15m;
    public decimal TruckCapacity         { get; set; } = 29m;
    public int     WorkingDaysPerMonth   { get; set; } = 26;
    public decimal TotalFixedCost        { get; set; } = 0m;
}
