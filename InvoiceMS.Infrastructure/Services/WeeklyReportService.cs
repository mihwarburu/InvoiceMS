using System.Text.Json;
using InvoiceMS.Application.DTOs.WeeklyReport;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class WeeklyReportService : IWeeklyReportService
{
    private readonly AppDbContext _db;
    private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public WeeklyReportService(AppDbContext db) => _db = db;

    public async Task<List<WeeklyReportDto>> GetAllAsync(string? userId = null, DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var q = _db.WeeklyReports.AsQueryable();
        if (!string.IsNullOrEmpty(userId)) q = q.Where(r => r.CreatedByUserId == userId);
        if (dateFrom.HasValue) q = q.Where(r => r.PeriodFrom >= dateFrom.Value.Date);
        if (dateTo.HasValue)   q = q.Where(r => r.PeriodFrom <= dateTo.Value.Date);
        var list = await q.OrderByDescending(r => r.PeriodFrom).ToListAsync();
        return list.Select(Map).ToList();
    }

    public async Task<WeeklyReportDto?> GetByIdAsync(Guid id)
    {
        var r = await _db.WeeklyReports.FindAsync(id);
        return r == null ? null : Map(r);
    }

    public async Task<Guid> CreateAsync(SaveWeeklyReportDto dto)
    {
        var id = Guid.NewGuid();
        _db.WeeklyReports.Add(new WeeklyReport
        {
            Id                        = id,
            CreatedByUserId           = dto.CreatedByUserId,
            CreatedByDisplayName      = dto.CreatedByDisplayName,
            PeriodFrom                = dto.PeriodFrom,
            PeriodTo                  = dto.PeriodTo,
            PreparedByName            = dto.PreparedByName,
            Status                    = WeeklyReportStatus.Pending,
            CreatedAt                 = DateTime.UtcNow,
            ExecutiveSummary          = dto.ExecutiveSummary,
            PlansMonthlyAnnual        = dto.PlansMonthlyAnnual,
            PlansObjectivesTimeline   = dto.PlansObjectivesTimeline,
            PlansDeviations           = dto.PlansDeviations,
            PlansRecommendations      = dto.PlansRecommendations,
            DepartmentOperationsJson  = Ser(dto.DepartmentOperations),
            DecisionsIssued           = dto.DecisionsIssued,
            DecisionsPurchaseReviews  = dto.DecisionsPurchaseReviews,
            DecisionsApprovedRejected = dto.DecisionsApprovedRejected,
            DecisionsPendingGM        = dto.DecisionsPendingGM,
            ProjectsJson              = Ser(dto.Projects),
            FieldVisitsCount          = dto.FieldVisitsCount,
            FieldVisitsResults        = dto.FieldVisitsResults,
            ProjectNeeds              = dto.ProjectNeeds,
            SupplyOperations          = dto.SupplyOperations,
            SupplierFollowUp          = dto.SupplierFollowUp,
            TrucksMovement            = dto.TrucksMovement,
            SupplyScheduleIssues      = dto.SupplyScheduleIssues,
            SalesCollectionsJson      = Ser(dto.SalesCollections),
            TradesChallenges          = dto.TradesChallenges,
            InvestmentOpportunities   = dto.InvestmentOpportunities,
            ProposedProjects          = dto.ProposedProjects,
            ExpansionOpportunities    = dto.ExpansionOpportunities,
            CommitteeProposals        = dto.CommitteeProposals,
            RisksJson                 = Ser(dto.Risks),
            GMDecision1               = dto.GMDecision1,
            GMDecision2               = dto.GMDecision2,
            GMDecision3               = dto.GMDecision3,
            NextWeekPlanJson          = Ser(dto.NextWeekPlan)
        });
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(SaveWeeklyReportDto dto)
    {
        var r = await _db.WeeklyReports.FindAsync(dto.Id);
        if (r == null || r.Status != WeeklyReportStatus.Pending) return;
        r.PeriodFrom                = dto.PeriodFrom;
        r.PeriodTo                  = dto.PeriodTo;
        r.PreparedByName            = dto.PreparedByName;
        r.ExecutiveSummary          = dto.ExecutiveSummary;
        r.PlansMonthlyAnnual        = dto.PlansMonthlyAnnual;
        r.PlansObjectivesTimeline   = dto.PlansObjectivesTimeline;
        r.PlansDeviations           = dto.PlansDeviations;
        r.PlansRecommendations      = dto.PlansRecommendations;
        r.DepartmentOperationsJson  = Ser(dto.DepartmentOperations);
        r.DecisionsIssued           = dto.DecisionsIssued;
        r.DecisionsPurchaseReviews  = dto.DecisionsPurchaseReviews;
        r.DecisionsApprovedRejected = dto.DecisionsApprovedRejected;
        r.DecisionsPendingGM        = dto.DecisionsPendingGM;
        r.ProjectsJson              = Ser(dto.Projects);
        r.FieldVisitsCount          = dto.FieldVisitsCount;
        r.FieldVisitsResults        = dto.FieldVisitsResults;
        r.ProjectNeeds              = dto.ProjectNeeds;
        r.SupplyOperations          = dto.SupplyOperations;
        r.SupplierFollowUp          = dto.SupplierFollowUp;
        r.TrucksMovement            = dto.TrucksMovement;
        r.SupplyScheduleIssues      = dto.SupplyScheduleIssues;
        r.SalesCollectionsJson      = Ser(dto.SalesCollections);
        r.TradesChallenges          = dto.TradesChallenges;
        r.InvestmentOpportunities   = dto.InvestmentOpportunities;
        r.ProposedProjects          = dto.ProposedProjects;
        r.ExpansionOpportunities    = dto.ExpansionOpportunities;
        r.CommitteeProposals        = dto.CommitteeProposals;
        r.RisksJson                 = Ser(dto.Risks);
        r.GMDecision1               = dto.GMDecision1;
        r.GMDecision2               = dto.GMDecision2;
        r.GMDecision3               = dto.GMDecision3;
        r.NextWeekPlanJson          = Ser(dto.NextWeekPlan);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var r = await _db.WeeklyReports.FindAsync(id);
        if (r == null) return;
        _db.WeeklyReports.Remove(r);
        await _db.SaveChangesAsync();
    }

    public async Task ApproveAsync(Guid id, string approvedByName)
    {
        var r = await _db.WeeklyReports.FindAsync(id);
        if (r == null) return;
        r.Status         = WeeklyReportStatus.Approved;
        r.ApprovedByName = approvedByName;
        r.ApprovedAt     = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task RejectAsync(Guid id, string rejectedByName, string reason)
    {
        var r = await _db.WeeklyReports.FindAsync(id);
        if (r == null) return;
        r.Status          = WeeklyReportStatus.Rejected;
        r.RejectedByName  = rejectedByName;
        r.RejectedAt      = DateTime.UtcNow;
        r.RejectionReason = reason ?? string.Empty;
        await _db.SaveChangesAsync();
    }

    private static string Ser<T>(List<T> list) => JsonSerializer.Serialize(list);

    private static List<T> Des<T>(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<T>>(json, _json) ?? new(); }
        catch { return new(); }
    }

    private static WeeklyReportDto Map(WeeklyReport r) => new()
    {
        Id                        = r.Id,
        CreatedByUserId           = r.CreatedByUserId,
        CreatedByDisplayName      = r.CreatedByDisplayName,
        PeriodFrom                = r.PeriodFrom,
        PeriodTo                  = r.PeriodTo,
        PreparedByName            = r.PreparedByName,
        Status                    = r.Status,
        ApprovedByName            = r.ApprovedByName,
        ApprovedAt                = r.ApprovedAt,
        RejectedByName            = r.RejectedByName,
        RejectedAt                = r.RejectedAt,
        RejectionReason           = r.RejectionReason,
        CreatedAt                 = r.CreatedAt,
        ExecutiveSummary          = r.ExecutiveSummary,
        PlansMonthlyAnnual        = r.PlansMonthlyAnnual,
        PlansObjectivesTimeline   = r.PlansObjectivesTimeline,
        PlansDeviations           = r.PlansDeviations,
        PlansRecommendations      = r.PlansRecommendations,
        DepartmentOperations      = Des<DeptOperationRow>(r.DepartmentOperationsJson),
        DecisionsIssued           = r.DecisionsIssued,
        DecisionsPurchaseReviews  = r.DecisionsPurchaseReviews,
        DecisionsApprovedRejected = r.DecisionsApprovedRejected,
        DecisionsPendingGM        = r.DecisionsPendingGM,
        Projects                  = Des<ProjectRow>(r.ProjectsJson),
        FieldVisitsCount          = r.FieldVisitsCount,
        FieldVisitsResults        = r.FieldVisitsResults,
        ProjectNeeds              = r.ProjectNeeds,
        SupplyOperations          = r.SupplyOperations,
        SupplierFollowUp          = r.SupplierFollowUp,
        TrucksMovement            = r.TrucksMovement,
        SupplyScheduleIssues      = r.SupplyScheduleIssues,
        SalesCollections          = Des<SalesRow>(r.SalesCollectionsJson),
        TradesChallenges          = r.TradesChallenges,
        InvestmentOpportunities   = r.InvestmentOpportunities,
        ProposedProjects          = r.ProposedProjects,
        ExpansionOpportunities    = r.ExpansionOpportunities,
        CommitteeProposals        = r.CommitteeProposals,
        Risks                     = Des<RiskRow>(r.RisksJson),
        GMDecision1               = r.GMDecision1,
        GMDecision2               = r.GMDecision2,
        GMDecision3               = r.GMDecision3,
        NextWeekPlan              = Des<NextWeekTaskRow>(r.NextWeekPlanJson)
    };
}
