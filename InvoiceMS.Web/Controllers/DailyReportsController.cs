using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.DailyReport;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class DailyReportsController : Controller
{
    private readonly IDailyReportService _reportService;
    private readonly IAuditService       _audit;

    public DailyReportsController(IDailyReportService reportService, IAuditService audit)
    {
        _reportService = reportService;
        _audit         = audit;
    }

    private string CurrentUserId()   => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string CurrentUserName() => User.FindFirstValue(ClaimTypes.GivenName)
                                     ?? User.FindFirstValue(ClaimTypes.Email)
                                     ?? User.Identity?.Name
                                     ?? "";

    public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.DailyReports.View)) return Forbid();

        bool isAdmin = User.IsInRole("SuperAdmin");

        // Non-admins see only their own reports
        string? filterUserId = isAdmin ? null : CurrentUserId();

        var reports = await _reportService.GetAllAsync(filterUserId, dateFrom, dateTo);

        ViewBag.IsAdmin  = isAdmin;
        ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo   = dateTo?.ToString("yyyy-MM-dd");

        const int PageSize = 25;
        int total     = reports.Count;
        int pageCount = (int)Math.Ceiling(total / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = total;

        return View(reports.Skip((page - 1) * PageSize).Take(PageSize).ToList());
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.DailyReports.Add)) return Forbid();
        ViewBag.UserName = CurrentUserName();
        return View(new CreateDailyReportDto
        {
            Date  = DateTime.Today,
            Tasks = Enumerable.Range(0, 6).Select(_ => new CreateDailyReportTaskDto()).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDailyReportDto dto)
    {
        if (!User.HasPermission(Permissions.DailyReports.Add)) return Forbid();

        dto.UserId          = CurrentUserId();
        dto.UserDisplayName = CurrentUserName();

        var id = await _reportService.CreateAsync(dto);
        await _audit.LogAsync(CurrentUserId(),
            User.FindFirstValue(ClaimTypes.Email) ?? "",
            CurrentUserName(),
            "Created", "DailyReport", id.ToString(), dto.Date.ToString("yyyy-MM-dd"));
        TempData["Success"] = "Report submitted successfully.";
        return RedirectToAction("View", new { id });
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.DailyReports.Edit)) return Forbid();
        var report = await _reportService.GetByIdAsync(id);
        if (report == null) return NotFound();

        bool isAdmin = User.IsInRole("SuperAdmin");
        if (!isAdmin && report.UserId != CurrentUserId()) return Forbid();

        ViewBag.UserName = report.DisplayName;
        var taskRows = report.Tasks.OrderBy(t => t.SortOrder).ToList();
        while (taskRows.Count < 6) taskRows.Add(new DailyReportTaskDto());

        return View(new EditDailyReportDto
        {
            Id              = report.Id,
            UserId          = report.UserId,
            Date            = report.Date,
            Notes           = report.Notes,
            ManagementNotes = report.ManagementNotes,
            Tasks           = taskRows.Select(t => new CreateDailyReportTaskDto
            {
                PlannedTask   = t.PlannedTask,
                IsCompleted   = t.IsCompleted,
                PendingReason = t.PendingReason
            }).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditDailyReportDto dto)
    {
        if (!User.HasPermission(Permissions.DailyReports.Edit)) return Forbid();

        // Prevent a non-admin from editing someone else's report via forged post
        bool isAdmin = User.IsInRole("SuperAdmin");
        if (!isAdmin)
        {
            var existing = await _reportService.GetByIdAsync(dto.Id);
            if (existing == null || existing.UserId != CurrentUserId()) return Forbid();
        }

        await _reportService.UpdateAsync(dto);
        await _audit.LogAsync(CurrentUserId(),
            User.FindFirstValue(ClaimTypes.Email) ?? "",
            CurrentUserName(),
            "Updated", "DailyReport", dto.Id.ToString(), dto.Date.ToString("yyyy-MM-dd"));
        TempData["Success"] = "Report updated.";
        return RedirectToAction("View", new { id = dto.Id });
    }

    [ActionName("View")]
    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.DailyReports.View)) return Forbid();
        var report = await _reportService.GetByIdAsync(id);
        if (report == null) return NotFound();

        bool isAdmin = User.IsInRole("SuperAdmin");
        if (!isAdmin && report.UserId != CurrentUserId()) return Forbid();

        return View("View", report);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.DailyReports.Delete)) return Forbid();
        await _reportService.DeleteAsync(id);
        await _audit.LogAsync(
            CurrentUserId(),
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            CurrentUserName(),
            "Deleted", "DailyReport", id.ToString(), id.ToString());
        return RedirectToAction(nameof(Index));
    }
}
