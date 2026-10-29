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
    private readonly IEmployeeService    _employeeService;
    private readonly IAuditService       _audit;

    public DailyReportsController(IDailyReportService reportService, IEmployeeService employeeService, IAuditService audit)
    {
        _reportService   = reportService;
        _employeeService = employeeService;
        _audit           = audit;
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<(bool isLinked, Guid employeeId, string employeeName)> GetCurrentEmployeeAsync()
    {
        var uid = CurrentUserId();
        var emp = await _employeeService.GetByUserIdAsync(uid);
        return emp == null ? (false, Guid.Empty, "") : (true, emp.Id, emp.Name);
    }

    public async Task<IActionResult> Index(Guid? employeeId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.DailyReports.View)) return Forbid();

        // Only SuperAdmin can view all employees' reports; everyone else sees only their own
        var (isLinked, myEmpId, _) = await GetCurrentEmployeeAsync();
        bool isAdmin = User.IsInRole("SuperAdmin");
        if (!isAdmin) employeeId = myEmpId;

        var reports   = await _reportService.GetAllAsync(employeeId, dateFrom, dateTo);
        var employees = await _employeeService.GetAllAsync();

        ViewBag.IsAdmin    = isAdmin;
        ViewBag.Employees  = employees;
        ViewBag.EmployeeId = employeeId;
        ViewBag.DateFrom   = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo     = dateTo?.ToString("yyyy-MM-dd");

        const int PageSize = 25;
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
        if (!User.HasPermission(Permissions.DailyReports.Add)) return Forbid();
        var (isLinked, empId, empName) = await GetCurrentEmployeeAsync();
        if (!isLinked)
        {
            TempData["Error"] = "Your account is not linked to an employee profile. Ask an admin to link your account in the Employees section.";
            return RedirectToAction(nameof(Index));
        }
        ViewBag.EmployeeName = empName;
        return View(new CreateDailyReportDto
        {
            EmployeeId = empId,
            Date       = DateTime.Today,
            Tasks      = Enumerable.Range(0, 6).Select(_ => new CreateDailyReportTaskDto()).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDailyReportDto dto)
    {
        if (!User.HasPermission(Permissions.DailyReports.Add)) return Forbid();
        var (isLinked, empId, empName) = await GetCurrentEmployeeAsync();
        if (!isLinked) return RedirectToAction(nameof(Index));
        dto.EmployeeId = empId;  // always use the linked employee, ignore any form value
        var id = await _reportService.CreateAsync(dto);
        await _audit.LogAsync(CurrentUserId(),
            User.FindFirstValue(ClaimTypes.Email) ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? "",
            "Created", "DailyReport", id.ToString(), dto.Date.ToString("yyyy-MM-dd"));
        TempData["Success"] = "Report submitted successfully.";
        return RedirectToAction("View", new { id });
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.DailyReports.Edit)) return Forbid();
        var report = await _reportService.GetByIdAsync(id);
        if (report == null) return NotFound();

        // Only the report owner or admin can edit
        var (isLinked, myEmpId, empName) = await GetCurrentEmployeeAsync();
        if (isLinked && report.EmployeeId != myEmpId) return Forbid();

        ViewBag.EmployeeName = report.EmployeeName;
        var taskRows = report.Tasks.OrderBy(t => t.SortOrder).ToList();
        while (taskRows.Count < 6) taskRows.Add(new DailyReportTaskDto());

        return View(new EditDailyReportDto
        {
            Id              = report.Id,
            EmployeeId      = report.EmployeeId,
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
        await _reportService.UpdateAsync(dto);
        await _audit.LogAsync(CurrentUserId(),
            User.FindFirstValue(ClaimTypes.Email) ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? "",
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
        return View("View", report);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, Guid? employeeId)
    {
        if (!User.HasPermission(Permissions.DailyReports.Delete)) return Forbid();
        await _reportService.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Deleted", "DailyReport", id.ToString(), id.ToString());
        return RedirectToAction(nameof(Index), new { employeeId });
    }
}
