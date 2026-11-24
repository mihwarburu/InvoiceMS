using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Carrier;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

 [Authorize]
public class CarriersController : Controller
{
    private readonly ICarrierService _carrierService;
    private readonly IVendorService  _vendorService;
    private readonly IAuditService   _audit;
    private readonly IWebHostEnvironment _env;

    public CarriersController(ICarrierService carrierService, IVendorService vendorService, IAuditService audit, IWebHostEnvironment env)
    {
        _carrierService = carrierService;
        _vendorService  = vendorService;
        _audit = audit;
        _env = env;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.Carriers.View)) return Forbid();
        var all = await _carrierService.GetAllAsync(search);
        ViewBag.Search = search;

        const int PageSize = 20;
        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * PageSize).Take(PageSize).ToList());
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.Carriers.View)) return Forbid();
        var c = await _carrierService.GetByIdAsync(id);
        if (c == null) return NotFound();
        return View(c);
    }

    public async Task<IActionResult> Create()
    {
        if (!User.HasPermission(Permissions.Carriers.Add)) return Forbid();
        await PopulateVendorsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCarrierDto dto, IFormFile? attachment)
    {
        if (!User.HasPermission(Permissions.Carriers.Add)) return Forbid();
        if (!ModelState.IsValid) { await PopulateVendorsAsync(); return View(dto); }
        dto.AttachmentPath = await SaveAttachmentAsync(attachment, "carriers");
        await _carrierService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "Carrier", "", dto.Name);
        TempData["Success"] = "Carrier created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Carriers.Edit)) return Forbid();
        var c = await _carrierService.GetByIdAsync(id);
        if (c == null) return NotFound();
        await PopulateVendorsAsync();
        return View(new EditCarrierDto
        {
            Id = c.Id, Name = c.Name, NationalId = c.NationalId, TaxNumber = c.TaxNumber,
            ContactInfo = c.ContactInfo,
            AddressCountry = c.AddressCountry, AddressState = c.AddressState,
            AddressDistrict = c.AddressDistrict, AddressStreet = c.AddressStreet,
            AddressPostalCode = c.AddressPostalCode,
            ShippingCountry = c.ShippingCountry, ShippingState = c.ShippingState,
            ShippingDistrict = c.ShippingDistrict, ShippingStreet = c.ShippingStreet,
            ShippingPostalCode = c.ShippingPostalCode,
            AttachmentPath = c.AttachmentPath,
            VendorId = c.VendorId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCarrierDto dto, IFormFile? attachment)
    {
        if (!User.HasPermission(Permissions.Carriers.Edit)) return Forbid();
        if (!ModelState.IsValid)
        {
            await PopulateVendorsAsync();
            ViewBag.Error = string.Join(" | ", ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return View(dto);
        }
        try
        {
            var newPath = await SaveAttachmentAsync(attachment, "carriers");
            if (!string.IsNullOrEmpty(newPath)) dto.AttachmentPath = newPath;
            if (dto.VendorId == Guid.Empty) dto.VendorId = null;
            await _carrierService.UpdateAsync(dto);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Updated", "Carrier", dto.Id.ToString(), dto.Name);
            TempData["Success"] = "Carrier updated successfully.";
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
        await _carrierService.ToggleActiveAsync(id);
        TempData["Success"] = "Carrier status updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Carriers.Delete)) return Forbid();
        try
        {
            await _carrierService.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Deleted", "Carrier", id.ToString(), id.ToString());
            TempData["Success"] = "Carrier deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            TempData["Error"] = isAr
                ? "لا يمكن حذف هذا الناقل لأنه مرتبط بفواتير أو مركبات."
                : "Cannot delete this carrier because it has linked invoices or vehicles.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateVendorsAsync()
    {
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors = vendors
            .OrderBy(v => v.Name)
            .Select(v => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = v.Id.ToString(),
                Text  = v.Name
            }).ToList();
        ViewBag.VendorPlaceholder = isAr ? "— اختر المورد (اختياري) —" : "— Select Vendor (optional) —";
    }

    private async Task<string> SaveAttachmentAsync(IFormFile? file, string folder)
    {
        if (file == null || file.Length == 0) return string.Empty;
        var allowed = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".docx", ".xlsx" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext)) return string.Empty;
        var dir = Path.Combine(_env.WebRootPath, "uploads", "attachments", folder);
        Directory.CreateDirectory(dir);
        var fileName = $"{Guid.NewGuid()}{ext}";
        var path = Path.Combine(dir, fileName);
        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/uploads/attachments/{folder}/{fileName}";
    }
}
