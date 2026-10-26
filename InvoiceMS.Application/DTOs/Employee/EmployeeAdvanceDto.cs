namespace InvoiceMS.Application.DTOs.Employee;

public class EmployeeAdvanceDto
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
}
