namespace InvoiceMS.Application.DTOs.WeeklyReport;

public class DeptOperationRow
{
    public string Department { get; set; } = string.Empty;
    public string WorksDone { get; set; } = string.Empty;
    public int CompletionPct { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public class ProjectRow
{
    public string ProjectName { get; set; } = string.Empty;
    public string WorksDone { get; set; } = string.Empty;
    public int CompletionPct { get; set; }
    public string Obstacles { get; set; } = string.Empty;
}

public class SalesRow
{
    public string Indicator { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

public class RiskRow
{
    public string Challenge { get; set; } = string.Empty;
    public string Impact { get; set; } = string.Empty;
    public string ProposedAction { get; set; } = string.Empty;
}

public class NextWeekTaskRow
{
    public string Task { get; set; } = string.Empty;
    public string ResponsibleDept { get; set; } = string.Empty;
    public string ExecutionDate { get; set; } = string.Empty;
    public string TargetResult { get; set; } = string.Empty;
}
