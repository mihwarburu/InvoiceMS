using System.Security.Claims;
using InvoiceMS.Application.DTOs.WeeklyReport;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class WeeklyReportsController : Controller
{
    private readonly IWeeklyReportService       _svc;
    private readonly IAuditService              _audit;
    private readonly UserManager<IdentityUser>  _userManager;

    public WeeklyReportsController(IWeeklyReportService svc, IAuditService audit, UserManager<IdentityUser> userManager)
    {
        _svc         = svc;
        _audit       = audit;
        _userManager = userManager;
    }

    private static readonly HashSet<string> _allowedPhones = new() { "0539929450", "0534186864" };

    private string CurrentUserId()   => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string CurrentUserName() => User.FindFirstValue(ClaimTypes.GivenName)
                                     ?? User.FindFirstValue(ClaimTypes.Email)
                                     ?? User.Identity?.Name ?? "";
    private bool IsAdmin() => User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
    private async Task<bool> IsAllowedAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        return user != null && _allowedPhones.Contains(user.PhoneNumber ?? "");
    }

    public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!await IsAllowedAsync()) return Forbid();
        if (!dateFrom.HasValue && !dateTo.HasValue)
        {
            dateFrom = DateTime.Today.AddDays(-30);
            dateTo   = DateTime.Today;
        }

        string? filterUserId = IsAdmin() ? null : CurrentUserId();
        var reports = await _svc.GetAllAsync(filterUserId, dateFrom, dateTo);

        ViewBag.IsAdmin   = IsAdmin();
        ViewBag.DateFrom  = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo    = dateTo?.ToString("yyyy-MM-dd");

        const int PageSize = 20;
        int total     = reports.Count;
        int pageCount = (int)Math.Ceiling(total / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = total;

        return View(reports.Skip((page - 1) * PageSize).Take(PageSize).ToList());
    }

    public async Task<IActionResult> Create()
    {
        if (!await IsAllowedAsync()) return Forbid();
        var dto = BuildEmpty();
        dto.CreatedByDisplayName = CurrentUserName();
        dto.PreparedByName       = CurrentUserName();
        dto.PeriodFrom           = DateTime.Today.AddDays(-6);
        dto.PeriodTo             = DateTime.Today;
        return View(dto);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveWeeklyReportDto dto)
    {
        if (!await IsAllowedAsync()) return Forbid();
        dto.CreatedByUserId      = CurrentUserId();
        dto.CreatedByDisplayName = CurrentUserName();
        var id = await _svc.CreateAsync(dto);
        await _audit.LogAsync(CurrentUserId(), User.FindFirstValue(ClaimTypes.Email) ?? "", CurrentUserName(),
            "Created", "WeeklyReport", id.ToString(), $"{dto.PeriodFrom:yyyy-MM-dd}");
        TempData["Success"] = "تم حفظ التقرير بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!await IsAllowedAsync()) return Forbid();
        var r = await _svc.GetByIdAsync(id);
        if (r == null) return NotFound();
        if (!IsAdmin() && r.CreatedByUserId != CurrentUserId()) return Forbid();
        if (r.Status != WeeklyReportStatus.Pending)
        {
            TempData["Error"] = "لا يمكن تعديل تقرير معتمد أو مرفوض.";
            return RedirectToAction(nameof(Index));
        }
        return View(MapToSave(r));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SaveWeeklyReportDto dto)
    {
        if (!await IsAllowedAsync()) return Forbid();
        var existing = await _svc.GetByIdAsync(dto.Id);
        if (existing == null) return NotFound();
        if (!IsAdmin() && existing.CreatedByUserId != CurrentUserId()) return Forbid();
        if (existing.Status != WeeklyReportStatus.Pending)
        {
            TempData["Error"] = "لا يمكن تعديل تقرير معتمد أو مرفوض.";
            return RedirectToAction(nameof(Index));
        }
        await _svc.UpdateAsync(dto);
        await _audit.LogAsync(CurrentUserId(), User.FindFirstValue(ClaimTypes.Email) ?? "", CurrentUserName(),
            "Updated", "WeeklyReport", dto.Id.ToString(), $"{dto.PeriodFrom:yyyy-MM-dd}");
        TempData["Success"] = "تم تحديث التقرير.";
        return RedirectToAction(nameof(Index));
    }

    [ActionName("View")]
    public async Task<IActionResult> Details(Guid id)
    {
        if (!await IsAllowedAsync()) return Forbid();
        var r = await _svc.GetByIdAsync(id);
        if (r == null) return NotFound();
        if (!IsAdmin() && r.CreatedByUserId != CurrentUserId()) return Forbid();
        return View("View", r);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id)
    {
        if (!await IsAllowedAsync() || !IsAdmin()) return Forbid();
        await _svc.ApproveAsync(id, CurrentUserName());
        await _audit.LogAsync(CurrentUserId(), User.FindFirstValue(ClaimTypes.Email) ?? "", CurrentUserName(),
            "Approved", "WeeklyReport", id.ToString(), id.ToString());
        TempData["Success"] = "تم اعتماد التقرير.";
        return RedirectToAction("View", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id, string reason)
    {
        if (!await IsAllowedAsync() || !IsAdmin()) return Forbid();
        await _svc.RejectAsync(id, CurrentUserName(), reason ?? string.Empty);
        await _audit.LogAsync(CurrentUserId(), User.FindFirstValue(ClaimTypes.Email) ?? "", CurrentUserName(),
            "Rejected", "WeeklyReport", id.ToString(), id.ToString());
        TempData["Error"] = "تم رفض التقرير.";
        return RedirectToAction("View", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await IsAllowedAsync() || !IsAdmin()) return Forbid();
        await _svc.DeleteAsync(id);
        await _audit.LogAsync(CurrentUserId(), User.FindFirstValue(ClaimTypes.Email) ?? "", CurrentUserName(),
            "Deleted", "WeeklyReport", id.ToString(), id.ToString());
        return RedirectToAction(nameof(Index));
    }

    private static SaveWeeklyReportDto BuildEmpty() => new()
    {
        DepartmentOperations = new List<DeptOperationRow>
        {
            new() { Department = "إدارة المشاريع" },
            new() { Department = "الإدارة المالية" },
            new() { Department = "التوريد والمشتريات" },
            new() { Department = "تطوير الأعمال والمبيعات" },
            new() { Department = "النقل والعمليات" },
            new() { Department = "الشؤون الإدارية" }
        },
        Projects         = Enumerable.Range(0, 5).Select(_ => new ProjectRow()).ToList(),
        SalesCollections = new List<SalesRow>
        {
            new() { Indicator = "إجمالي المبيعات" },
            new() { Indicator = "إجمالي التحصيلات" },
            new() { Indicator = "المديونيات المستحقة" },
            new() { Indicator = "العملاء الجدد" }
        },
        Risks        = Enumerable.Range(0, 4).Select(_ => new RiskRow()).ToList(),
        NextWeekPlan = Enumerable.Range(0, 5).Select(_ => new NextWeekTaskRow()).ToList()
    };

    private static SaveWeeklyReportDto MapToSave(WeeklyReportDto r) => new()
    {
        Id                        = r.Id,
        CreatedByUserId           = r.CreatedByUserId,
        CreatedByDisplayName      = r.CreatedByDisplayName,
        PeriodFrom                = r.PeriodFrom,
        PeriodTo                  = r.PeriodTo,
        PreparedByName            = r.PreparedByName,
        ExecutiveSummary          = r.ExecutiveSummary,
        PlansMonthlyAnnual        = r.PlansMonthlyAnnual,
        PlansObjectivesTimeline   = r.PlansObjectivesTimeline,
        PlansDeviations           = r.PlansDeviations,
        PlansRecommendations      = r.PlansRecommendations,
        DepartmentOperations      = r.DepartmentOperations.Count > 0 ? r.DepartmentOperations : BuildEmpty().DepartmentOperations,
        DecisionsIssued           = r.DecisionsIssued,
        DecisionsPurchaseReviews  = r.DecisionsPurchaseReviews,
        DecisionsApprovedRejected = r.DecisionsApprovedRejected,
        DecisionsPendingGM        = r.DecisionsPendingGM,
        Projects                  = r.Projects.Count > 0 ? r.Projects : BuildEmpty().Projects,
        FieldVisitsCount          = r.FieldVisitsCount,
        FieldVisitsResults        = r.FieldVisitsResults,
        ProjectNeeds              = r.ProjectNeeds,
        SupplyOperations          = r.SupplyOperations,
        SupplierFollowUp          = r.SupplierFollowUp,
        TrucksMovement            = r.TrucksMovement,
        SupplyScheduleIssues      = r.SupplyScheduleIssues,
        SalesCollections          = r.SalesCollections.Count > 0 ? r.SalesCollections : BuildEmpty().SalesCollections,
        TradesChallenges          = r.TradesChallenges,
        InvestmentOpportunities   = r.InvestmentOpportunities,
        ProposedProjects          = r.ProposedProjects,
        ExpansionOpportunities    = r.ExpansionOpportunities,
        CommitteeProposals        = r.CommitteeProposals,
        Risks                     = r.Risks.Count > 0 ? r.Risks : BuildEmpty().Risks,
        GMDecision1               = r.GMDecision1,
        GMDecision2               = r.GMDecision2,
        GMDecision3               = r.GMDecision3,
        NextWeekPlan              = r.NextWeekPlan.Count > 0 ? r.NextWeekPlan : BuildEmpty().NextWeekPlan
    };
}
