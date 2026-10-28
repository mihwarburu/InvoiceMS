namespace InvoiceMS.Application.DTOs.DailyReport;

public class DailyReportTaskDto
{
    public Guid Id { get; set; }
    public string PlannedTask { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public string PendingReason { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
