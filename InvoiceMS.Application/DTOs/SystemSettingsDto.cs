using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs;

public class SystemSettingsDto
{
    [Range(1, 31)]
    public int     DepreciationDayOfMonth { get; set; } = 31;

    [Range(1, 240)]
    public int     DepreciationMonths     { get; set; } = 60;

    [Range(0, 100)]
    public decimal VatRate               { get; set; } = 15m;

    [Range(0, 9999)]
    public decimal TruckCapacity         { get; set; } = 29m;

    [Range(1, 31)]
    public int     WorkingDaysPerMonth   { get; set; } = 26;

    [Range(0, 999999999)]
    public decimal TotalFixedCost        { get; set; } = 0m;
}
