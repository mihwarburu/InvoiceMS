using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Equipment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class EquipmentsController : Controller
{
    private readonly IEquipmentService _service;
    private readonly IEquipmentCompanyService _companies;
    private readonly IAuditService _audit;

    public EquipmentsController(IEquipmentService service, IEquipmentCompanyService companies, IAuditService audit)
    {
        _service   = service;
        _companies = companies;
        _audit     = audit;
    }

    public async Task<IActionResult> Index(Guid? companyId, string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.Equipments.View)) return Forbid();
        var all = await _service.GetAllAsync(companyId, search);
        await PopulateCompaniesAsync(companyId);
        ViewBag.Search    = search;
        ViewBag.CompanyId = companyId;

        const int PageSize = 25;
        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * PageSize).Take(PageSize).ToList());
    }

    public async Task<IActionResult> Create(Guid? companyId)
    {
        if (!User.HasPermission(Permissions.Equipments.Add)) return Forbid();
        await PopulateCompaniesAsync(companyId);
        return View(new CreateEquipmentDto { EquipmentCompanyId = companyId ?? Guid.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEquipmentDto dto)
    {
        if (!User.HasPermission(Permissions.Equipments.Add)) return Forbid();
        if (!ModelState.IsValid)
        {
            await PopulateCompaniesAsync(dto.EquipmentCompanyId);
            return View(dto);
        }
        var id = await _service.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Create", "Equipment", id.ToString(), dto.Name);
        TempData["Success"] = "Equipment added successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.Equipments.View)) return Forbid();
        var eq = await _service.GetByIdAsync(id);
        if (eq == null) return NotFound();
        return View(eq);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Equipments.Edit)) return Forbid();
        var eq = await _service.GetByIdAsync(id);
        if (eq == null) return NotFound();
        await PopulateCompaniesAsync(eq.EquipmentCompanyId);
        return View(new EditEquipmentDto
        {
            Id                   = eq.Id,
            EquipmentCompanyId   = eq.EquipmentCompanyId,
            Name                 = eq.Name,
            DriverName           = eq.DriverName,
            PlateNumber          = eq.PlateNumber,
            IsActive             = eq.IsActive,
            MonthlyContractValue = eq.MonthlyContractValue,
            MonthlyHours         = eq.MonthlyHours,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditEquipmentDto dto)
    {
        if (!User.HasPermission(Permissions.Equipments.Edit)) return Forbid();
        if (!ModelState.IsValid)
        {
            await PopulateCompaniesAsync(dto.EquipmentCompanyId);
            return View(dto);
        }
        await _service.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Update", "Equipment", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Equipment updated successfully.";
        return RedirectToAction(nameof(Details), new { id = dto.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        if (!User.HasPermission(Permissions.Equipments.Edit)) return Forbid();
        await _service.ToggleActiveAsync(id);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, Guid? companyId)
    {
        if (!User.HasPermission(Permissions.Equipments.Delete)) return Forbid();
        try
        {
            var eq = await _service.GetByIdAsync(id);
            var name = eq?.Name ?? id.ToString();
            await _service.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Delete", "Equipment", id.ToString(), name);
            TempData["Success"] = "Equipment deleted.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            TempData["Error"] = "Cannot delete this equipment because it has linked records.";
        }
        if (companyId.HasValue)
            return RedirectToAction("Details", "EquipmentCompanies", new { id = companyId.Value });
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCompaniesAsync(Guid? selected = null)
    {
        var companies = await _companies.GetAllAsync();
        ViewBag.Companies = new SelectList(companies, "Id", "Name", selected);
    }
}
