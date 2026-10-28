namespace InvoiceMS.Application.DTOs.Employee;

public class EmployeeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public decimal MonthlySalary { get; set; }
    public DateTime StartDate { get; set; }
    public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; }
    public string? UserId { get; set; }
    public decimal DailyRate => MonthlySalary / 30m;
    public int DaysElapsed { get; set; }
    public decimal AccruedSalary { get; set; }
    public decimal TotalAdvances { get; set; }
    public decimal Balance { get; set; }
}
