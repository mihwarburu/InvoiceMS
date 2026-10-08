namespace InvoiceMS.Application.DTOs.Reports;

public class KpiDashboardDto
{
    public int Year  { get; set; }
    public int Month { get; set; }
    public List<KpiGroupDto> Groups { get; set; } = new();
}

public class KpiGroupDto
{
    public string GoalAr { get; set; } = "";
    public string GoalEn { get; set; } = "";
    public List<KpiItemDto> Items { get; set; } = new();
}

public class KpiItemDto
{
    public string Key       { get; set; } = "";  // stable identifier used to store/load targets
    public string NameAr    { get; set; } = "";
    public string NameEn    { get; set; } = "";
    public string FormulaAr { get; set; } = "";
    public string FormulaEn { get; set; } = "";
    public string PeriodAr  { get; set; } = "شهري";
    public string PeriodEn  { get; set; } = "Monthly";
    public string Unit      { get; set; } = "";
    public string UnitAr    { get; set; } = "";

    public decimal? Actual { get; set; }   // null = no data available
    public decimal? Target { get; set; }   // null = target is "by plan" (no numeric target)
    public bool HigherIsBetter { get; set; } = true;
    public string? LinkUrl { get; set; }   // null = no drill-through

    public string Status =>
        Actual == null
            ? "no_data"
            : Target == null
                ? "info"
                : (HigherIsBetter ? Actual >= Target : Actual <= Target)
                    ? "achieved"
                    : "not_achieved";
}
