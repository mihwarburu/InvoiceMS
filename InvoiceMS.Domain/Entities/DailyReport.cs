namespace InvoiceMS.Domain.Entities;

public class DailyReport
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public DateTime Date { get; set; } = DateTime.Today;
    public string Notes { get; set; } = string.Empty;
    public string ManagementNotes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<DailyReportTask> Tasks { get; set; } = new List<DailyReportTask>();
}
