using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Employee;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class EmployeesController : Controller
{
    private readonly IEmployeeService        _employeeService;
    private readonly IEmployeeAdvanceService _advanceService;
    private readonly IAuditService           _audit;
    private readonly UserManager<IdentityUser> _userManager;

    public EmployeesController(IEmployeeService employeeService, IEmployeeAdvanceService advanceService,
        IAuditService audit, UserManager<IdentityUser> userManager)
    {
        _employeeService = employeeService;
        _advanceService  = advanceService;
        _audit           = audit;
        _userManager     = userManager;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.Employees.View)) return Forbid();
        var all = await _employeeService.GetAllAsync(search);
        ViewBag.Search = search;

        const int PageSize = 15;
        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * PageSize).Take(PageSize).ToList());
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.Employees.Add)) return Forbid();
        return View(new CreateEmployeeDto { StartDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEmployeeDto dto)
    {
        if (!User.HasPermission(Permissions.Employees.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        await _employeeService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "Employee", "", dto.Name);
        TempData["Success"] = "Employee created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Employees.Edit)) return Forbid();
        var e = await _employeeService.GetByIdAsync(id);
        if (e == null) return NotFound();
        ViewBag.SystemUsers = _userManager.Users.ToList();
        return View(new EditEmployeeDto
        {
            Id             = e.Id,
            Name           = e.Name,
            NationalId     = e.NationalId,
            ContactInfo    = e.ContactInfo,
            Notes          = e.Notes,
            MonthlySalary  = e.MonthlySalary,
            StartDate      = e.StartDate,
            OpeningBalance = e.OpeningBalance,
            UserId         = e.UserId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditEmployeeDto dto)
    {
        if (!User.HasPermission(Permissions.Employees.Edit)) return Forbid();
        if (!ModelState.IsValid)
        {
            ViewBag.SystemUsers = _userManager.Users.ToList();
            return View(dto);
        }
        await _employeeService.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Updated", "Employee", "", dto.Name);
        TempData["Success"] = "Employee updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        if (!User.HasPermission(Permissions.Employees.Edit)) return Forbid();
        await _employeeService.ToggleActiveAsync(id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Employees.Delete)) return Forbid();
        var e = await _employeeService.GetByIdAsync(id);
        if (e != null)
        {
            await _employeeService.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Deleted", "Employee", "", e.Name);
            TempData["Success"] = "Employee deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaySalary(Guid id, DateTime paymentDate)
    {
        if (!User.HasPermission(Permissions.Employees.Edit)) return Forbid();
        var e = await _employeeService.GetByIdAsync(id);
        if (e != null)
        {
            await _employeeService.PaySalaryAsync(id, paymentDate);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "PaySalary", "Employee", "", e.Name);
            TempData["Success"] = "Salary paid. Accrual restarted from " + paymentDate.ToString("yyyy-MM-dd") + ".";
        }
        return RedirectToAction(nameof(Account), new { id });
    }

    public async Task<IActionResult> Account(Guid id)
    {
        if (!User.HasPermission(Permissions.Employees.View)) return Forbid();
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();
        ViewBag.Advances = await _advanceService.GetByEmployeeAsync(id);
        return View(employee);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAdvance(CreateEmployeeAdvanceDto dto)
    {
        if (!User.HasPermission(Permissions.Employees.Add)) return Forbid();
        if (dto.Amount > 0)
            await _advanceService.CreateAsync(dto);
        return RedirectToAction(nameof(Account), new { id = dto.EmployeeId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdvance(Guid id, Guid employeeId)
    {
        if (!User.HasPermission(Permissions.Employees.Delete)) return Forbid();
        await _advanceService.DeleteAsync(id);
        return RedirectToAction(nameof(Account), new { id = employeeId });
    }
}
