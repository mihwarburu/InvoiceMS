namespace InvoiceMS.Application.DTOs.DailyReport;

public class EditDailyReportDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid? EmployeeId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Notes { get; set; } = string.Empty;
    public string ManagementNotes { get; set; } = string.Empty;
    public List<CreateDailyReportTaskDto> Tasks { get; set; } = new();
}
