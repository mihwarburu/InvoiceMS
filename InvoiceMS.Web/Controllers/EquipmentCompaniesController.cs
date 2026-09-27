using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.EquipmentCompany;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class EquipmentCompaniesController : Controller
{
    private readonly IEquipmentCompanyService _service;
    private readonly IEquipmentService _equipments;
    private readonly IEquipmentCardService _cards;
    private readonly IAuditService _audit;

    public EquipmentCompaniesController(IEquipmentCompanyService service, IEquipmentService equipments, IEquipmentCardService cards, IAuditService audit)
    {
        _service    = service;
        _equipments = equipments;
        _cards      = cards;
        _audit      = audit;
    }

    public async Task<IActionResult> Index(string? search)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        var list = await _service.GetAllAsync(search);
        ViewBag.Search = search;
        return View(list);
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Add)) return Forbid();
        return View(new CreateEquipmentCompanyDto { ContractStartDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEquipmentCompanyDto dto)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        var id = await _service.CreateAsync(dto);
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Create", "EquipmentCompany", id.ToString(), dto.Name);
        TempData["Success"] = "Company created successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.View)) return Forbid();
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        ViewBag.Equipments = await _equipments.GetAllAsync(companyId: id);
        var (netAmount, totalDue) = await _cards.GetTotalsByCompanyAsync(id);
        ViewBag.BalanceBeforeTax  = netAmount;
        ViewBag.BalanceAfterTax   = totalDue;
        ViewBag.HoursByEquipment  = await _cards.GetTotalHoursByCompanyAsync(id);
        return View(company);
    }

    [HttpGet]
    public async Task<IActionResult> GetRate(Guid id)
    {
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        return Json(new { hourlyRate = company.HourlyRate });
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        var company = await _service.GetByIdAsync(id);
        if (company == null) return NotFound();
        return View(new EditEquipmentCompanyDto
        {
            Id                   = company.Id,
            Name                 = company.Name,
            TradeName            = company.TradeName,
            TaxId                = company.TaxId,
            MonthlyContractValue = company.MonthlyContractValue,
            MonthlyHours         = company.MonthlyHours,
            ContractStartDate    = company.ContractStartDate,
            PreviousBalance      = company.PreviousBalance,
            IsActive             = company.IsActive,
            Notes                = company.Notes,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditEquipmentCompanyDto dto)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        await _service.UpdateAsync(dto);
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Update", "EquipmentCompany", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Company updated successfully.";
        return RedirectToAction(nameof(Details), new { id = dto.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Edit)) return Forbid();
        await _service.ToggleActiveAsync(id);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.EquipmentCompanies.Delete)) return Forbid();
        try
        {
            var company = await _service.GetByIdAsync(id);
            var name = company?.Name ?? id.ToString();
            await _service.DeleteAsync(id);
            await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Delete", "EquipmentCompany", id.ToString(), name);
            TempData["Success"] = "Company deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            TempData["Error"] = "Cannot delete this company because it has linked records.";
        }
        return RedirectToAction(nameof(Index));
    }
}
