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
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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
        AppDbContext db,
        IConfiguration config)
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
        _config = config;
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

        var isBlockInvoice  = dto.MaterialType == MaterialType.Block;
        var isFoodInvoice   = dto.MaterialType == MaterialType.Food;
        var isDieselInvoice = dto.MaterialType == MaterialType.Diesel;

        // Vendor is always optional; VehicleId/CarrierId not required for Block, Food, or Diesel.
        ModelState.Remove("VendorId");
        if (isBlockInvoice || isFoodInvoice || isDieselInvoice)
        {
            ModelState.Remove("VehicleId");
            ModelState.Remove("CarrierId");
            ModelState.Remove("CustomerId");
        }
        else
        {
            if (dto.VehicleId == Guid.Empty)
                ModelState.AddModelError("VehicleId", "Vehicle is required.");
            if (dto.CarrierId == Guid.Empty)
                ModelState.AddModelError("CarrierId", "Carrier is required (select a vehicle from the list).");
        }

        if (!isBlockInvoice && dto.InvoiceType == InvoiceType.Customer && (!dto.CustomerId.HasValue || dto.CustomerId == Guid.Empty))
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            ModelState.AddModelError("CustomerId", isAr ? "العميل مطلوب في فاتورة العميل." : "Customer is required for customer invoices.");
        }

        if (isBlockInvoice && (!dto.BuyFromCustomerId.HasValue || dto.BuyFromCustomerId == Guid.Empty))
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            ModelState.AddModelError("BuyFromCustomerId", isAr ? "يجب اختيار جهة الشراء." : "Buy-from customer is required.");
        }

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
            TempData["Success"] = isBlockInvoice
                ? "Block invoice created successfully."
                : dto.InvoiceType == InvoiceType.Customer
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

        var allInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto());
        if (invoice.MaterialType == MaterialType.Block)
        {
            ViewBag.SellInvoice = allInvoices.FirstOrDefault(i => i.ParentInvoiceId == invoice.Id);
        }
        else if (invoice.InvoiceType == InvoiceType.Customer || invoice.InvoiceType == InvoiceType.SandCustomer)
        {
            ViewBag.CarrierInvoice = allInvoices.FirstOrDefault(i => i.ParentInvoiceId == invoice.Id);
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
            VehiclePlateNumber = invoice.InvoiceType is InvoiceType.SandCustomer or InvoiceType.SandCarrier
                ? invoice.PlateNumber
                : invoice.CarrierVehicleNumber,
            PlateNumber = invoice.PlateNumber,
            CarrierName = invoice.CarrierName,
            DestinationId = invoice.DestinationId,
            BuyFromCustomerId = invoice.BuyFromCustomerId,
            BuyPrice          = invoice.BuyPrice,
            SellToCustomerId  = invoice.SellToCustomerId,
            SalePrice         = invoice.SalePrice
        };

        await PopulateDropdownsAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditInvoiceDto dto, IFormFile? imageFile)
    {
        if (!User.HasPermission(Permissions.Invoices.Edit)) return Forbid();
        var isBlockEdit = dto.MaterialType == MaterialType.Block;
        ModelState.Remove("VendorId");
        if (isBlockEdit)
        {
            ModelState.Remove("VehicleId");
            ModelState.Remove("CarrierId");
            var isArEdit = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            if (!dto.BuyFromCustomerId.HasValue || dto.BuyFromCustomerId == Guid.Empty)
                ModelState.AddModelError("BuyFromCustomerId", isArEdit ? "يجب اختيار جهة الشراء." : "Buy-from is required.");
        }
        else
        {
            if (dto.VehicleId == Guid.Empty && dto.InvoiceType != InvoiceType.SandCustomer && dto.InvoiceType != InvoiceType.SandCarrier)
                ModelState.AddModelError("VehicleId", "Vehicle is required.");
            if ((dto.InvoiceType == InvoiceType.Customer || dto.InvoiceType == InvoiceType.SandCustomer) && (!dto.CustomerId.HasValue || dto.CustomerId == Guid.Empty))
            {
                var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
                ModelState.AddModelError("CustomerId", isAr ? "العميل مطلوب في فاتورة العميل." : "Customer is required for customer invoices.");
            }
        }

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

    public async Task<IActionResult> ExportPdf(InvoiceFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        filter.Page = 0; // all records
        var invoices = await _invoiceService.GetAllAsync(filter);
        var isAr     = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        var companyNameAr = _config["CompanyInfo:NameAr"] ?? "";
        var companyNameEn = _config["CompanyInfo:NameEn"] ?? "";
        var companyTax    = _config["CompanyInfo:TaxNumber"] ?? "";
        var companyPhone  = _config["CompanyInfo:Phone"] ?? "";
        var logoPath      = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");

        const string navy   = "#0A2947";
        const string gold   = "#BF9830";

        QuestPDF.Settings.License = LicenseType.Community;

        string dateLabel = filter.DateFrom.HasValue || filter.DateTo.HasValue
            ? $"{filter.DateFrom?.ToString("yyyy-MM-dd") ?? "—"}  →  {filter.DateTo?.ToString("yyyy-MM-dd") ?? "—"}"
            : (isAr ? "كل التواريخ" : "All Dates");

        string typeLabel = filter.InvoiceType switch
        {
            InvoiceType.Customer => isAr ? "فاتورة عميل" : "Customer",
            InvoiceType.Vendor   => isAr ? "فاتورة مورد" : "Vendor",
            InvoiceType.Carrier  => isAr ? "فاتورة ناقل" : "Carrier",
            _                    => isAr ? "الكل" : "All"
        };

        string matLabel = filter.MaterialType switch
        {
            MaterialType.ThreeFourths    => "3/4",
            MaterialType.ThreeEighths    => "3/8",
            MaterialType.ThreeSixteenths => "3/16",
            MaterialType.Sand            => isAr ? "رمل" : "Sand",
            MaterialType.Subbase         => isAr ? "صب بيز" : "Subbase",
            MaterialType.Block           => isAr ? "بلوك" : "Block",
            MaterialType.Food            => isAr ? "طعام" : "Food",
            MaterialType.Diesel          => isAr ? "ديزل" : "Diesel",
            _                            => isAr ? "الكل" : "All"
        };

        var headers = isAr
            ? new[] { "#", "رقم الفاتورة", "النوع", "التاريخ", "المادة", "المورد", "الناقل", "العميل", "الوزن", "الإجمالي بعد الضريبة", "الحالة" }
            : new[] { "#", "Invoice #",    "Type", "Date",    "Material", "Vendor", "Carrier", "Customer", "Weight", "Total (incl. Tax)", "Status" };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Amiri"));

            page.Header().ShowOnce().Column(col =>
            {
                col.Item().Row(row =>
                {
                    if (System.IO.File.Exists(logoPath))
                        row.ConstantItem(80).Image(logoPath).FitWidth();
                    else
                        row.ConstantItem(80);
                    row.RelativeItem().PaddingLeft(10).Column(c =>
                    {
                        c.Item().Text(isAr ? companyNameAr : companyNameEn).Bold().FontSize(14).FontColor(navy).FontFamily("Amiri");
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().Text((isAr ? "الرقم الضريبي: " : "Tax #: ") + companyTax).FontSize(8);
                        if (!string.IsNullOrEmpty(companyPhone))
                            c.Item().Text("☎ " + companyPhone).FontSize(8);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text(isAr ? "تقرير الفواتير" : "Invoices Report").Bold().FontSize(13).FontColor(navy);
                        c.Item().AlignRight().Text((isAr ? "التاريخ: " : "Date: ") + dateLabel).FontSize(8);
                        c.Item().AlignRight().Text((isAr ? "النوع: " : "Type: ") + typeLabel + "   |   " + (isAr ? "المادة: " : "Material: ") + matLabel).FontSize(8);
                        c.Item().AlignRight().Text((isAr ? "طباعة: " : "Printed: ") + DateTime.Now.ToString("yyyy-MM-dd HH:mm")).FontSize(7).FontColor("#888");
                    });
                });
                col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(navy);
            });

            page.Content().PaddingTop(8).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(20);  // #
                    c.RelativeColumn(2);   // Invoice #
                    c.RelativeColumn(1.5f);// Type
                    c.RelativeColumn(1.5f);// Date
                    c.RelativeColumn(1);   // Material
                    c.RelativeColumn(2);   // Vendor
                    c.RelativeColumn(2);   // Carrier
                    c.RelativeColumn(2);   // Customer
                    c.RelativeColumn(1.5f);// Weight
                    c.RelativeColumn(2);   // Total
                    c.RelativeColumn(1.5f);// Status
                });

                t.Header(h =>
                {
                    foreach (var hdr in headers)
                        h.Cell().Background(navy).Padding(4).AlignCenter()
                            .Text(hdr).FontColor(Colors.White).Bold().FontSize(7.5f).FontFamily("Amiri");
                });

                int n = 0;
                decimal totalWeight = 0, totalAmount = 0;
                foreach (var inv in invoices)
                {
                    n++;
                    var bg = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();

                    string invType = inv.InvoiceType switch
                    {
                        InvoiceType.Customer => isAr ? "عميل"  : "Customer",
                        InvoiceType.Vendor   => isAr ? "مورد"  : "Vendor",
                        _                    => isAr ? "ناقل"  : "Carrier"
                    };
                    string status = inv.Status == InvoiceStatus.Matched
                        ? (isAr ? "مطابق"     : "Matched")
                        : (isAr ? "في الانتظار" : "Awaiting");

                    string matDisplay = inv.MaterialType switch
                    {
                        MaterialType.ThreeFourths    => "3/4",
                        MaterialType.ThreeEighths    => "3/8",
                        MaterialType.ThreeSixteenths => "3/16",
                        MaterialType.Sand            => isAr ? "رمل" : "Sand",
                        MaterialType.Subbase         => isAr ? "صب بيز" : "Subbase",
                        MaterialType.Block           => isAr ? "بلوك" : "Block",
                        MaterialType.Food            => isAr ? "طعام" : "Food",
                        MaterialType.Diesel          => isAr ? "ديزل" : "Diesel",
                        _                            => inv.MaterialType.ToString()
                    };

                    void Cell(string text, bool center = false) =>
                        t.Cell().Background(bg).Padding(3)
                            .Element(e => center ? e.AlignCenter() : e.AlignLeft())
                            .Text(text).FontSize(7.5f).FontFamily("Amiri");

                    Cell(n.ToString(), true);
                    Cell(inv.InvoiceNumber);
                    Cell(invType, true);
                    Cell(inv.InvoiceDate.ToString("yyyy-MM-dd"), true);
                    Cell(matDisplay, true);
                    Cell(inv.VendorName ?? "");
                    Cell(inv.CarrierName ?? "");
                    Cell(inv.CustomerName ?? "");
                    Cell(inv.Weight.ToString("N3"), true);
                    Cell(inv.TotalAfterTax.ToString("N2"), true);
                    Cell(status, true);

                    totalWeight += inv.Weight;
                    totalAmount += inv.TotalAfterTax;
                }

                // Totals row
                t.Cell().ColumnSpan(8).Background(navy).Padding(4).AlignRight()
                    .Text(isAr ? "الإجمالي" : "Total").FontColor(Colors.White).Bold().FontSize(8).FontFamily("Amiri");
                t.Cell().Background(navy).Padding(4).AlignCenter()
                    .Text(totalWeight.ToString("N3")).FontColor(Colors.White).Bold().FontSize(8);
                t.Cell().Background(navy).Padding(4).AlignCenter()
                    .Text(totalAmount.ToString("N2")).FontColor(Colors.White).Bold().FontSize(8);
                t.Cell().Background(navy).Padding(4).AlignCenter()
                    .Text(n.ToString() + (isAr ? " فاتورة" : " inv.")).FontColor(Colors.White).Bold().FontSize(8);
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                x.Span(isAr ? " من " : " of "); x.TotalPages();
            });
        }));

        return File(pdf.GeneratePdf(), "application/pdf",
            $"Invoices_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    private readonly IConfiguration _config;

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Vendors = new SelectList(
            await _vendorService.GetAllAsync(), "Id", "Name");
        var allCarriers = await _carrierService.GetAllAsync();
        ViewBag.Carriers = new SelectList(allCarriers, "Id", "Name");
        ViewBag.CarrierVendors = allCarriers
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new { id = c.Id.ToString(), name = c.Name })
            .ToList();
        ViewBag.Customers = new SelectList(
            await _customerService.GetAllAsync(), "Id", "Name");
        var _isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        ViewBag.MaterialTypes = new SelectList(new[]
        {
            new { Value = "ThreeFourths",    Text = "3/4" },
            new { Value = "ThreeEighths",    Text = "3/8" },
            new { Value = "ThreeSixteenths", Text = "3/16" },
            new { Value = "Sand",            Text = _isAr ? "رمل" : "Sand" },
            new { Value = "Subbase",         Text = _isAr ? "صب بيز" : "Subbase" },
            new { Value = "Block",           Text = _isAr ? "بلوك" : "Block" },
            new { Value = "Food",            Text = _isAr ? "طعام (مطعم)" : "Food (Restaurant)" },
            new { Value = "Diesel",          Text = _isAr ? "ديزل" : "Diesel" }
        }, "Value", "Text");

        var allCustomers = await _customerService.GetAllAsync();
        ViewBag.BuyFromCustomers = new SelectList(allCustomers, "Id", "Name");
        ViewBag.SellToCustomers  = new SelectList(allCustomers, "Id", "Name");

        ViewBag.SandDestinations = new SelectList(
            await _db.SandDestinations.OrderBy(d => d.Name).ToListAsync(), "Id", "Name");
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
    public async Task<IActionResult> CheckNumber(string number, Guid? excludeId = null, string? materialType = null)
    {
        if (string.IsNullOrWhiteSpace(number))
            return Json(new { exists = false });
        MaterialType? mt = Enum.TryParse<MaterialType>(materialType, out var parsed) ? parsed : null;
        var exists = await _invoiceService.NumberExistsAsync(number.Trim(), excludeId, mt);
        return Json(new { exists });
    }

    public async Task<IActionResult> Print(Guid id)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();

        var allInvoicesPrint = await _invoiceService.GetAllAsync(new InvoiceFilterDto());
        if (invoice.MaterialType == MaterialType.Block)
        {
            ViewBag.SellInvoice = allInvoicesPrint.FirstOrDefault(i => i.ParentInvoiceId == invoice.Id);
        }
        else if (invoice.InvoiceType == InvoiceType.Customer || invoice.InvoiceType == InvoiceType.SandCustomer)
        {
            ViewBag.CarrierInvoice = allInvoicesPrint.FirstOrDefault(i => i.ParentInvoiceId == invoice.Id);
        }

        return View(invoice);
    }
    
}
