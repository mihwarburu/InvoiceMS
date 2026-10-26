namespace InvoiceMS.Application.DTOs.Employee;

public class CreateEmployeeAdvanceDto
{
    public Guid EmployeeId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}
