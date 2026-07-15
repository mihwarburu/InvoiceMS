using System.Security.Claims;
using InvoiceMS.Application.DTOs.Vendor;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VendorsController : Controller
{
    private readonly IVendorService _vendorService;
    private readonly IAuditService  _audit;

    public VendorsController(IVendorService vendorService, IAuditService audit)
    {
        _vendorService = vendorService;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var vendors = await _vendorService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(vendors);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVendorDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        await _vendorService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "Vendor", "", dto.Name);
        TempData["Success"] = "Vendor created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var vendor = await _vendorService.GetByIdAsync(id);
        if (vendor == null) return NotFound();
        return View(new EditVendorDto
        {
            Id = vendor.Id, Name = vendor.Name,
            TaxId = vendor.TaxId, ContactInfo = vendor.ContactInfo, Address = vendor.Address
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditVendorDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        await _vendorService.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Updated", "Vendor", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Vendor updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        await _vendorService.ToggleActiveAsync(id);
        TempData["Success"] = "Vendor status updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _vendorService.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Deleted", "Vendor", id.ToString(), id.ToString());
            TempData["Success"] = "Vendor deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            TempData["Error"] = isAr
                ? "لا يمكن حذف هذا المورد لأنه مرتبط بفواتير."
                : "Cannot delete this vendor because it has linked invoices.";
        }
        return RedirectToAction(nameof(Index));
    }
}
