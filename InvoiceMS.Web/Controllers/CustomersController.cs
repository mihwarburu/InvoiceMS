using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Customer;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly ICustomerService _customerService;
    private readonly IAuditService    _audit;
    private readonly IWebHostEnvironment _env;

    public CustomersController(ICustomerService customerService, IAuditService audit, IWebHostEnvironment env)
    {
        _customerService = customerService;
        _audit = audit;
        _env = env;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        if (!User.HasPermission(Permissions.Customers.View)) return Forbid();
        var all = await _customerService.GetAllAsync(search);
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
        if (!User.HasPermission(Permissions.Customers.View)) return Forbid();
        var c = await _customerService.GetByIdAsync(id);
        if (c == null) return NotFound();
        return View(c);
    }

    public IActionResult Create()
    {
        if (!User.HasPermission(Permissions.Customers.Add)) return Forbid();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCustomerDto dto, IFormFile? attachment)
    {
        if (!User.HasPermission(Permissions.Customers.Add)) return Forbid();
        if (!ModelState.IsValid) return View(dto);
        dto.AttachmentPath = await SaveAttachmentAsync(attachment, "customers");
        await _customerService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "Customer", "", dto.Name);
        TempData["Success"] = "Customer created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Customers.Edit)) return Forbid();
        var c = await _customerService.GetByIdAsync(id);
        if (c == null) return NotFound();
        return View(new EditCustomerDto
        {
            Id = c.Id, Name = c.Name, TaxId = c.TaxId, TaxNumber = c.TaxNumber,
            ContactInfo = c.ContactInfo, Address = c.Address,
            AddressCountry = c.AddressCountry, AddressState = c.AddressState,
            AddressDistrict = c.AddressDistrict, AddressStreet = c.AddressStreet,
            AddressPostalCode = c.AddressPostalCode,
            ShippingCountry = c.ShippingCountry, ShippingState = c.ShippingState,
            ShippingDistrict = c.ShippingDistrict, ShippingStreet = c.ShippingStreet,
            ShippingPostalCode = c.ShippingPostalCode,
            AttachmentPath = c.AttachmentPath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCustomerDto dto, IFormFile? attachment)
    {
        if (!User.HasPermission(Permissions.Customers.Edit)) return Forbid();
        if (!ModelState.IsValid)
        {
            ViewBag.Error = string.Join(" | ", ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return View(dto);
        }
        try
        {
            var newPath = await SaveAttachmentAsync(attachment, "customers");
            if (!string.IsNullOrEmpty(newPath)) dto.AttachmentPath = newPath;
            await _customerService.UpdateAsync(dto);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Updated", "Customer", dto.Id.ToString(), dto.Name);
            TempData["Success"] = "Customer updated successfully.";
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
        await _customerService.ToggleActiveAsync(id);
        TempData["Success"] = "Customer status updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Customers.Delete)) return Forbid();
        try
        {
            await _customerService.DeleteAsync(id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Deleted", "Customer", id.ToString(), id.ToString());
            TempData["Success"] = "Customer deleted successfully.";
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            TempData["Error"] = isAr
                ? "لا يمكن حذف هذا العميل لأنه مرتبط بفواتير."
                : "Cannot delete this customer because it has linked invoices.";
        }
        return RedirectToAction(nameof(Index));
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
