using InvoiceMS.Domain.Entities;

namespace InvoiceMS.Application.DTOs.WeeklyReport;

public class WeeklyReportDto
{
    public Guid Id { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByDisplayName { get; set; } = string.Empty;
    public DateTime PeriodFrom { get; set; }
    public DateTime PeriodTo { get; set; }
    public string PreparedByName { get; set; } = string.Empty;
    public WeeklyReportStatus Status { get; set; }
    public string ApprovedByName { get; set; } = string.Empty;
    public DateTime? ApprovedAt { get; set; }
    public string RejectedByName { get; set; } = string.Empty;
    public DateTime? RejectedAt { get; set; }
    public string RejectionReason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public string ExecutiveSummary { get; set; } = string.Empty;
    public string PlansMonthlyAnnual { get; set; } = string.Empty;
    public string PlansObjectivesTimeline { get; set; } = string.Empty;
    public string PlansDeviations { get; set; } = string.Empty;
    public string PlansRecommendations { get; set; } = string.Empty;
    public List<DeptOperationRow> DepartmentOperations { get; set; } = new();
    public string DecisionsIssued { get; set; } = string.Empty;
    public string DecisionsPurchaseReviews { get; set; } = string.Empty;
    public string DecisionsApprovedRejected { get; set; } = string.Empty;
    public string DecisionsPendingGM { get; set; } = string.Empty;
    public List<ProjectRow> Projects { get; set; } = new();
    public int FieldVisitsCount { get; set; }
    public string FieldVisitsResults { get; set; } = string.Empty;
    public string ProjectNeeds { get; set; } = string.Empty;
    public string SupplyOperations { get; set; } = string.Empty;
    public string SupplierFollowUp { get; set; } = string.Empty;
    public string TrucksMovement { get; set; } = string.Empty;
    public string SupplyScheduleIssues { get; set; } = string.Empty;
    public List<SalesRow> SalesCollections { get; set; } = new();
    public string TradesChallenges { get; set; } = string.Empty;
    public string InvestmentOpportunities { get; set; } = string.Empty;
    public string ProposedProjects { get; set; } = string.Empty;
    public string ExpansionOpportunities { get; set; } = string.Empty;
    public string CommitteeProposals { get; set; } = string.Empty;
    public List<RiskRow> Risks { get; set; } = new();
    public string GMDecision1 { get; set; } = string.Empty;
    public string GMDecision2 { get; set; } = string.Empty;
    public string GMDecision3 { get; set; } = string.Empty;
    public List<NextWeekTaskRow> NextWeekPlan { get; set; } = new();
}
