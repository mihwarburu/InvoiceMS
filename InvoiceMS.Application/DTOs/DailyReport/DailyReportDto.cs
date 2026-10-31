namespace InvoiceMS.Application.DTOs.DailyReport;

public class DailyReportDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public Guid? EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string ManagementNotes { get; set; } = string.Empty;
    public string AdminComment { get; set; } = string.Empty;
    public DateTime? AdminCommentedAt { get; set; }
    public string AttachmentPath { get; set; } = string.Empty;
    public string AttachmentFileName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<DailyReportTaskDto> Tasks { get; set; } = new();

    public string DisplayName => !string.IsNullOrWhiteSpace(EmployeeName) ? EmployeeName : UserDisplayName;
}
