using InvoiceMS.Application.DTOs.Vendor;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VendorsController : Controller
{
    private readonly IVendorService _vendorService;

    public VendorsController(IVendorService vendorService)
    {
        _vendorService = vendorService;
    }

    // GET: /Vendors
    public async Task<IActionResult> Index(string? search)
    {
        var vendors = await _vendorService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(vendors);
    }

    // GET: /Vendors/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Vendors/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVendorDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        await _vendorService.CreateAsync(dto);
        TempData["Success"] = "Vendor created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Vendors/Edit/id
    public async Task<IActionResult> Edit(Guid id)
    {
        var vendor = await _vendorService.GetByIdAsync(id);
        if (vendor == null) return NotFound();

        var dto = new EditVendorDto
        {
            Id = vendor.Id,
            Name = vendor.Name,
            TaxId = vendor.TaxId,
            ContactInfo = vendor.ContactInfo,
            Address = vendor.Address
        };

        return View(dto);
    }

    // POST: /Vendors/Edit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditVendorDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        await _vendorService.UpdateAsync(dto);
        TempData["Success"] = "Vendor updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Vendors/ToggleActive/id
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
            TempData["Success"] = "Vendor deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            TempData["Error"] = "Cannot delete this vendor because it has linked invoices.";
        }
        return RedirectToAction(nameof(Index));
    }
}