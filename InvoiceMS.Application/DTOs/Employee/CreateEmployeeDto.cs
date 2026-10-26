namespace InvoiceMS.Application.DTOs.Employee;

public class CreateEmployeeDto
{
    public string Name { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? ContactInfo { get; set; }
    public string? Notes { get; set; }
    public decimal MonthlySalary { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public decimal OpeningBalance { get; set; }
}
