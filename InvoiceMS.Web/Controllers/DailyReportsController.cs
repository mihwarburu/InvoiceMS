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
    private readonly IWebHostEnvironment _env;

    public DailyReportsController(IDailyReportService reportService, IAuditService audit, IWebHostEnvironment env)
    {
        _reportService = reportService;
        _audit         = audit;
        _env           = env;
    }

    private string CurrentUserId()   => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string CurrentUserName() => User.FindFirstValue(ClaimTypes.GivenName)
                                     ?? User.FindFirstValue(ClaimTypes.Email)
                                     ?? User.Identity?.Name
                                     ?? "";

    public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.DailyReports.View)) return Forbid();
        if (!dateFrom.HasValue && !dateTo.HasValue)
        {
            dateFrom = DateTime.Today;
            dateTo   = DateTime.Today;
        }

        bool isAdmin = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");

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
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var report = await _reportService.GetByIdAsync(id);
        if (report == null) return NotFound();

        bool isAdmin = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        bool isOwner = report.UserId == CurrentUserId();

        if (!isOwner && !isAdmin) return Forbid();

        ViewBag.UserName           = report.DisplayName;
        ViewBag.AdminComment       = report.AdminComment;
        ViewBag.AdminCommentedAt   = report.AdminCommentedAt;
        ViewBag.AttachmentPath     = report.AttachmentPath;
        ViewBag.AttachmentFileName = report.AttachmentFileName;
        ViewBag.ReportUserId       = report.UserId;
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
                SortOrder            = t.SortOrder,
                TaskName             = t.TaskName,
                PlannedTask          = t.PlannedTask,
                IsCompleted          = t.IsCompleted,
                CompletionPercentage = t.CompletionPercentage,
                PendingReason        = t.PendingReason
            }).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditDailyReportDto dto)
    {
        var existing = await _reportService.GetByIdAsync(dto.Id);
        if (existing == null) return NotFound();

        bool isAdminEdit = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        bool isOwnerEdit = existing.UserId == CurrentUserId();

        if (!isAdminEdit && !isOwnerEdit) return Forbid();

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
        var report = await _reportService.GetByIdAsync(id);
        if (report == null) return NotFound();

        bool isAdmin = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAdminComment(Guid id, string comment)
    {
        if (!User.IsInRole("SuperAdmin")) return Forbid();
        await _reportService.SaveAdminCommentAsync(id, comment ?? string.Empty);
        TempData["Success"] = "تم حفظ الملاحظة.";
        return RedirectToAction("Edit", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAttachment(Guid id, IFormFile file)
    {
        if (!User.HasPermission(Permissions.DailyReports.Edit)) return Forbid();

        var report = await _reportService.GetByIdAsync(id);
        if (report == null) return NotFound();

        bool isAdmin = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        if (!isAdmin && report.UserId != CurrentUserId()) return Forbid();

        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "يرجى اختيار ملف للرفع.";
            return RedirectToAction("Edit", new { id });
        }

        const long MaxBytes = 10 * 1024 * 1024; // 10 MB
        if (file.Length > MaxBytes)
        {
            TempData["Error"] = "حجم الملف يتجاوز الحد المسموح به (10 ميغابايت).";
            return RedirectToAction("Edit", new { id });
        }

        var allowed = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".docx", ".xlsx", ".zip" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext))
        {
            TempData["Error"] = "نوع الملف غير مدعوم.";
            return RedirectToAction("Edit", new { id });
        }

        var dir = Path.Combine(_env.WebRootPath, "uploads", "attachments", "dailyreports");
        Directory.CreateDirectory(dir);

        var savedName = $"{id}{ext}";
        var fullPath  = Path.Combine(dir, savedName);

        using (var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
            await file.CopyToAsync(fs);

        var relativePath = $"/uploads/attachments/dailyreports/{savedName}";
        await _reportService.SaveAttachmentAsync(id, relativePath, file.FileName);

        await _audit.LogAsync(CurrentUserId(),
            User.FindFirstValue(ClaimTypes.Email) ?? "",
            CurrentUserName(),
            "UploadedAttachment", "DailyReport", id.ToString(), file.FileName);

        TempData["Success"] = "تم رفع الملف بنجاح.";
        return RedirectToAction("Edit", new { id });
    }

    public async Task<IActionResult> DownloadAttachment(Guid id)
    {
        if (!User.HasPermission(Permissions.DailyReports.View)) return Forbid();

        var report = await _reportService.GetByIdAsync(id);
        if (report == null || string.IsNullOrWhiteSpace(report.AttachmentPath)) return NotFound();

        bool isAdmin = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        if (!isAdmin && report.UserId != CurrentUserId()) return Forbid();

        var fullPath = Path.Combine(_env.WebRootPath, report.AttachmentPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        var root     = Path.GetFullPath(_env.WebRootPath);
        if (!Path.GetFullPath(fullPath).StartsWith(root + Path.DirectorySeparatorChar)) return BadRequest();
        if (!System.IO.File.Exists(fullPath)) return NotFound();

        var ext      = Path.GetExtension(fullPath).ToLowerInvariant();
        var mimeType = ext switch
        {
            ".pdf"  => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png"  => "image/png",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".zip"  => "application/zip",
            _       => "application/octet-stream"
        };

        var displayName = string.IsNullOrWhiteSpace(report.AttachmentFileName)
            ? Path.GetFileName(fullPath)
            : report.AttachmentFileName;

        return PhysicalFile(fullPath, mimeType, displayName);
    }
}
