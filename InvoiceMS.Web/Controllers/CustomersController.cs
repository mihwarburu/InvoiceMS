using System.Security.Claims;
using InvoiceMS.Application.DTOs.Customer;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly ICustomerService _customerService;
    private readonly IAuditService    _audit;

    public CustomersController(ICustomerService customerService, IAuditService audit)
    {
        _customerService = customerService;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var customers = await _customerService.GetAllAsync(search);
        ViewBag.Search = search;
        return View(customers);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCustomerDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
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
        var customer = await _customerService.GetByIdAsync(id);
        if (customer == null) return NotFound();
        return View(new EditCustomerDto
        {
            Id = customer.Id, Name = customer.Name,
            TaxId = customer.TaxId, ContactInfo = customer.ContactInfo, Address = customer.Address
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCustomerDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        await _customerService.UpdateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Updated", "Customer", dto.Id.ToString(), dto.Name);
        TempData["Success"] = "Customer updated successfully.";
        return RedirectToAction(nameof(Index));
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
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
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
}
