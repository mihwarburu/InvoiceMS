namespace InvoiceMS.Application.DTOs.Employee;

public class EditEmployeeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? ContactInfo { get; set; }
    public string? Notes { get; set; }
    public decimal MonthlySalary { get; set; }
    public DateTime StartDate { get; set; }
    public decimal OpeningBalance { get; set; }
    public string? UserId { get; set; }
}
