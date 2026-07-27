using System.Security.Claims;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class InvoicesController : Controller
{
    private readonly IInvoiceService _invoiceService;
    private readonly IVendorService _vendorService;
    private readonly ICarrierService _carrierService;
    private readonly ICustomerService _customerService;
    private readonly IPricingService _pricing;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<InvoicesController> _logger;
    private readonly IAuditService _audit;
    private readonly AppDbContext _db;

    public InvoicesController(
        IInvoiceService invoiceService,
        IVendorService vendorService,
        ICarrierService carrierService,
        ICustomerService customerService,
        IPricingService pricing,
        IWebHostEnvironment env,
        ILogger<InvoicesController> logger,
        IAuditService audit,
        AppDbContext db)
    {
        _invoiceService = invoiceService;
        _vendorService = vendorService;
        _carrierService = carrierService;
        _customerService = customerService;
        _pricing = pricing;
        _env = env;
        _logger = logger;
        _audit = audit;
        _db = db;
    }

    private const int InvoicePageSize = 20;

    public async Task<IActionResult> Index(InvoiceFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        if (filter.Page < 1) filter.Page = 1;

        var totalCount = await _invoiceService.CountAsync(filter);
        var totalPages = (int)Math.Ceiling(totalCount / (double)InvoicePageSize);
        filter.Page = Math.Max(1, Math.Min(filter.Page, Math.Max(1, totalPages)));

        var invoices    = await _invoiceService.GetAllAsync(filter);
        var grandTotal  = await _invoiceService.GetTotalAsync(filter);

        ViewBag.Filter      = filter;
        ViewBag.TotalPages  = totalPages;
        ViewBag.TotalCount  = totalCount;
        ViewBag.GrandTotal  = grandTotal;
        return View(invoices);
    }

    public async Task<IActionResult> Create(string type = "Vendor")
    {
        if (!User.HasPermission(Permissions.Invoices.Add)) return Forbid();
        await PopulateDropdownsAsync();
        var invoiceType = Enum.TryParse<InvoiceType>(type, out var t) ? t : InvoiceType.Vendor;
        var dto = new CreateInvoiceDto
        {
            InvoiceNumber = string.Empty,
            InvoiceDate   = DateTime.Today,
            InvoiceType   = invoiceType
        };
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateInvoiceDto dto, IFormFile? imageFile)
    {
        if (!User.HasPermission(Permissions.Invoices.Add)) return Forbid();
        _logger.LogInformation("Invoice Create POST: InvoiceNumber={Number}, VendorId={VendorId}, VehicleId={VehicleId}, CarrierId={CarrierId}, Type={Type}",
            dto.InvoiceNumber, dto.VendorId, dto.VehicleId, dto.CarrierId, dto.InvoiceType);

        if (dto.VendorId == Guid.Empty)
            ModelState.AddModelError("VendorId", "Vendor is required.");
        if (dto.VehicleId == Guid.Empty)
            ModelState.AddModelError("VehicleId", "Vehicle is required.");
        if (dto.CarrierId == Guid.Empty)
            ModelState.AddModelError("CarrierId", "Carrier is required (select a vehicle from the list).");

        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            _logger.LogWarning("Invoice Create validation failed: {Errors}", errors);
            await PopulateDropdownsAsync();
            return View(dto);
        }

        if (imageFile != null && imageFile.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var ext = Path.GetExtension(imageFile.FileName).ToLower();
            if (!allowedExtensions.Contains(ext))
            {
                ModelState.AddModelError("imageFile", "Only JPG, PNG, or PDF files are allowed.");
                await PopulateDropdownsAsync();
                return View(dto);
            }
            var fileName = $"{Guid.NewGuid()}{ext}";
            var uploadDir = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadDir);
            var uploadPath = Path.Combine(uploadDir, fileName);
            await using var stream = new FileStream(uploadPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await imageFile.CopyToAsync(stream);
            await stream.FlushAsync();
            dto.ImagePath = "/uploads/" + fileName;
        }

        try
        {
            var id = await _invoiceService.CreateAsync(dto);

            if (dto.InvoiceType == InvoiceType.Vendor && !string.IsNullOrWhiteSpace(dto.InvoiceNumber))
            {
                try
                {
                    var trimmed = dto.InvoiceNumber.Trim();
                    var allOrders = await _db.LoadingOrders
                        .Where(o => !o.IsMatched)
                        .ToListAsync();
                    var toMatch = allOrders
                        .Where(o => string.Equals(o.ReceiptNumber.Trim(), trimmed, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    _logger.LogInformation("Auto-match: invoice={Number}, candidates={Count}, matched={MatchCount}",
                        trimmed, allOrders.Count, toMatch.Count);
                    if (toMatch.Any())
                    {
                        foreach (var lo in toMatch)
                        {
                            lo.IsMatched = true;
                            lo.MatchedAt = DateTime.UtcNow;
                        }
                        await _db.SaveChangesAsync();
                    }
                }
                catch (Exception matchEx)
                {
                    _logger.LogError(matchEx, "Auto-match loading orders failed for invoice {Number}", dto.InvoiceNumber);
                }
            }

            _logger.LogInformation("Invoice created successfully: Id={Id}", id);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Created", "Invoice", id.ToString(), dto.InvoiceNumber);
            TempData["Success"] = dto.InvoiceType == InvoiceType.Customer
                ? "Customer invoice created successfully. Carrier invoice auto-generated."
                : "Invoice created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invoice Create duplicate number: {Message}", ex.Message);
            ModelState.AddModelError("InvoiceNumber", ex.Message);
            await PopulateDropdownsAsync();
            return View(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Invoice Create failed unexpectedly");
            ModelState.AddModelError(string.Empty, $"Save failed: {ex.InnerException?.Message ?? ex.Message}");
            await PopulateDropdownsAsync();
            return View(dto);
        }
    }

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();

        if (invoice.InvoiceType == InvoiceType.Customer)
        {
            var allInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto());
            ViewBag.CarrierInvoice = allInvoices
                .FirstOrDefault(i => i.ParentInvoiceId == invoice.Id);
        }

        return View(invoice);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.Edit)) return Forbid();
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();

        var dto = new EditInvoiceDto
        {
            Id = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            InvoiceDate = invoice.InvoiceDate,
            InvoiceType = invoice.InvoiceType,
            MaterialType = invoice.MaterialType,
            Weight = invoice.Weight,
            UnitPrice = invoice.UnitPrice,
            Total = invoice.Total,
            Tax = invoice.Tax,
            TotalAfterTax = invoice.TotalAfterTax,
            TransportPrice = invoice.TransportPrice,
            Description = invoice.Description,
            ImagePath = invoice.ImagePath,
            VendorId = invoice.VendorId,
            CarrierId = invoice.CarrierId,
            VehicleId = invoice.VehicleId,
            CustomerId = invoice.CustomerId,
            VehiclePlateNumber = invoice.CarrierVehicleNumber,
            CarrierName = invoice.CarrierName
        };

        await PopulateDropdownsAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditInvoiceDto dto, IFormFile? imageFile)
    {
        if (!User.HasPermission(Permissions.Invoices.Edit)) return Forbid();
        if (dto.VendorId == Guid.Empty)
            ModelState.AddModelError("VendorId", "Vendor is required.");
        if (dto.VehicleId == Guid.Empty)
            ModelState.AddModelError("VehicleId", "Vehicle is required.");

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(dto);
        }

        if (imageFile != null && imageFile.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var ext = Path.GetExtension(imageFile.FileName).ToLower();
            if (!allowedExtensions.Contains(ext))
            {
                ModelState.AddModelError("imageFile", "Only JPG, PNG, or PDF files are allowed.");
                await PopulateDropdownsAsync();
                return View(dto);
            }
            var fileName = $"{Guid.NewGuid()}{ext}";
            var uploadPath = Path.Combine(_env.WebRootPath, "uploads", fileName);
            await using var stream = new FileStream(uploadPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await imageFile.CopyToAsync(stream);
            await stream.FlushAsync();
            dto.ImagePath = "/uploads/" + fileName;
        }

        try
        {
            var editorName  = User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "";
            var editorEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "";
            await _invoiceService.UpdateAsync(dto, editorName, editorEmail);
            await _audit.LogAsync(
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
                User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
                "Updated", "Invoice", dto.Id.ToString(), dto.InvoiceNumber);
            TempData["Success"] = "Invoice updated successfully.";
            return RedirectToAction(nameof(Details), new { dto.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Invoice Edit failed for Id={Id}", dto.Id);
            ModelState.AddModelError(string.Empty, $"Save failed: {ex.InnerException?.Message ?? ex.Message}");
            await PopulateDropdownsAsync();
            return View(dto);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.Delete)) return Forbid();
        await _invoiceService.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Deleted", "Invoice", id.ToString(), id.ToString());
        TempData["Success"] = "Invoice moved to trash.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Deleted()
    {
        if (!User.HasPermission(Permissions.Invoices.Delete)) return Forbid();
        var invoices = await _invoiceService.GetDeletedAsync();
        return View(invoices);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.Delete)) return Forbid();
        await _invoiceService.RestoreAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Restored", "Invoice", id.ToString(), id.ToString());
        TempData["Success"] = "Invoice restored successfully.";
        return RedirectToAction(nameof(Deleted));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PermanentDelete(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.Delete)) return Forbid();
        await _invoiceService.PermanentDeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "PermanentlyDeleted", "Invoice", id.ToString(), id.ToString());
        TempData["Success"] = "Invoice permanently deleted.";
        return RedirectToAction(nameof(Deleted));
    }

    public async Task<IActionResult> EditHistory(DateTime? from, DateTime? to, string? invoiceNumber)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        var filter = new InvoiceMS.Application.DTOs.Invoice.InvoiceFilterDto
        {
            InvoiceNumber = invoiceNumber,
            Page          = 0   // 0 = no pagination, return all
        };
        var all = await _invoiceService.GetAllAsync(filter);
        var edits = all.Where(i => i.UpdatedAt.HasValue)
                       .Where(i => from == null || i.UpdatedAt!.Value.ToLocalTime().Date >= from.Value.Date)
                       .Where(i => to   == null || i.UpdatedAt!.Value.ToLocalTime().Date <= to.Value.Date)
                       .OrderByDescending(i => i.UpdatedAt)
                       .ToList();

        ViewBag.From          = from;
        ViewBag.To            = to;
        ViewBag.InvoiceNumber = invoiceNumber;
        return View(edits);
    }

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Vendors = new SelectList(
            await _vendorService.GetAllAsync(), "Id", "Name");
        ViewBag.Carriers = new SelectList(
            await _carrierService.GetAllAsync(), "Id", "Name");
        ViewBag.Customers = new SelectList(
            await _customerService.GetAllAsync(), "Id", "Name");
        ViewBag.MaterialTypes = new SelectList(new[]
        {
            new { Value = "ThreeFourths",    Text = "3/4" },
            new { Value = "ThreeEighths",    Text = "3/8" },
            new { Value = "ThreeSixteenths", Text = "3/16" }
        }, "Value", "Text");
    }
    [HttpGet]
    public async Task<IActionResult> GetCustomerPrice(Guid customerId, string materialType)
    {
        if (!Enum.TryParse<MaterialType>(materialType, out var mt))
            return Json(new { price = (decimal?)null });
        var prices = await _pricing.GetAllAsync();
        prices.TryGetValue((customerId, mt), out var price);
        return Json(new { price = price > 0 ? price : (decimal?)null });
    }

    [HttpGet]
    public async Task<IActionResult> CheckNumber(string number, Guid? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(number))
            return Json(new { exists = false });
        var exists = await _invoiceService.NumberExistsAsync(number.Trim(), excludeId);
        return Json(new { exists });
    }

    public async Task<IActionResult> Print(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();

        if (invoice.InvoiceType == InvoiceType.Customer)
        {
            var allInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto());
            ViewBag.CarrierInvoice = allInvoices
                .FirstOrDefault(i => i.ParentInvoiceId == invoice.Id);
        }

        return View(invoice);
    }
    
}
