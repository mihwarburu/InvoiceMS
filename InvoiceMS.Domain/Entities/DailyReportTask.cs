namespace InvoiceMS.Domain.Entities;

public class DailyReportTask
{
    public Guid Id { get; set; }
    public Guid DailyReportId { get; set; }
    public DailyReport DailyReport { get; set; } = null!;
    public string TaskName { get; set; } = string.Empty;
    public string PlannedTask { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int CompletionPercentage { get; set; }
    public string PendingReason { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
