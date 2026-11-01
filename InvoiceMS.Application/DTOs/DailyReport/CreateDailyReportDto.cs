namespace InvoiceMS.Application.DTOs.DailyReport;

public class CreateDailyReportDto
{
    public string UserId { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public Guid? EmployeeId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Notes { get; set; } = string.Empty;
    public string ManagementNotes { get; set; } = string.Empty;
    public List<CreateDailyReportTaskDto> Tasks { get; set; } = new();
}

public class CreateDailyReportTaskDto
{
    public int SortOrder { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public string PlannedTask { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int CompletionPercentage { get; set; }
    public string PendingReason { get; set; } = string.Empty;
}
