namespace InvoiceMS.Domain.Entities;

public enum WeeklyReportStatus { Pending = 0, Approved = 1, Rejected = 2 }

public class WeeklyReport
{
    public Guid Id { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByDisplayName { get; set; } = string.Empty;
    public DateTime PeriodFrom { get; set; }
    public DateTime PeriodTo { get; set; }
    public string PreparedByName { get; set; } = string.Empty;
    public WeeklyReportStatus Status { get; set; } = WeeklyReportStatus.Pending;
    public string ApprovedByName { get; set; } = string.Empty;
    public DateTime? ApprovedAt { get; set; }
    public string RejectedByName { get; set; } = string.Empty;
    public DateTime? RejectedAt { get; set; }
    public string RejectionReason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string ExecutiveSummary { get; set; } = string.Empty;
    public string PlansMonthlyAnnual { get; set; } = string.Empty;
    public string PlansObjectivesTimeline { get; set; } = string.Empty;
    public string PlansDeviations { get; set; } = string.Empty;
    public string PlansRecommendations { get; set; } = string.Empty;
    public string DepartmentOperationsJson { get; set; } = "[]";
    public string DecisionsIssued { get; set; } = string.Empty;
    public string DecisionsPurchaseReviews { get; set; } = string.Empty;
    public string DecisionsApprovedRejected { get; set; } = string.Empty;
    public string DecisionsPendingGM { get; set; } = string.Empty;
    public string ProjectsJson { get; set; } = "[]";
    public int FieldVisitsCount { get; set; }
    public string FieldVisitsResults { get; set; } = string.Empty;
    public string ProjectNeeds { get; set; } = string.Empty;
    public string SupplyOperations { get; set; } = string.Empty;
    public string SupplierFollowUp { get; set; } = string.Empty;
    public string TrucksMovement { get; set; } = string.Empty;
    public string SupplyScheduleIssues { get; set; } = string.Empty;
    public string SalesCollectionsJson { get; set; } = "[]";
    public string TradesChallenges { get; set; } = string.Empty;
    public string InvestmentOpportunities { get; set; } = string.Empty;
    public string ProposedProjects { get; set; } = string.Empty;
    public string ExpansionOpportunities { get; set; } = string.Empty;
    public string CommitteeProposals { get; set; } = string.Empty;
    public string RisksJson { get; set; } = "[]";
    public string GMDecision1 { get; set; } = string.Empty;
    public string GMDecision2 { get; set; } = string.Empty;
    public string GMDecision3 { get; set; } = string.Empty;
    public string NextWeekPlanJson { get; set; } = "[]";
}
