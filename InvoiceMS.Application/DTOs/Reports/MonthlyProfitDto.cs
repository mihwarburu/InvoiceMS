namespace InvoiceMS.Application.DTOs.Reports;

public class MonthlyProfitDto
{
    public string  Label     { get; set; } = string.Empty;
    public decimal Revenue   { get; set; }
    public decimal Buys      { get; set; }
    public decimal Transport { get; set; }
    public decimal Profit    => Revenue - Buys - Transport;
}
