using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class SandInvoicesController : Controller
{
    private readonly ISandInvoiceService _sandInvoiceService;
    private readonly ICustomerService _customerService;
    private readonly IInvoiceService _invoiceService;
    private readonly IAuditService _audit;
    private readonly ILogger<SandInvoicesController> _logger;

    public SandInvoicesController(
        ISandInvoiceService sandInvoiceService,
        ICustomerService customerService,
        IInvoiceService invoiceService,
        IAuditService audit,
        ILogger<SandInvoicesController> logger)
    {
        _sandInvoiceService = sandInvoiceService;
        _customerService    = customerService;
        _invoiceService     = invoiceService;
        _audit              = audit;
        _logger             = logger;
    }

    public async Task<IActionResult> Index(string? search, DateTime? from, DateTime? to, int page = 1)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        var filter = new InvoiceMS.Application.DTOs.Invoice.InvoiceFilterDto
        {
            InvoiceType   = InvoiceMS.Domain.Enums.InvoiceType.SandCustomer,
            InvoiceNumber = search,
            DateFrom = from,
            DateTo   = to,
            Page     = page
        };

        var invoices = await _invoiceService.GetAllAsync(filter);
        var total    = await _invoiceService.GetTotalAsync(filter);

        ViewBag.Search = search;
        ViewBag.From   = from?.ToString("yyyy-MM-dd");
        ViewBag.To     = to?.ToString("yyyy-MM-dd");
        ViewBag.Page   = page;
        ViewBag.GrandTotal = total;

        return View(invoices);
    }

    public async Task<IActionResult> Create()
    {
        if (!User.HasPermission(Permissions.Invoices.Add)) return Forbid();
        await PopulateDropdownsAsync();
        var dto = new CreateSandInvoiceDto { InvoiceDate = DateTime.Today };
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSandInvoiceDto dto)
    {
        if (!User.HasPermission(Permissions.Invoices.Add)) return Forbid();

        if (dto.CustomerId == Guid.Empty)
            ModelState.AddModelError("CustomerId", "Customer is required.");

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(dto);
        }

        try
        {
            var id = await _sandInvoiceService.CreateAsync(dto);

            _logger.LogInformation("Sand invoice created: Id={Id}, Number={Number}", id, dto.InvoiceNumber);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Created", "SandInvoice", id.ToString(), dto.InvoiceNumber);

            TempData["Success"] = "Sand invoice created. Client and carrier invoices have been generated.";
            return RedirectToAction("Details", "Invoices", new { id });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Sand invoice duplicate number: {Message}", ex.Message);
            ModelState.AddModelError("InvoiceNumber", ex.Message);
            await PopulateDropdownsAsync();
            return View(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Sand invoice creation failed");
            ModelState.AddModelError(string.Empty, $"Save failed: {ex.InnerException?.Message ?? ex.Message}");
            await PopulateDropdownsAsync();
            return View(dto);
        }
    }

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Customers = new SelectList(
            await _customerService.GetAllAsync(), "Id", "Name");
    }
}
