namespace InvoiceMS.Domain.Entities;

public class Employee
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public decimal MonthlySalary { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; } = true;
    public string? UserId { get; set; }

    public ICollection<EmployeeAdvance> Advances { get; set; } = new List<EmployeeAdvance>();
}
