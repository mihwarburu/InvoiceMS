using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Vendor;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VendorsController : Controller
{
    private readonly IVendorService _vendorService;
    private readonly IAuditService  _audit;
    private readonly IWebHostEnvironment _env;

    public VendorsController(IVendorService vendorService, IAuditService audit, IWebHostEnvironment env)
    {
        _vendorService = vendorService;
        _audit = audit;
        _env = env;
    }

    private const int VendorPageSize = 15;

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vendors.View)) return Forbid();
        var all        = await _vendorService.GetAllAsync(search);
        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)VendorPageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Search     = search;
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;
        return View(all.Skip((page - 1) * VendorPageSize).Take(VendorPageSize).ToList());
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.Vendors.View)) return Forbid();
        var v = await _vendorService.GetByIdAsync(id);
        if (v == null) return NotFound();
        return View(v);
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.Vendors.Add)) return Forbid();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVendorDto dto, IFormFile? attachment)
    {
        if (!User.HasPermission(Permissions.Vendors.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        dto.AttachmentPath = await SaveAttachmentAsync(attachment, "vendors");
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
        if (!User.HasPermission(Permissions.Vendors.Edit)) return Forbid();
        var v = await _vendorService.GetByIdAsync(id);
        if (v == null) return NotFound();
        return View(new EditVendorDto
        {
            Id = v.Id, Name = v.Name, TaxId = v.TaxId, TaxNumber = v.TaxNumber,
            ContactInfo = v.ContactInfo, Address = v.Address,
            AddressCountry = v.AddressCountry, AddressState = v.AddressState,
            AddressDistrict = v.AddressDistrict, AddressStreet = v.AddressStreet,
            AddressPostalCode = v.AddressPostalCode,
            ShippingCountry = v.ShippingCountry, ShippingState = v.ShippingState,
            ShippingDistrict = v.ShippingDistrict, ShippingStreet = v.ShippingStreet,
            ShippingPostalCode = v.ShippingPostalCode,
            AttachmentPath = v.AttachmentPath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditVendorDto dto, IFormFile? attachment)
    {
        if (!User.HasPermission(Permissions.Vendors.Edit)) return Forbid();
        if (!ModelState.IsValid)
        {
            ViewBag.Error = string.Join(" | ", ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return View(dto);
        }
        try
        {
            var newPath = await SaveAttachmentAsync(attachment, "vendors");
            if (!string.IsNullOrEmpty(newPath)) dto.AttachmentPath = newPath;
            await _vendorService.UpdateAsync(dto);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Updated", "Vendor", dto.Id.ToString(), dto.Name);
            TempData["Success"] = "Vendor updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View(dto);
        }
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
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Vendors.Delete)) return Forbid();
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

    private async Task<string> SaveAttachmentAsync(IFormFile? file, string folder)
    {
        if (file == null || file.Length == 0) return string.Empty;
        var dir = Path.Combine(_env.WebRootPath, "uploads", "attachments", folder);
        Directory.CreateDirectory(dir);
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var path = Path.Combine(dir, fileName);
        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/uploads/attachments/{folder}/{fileName}";
    }
}
