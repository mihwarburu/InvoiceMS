using InvoiceMS.Application.Constants;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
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
public class LoadingOrdersController : Controller
{
    private readonly AppDbContext        _db;
    private readonly IVendorService      _vendorService;
    private readonly ICustomerService    _customerService;
    private readonly IConfiguration      _config;
    private readonly IWebHostEnvironment _env;

    public LoadingOrdersController(AppDbContext db, IVendorService vendorService,
                                   ICustomerService customerService,
                                   IConfiguration config, IWebHostEnvironment env)
    {
        _db              = db;
        _vendorService   = vendorService;
        _customerService = customerService;
        _config          = config;
        _env             = env;
    }

    // ── Index ──────────────────────────────────────────────────────────────

    private const int PageSize = 15;

    public async Task<IActionResult> Index(string? search, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.View)) return Forbid();
        var query = _db.LoadingOrders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(o => o.OrderNumber.Contains(search)
                                  || o.SupplierName.Contains(search)
                                  || o.ReceiptNumber.Contains(search));
        if (dateFrom.HasValue) query = query.Where(o => o.Date >= dateFrom.Value);
        if (dateTo.HasValue)   query = query.Where(o => o.Date <= dateTo.Value);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

        var orders = await query
            .Include(o => o.Items)
            .Include(o => o.Package)
            .OrderBy(o => o.Package != null ? o.Package.PackageNumber : "zzz")
            .ThenByDescending(o => o.Date).ThenByDescending(o => o.CreatedAt)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .ToListAsync();

        ViewBag.Search     = search;
        ViewBag.DateFrom   = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo     = dateTo?.ToString("yyyy-MM-dd");
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;
        return View(orders);
    }

    // ── Create ─────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create(Guid? packageId = null)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.Add)) return Forbid();

        if (!packageId.HasValue)
        {
            TempData["Error"] = "يجب إنشاء أمر التحميل ضمن حزمة. / Loading orders must be created within a package.";
            return RedirectToAction("Index", "Packages");
        }

        var pkg = await _db.LoadingOrderPackages.FindAsync(packageId.Value);
        if (pkg == null || pkg.Status != PackageStatus.Draft)
        {
            TempData["Error"] = "الحزمة غير موجودة أو لا يمكن التعديل عليها. / Package not found or not editable.";
            return RedirectToAction("Index", "Packages");
        }

        ViewBag.NextNumber    = await NextOrderNumberAsync();
        ViewBag.PackageId     = packageId;
        ViewBag.PackageNumber = pkg.PackageNumber;
        await PopulateVendorsAsync();
        await PopulateCustomersAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string orderNumber, DateTime date,
        Guid? vendorId, string? supplierRef,
        string? receiptNumber, string? crusherName, string? screenNumber, string? notes,
        Guid? customerId,
        Guid? packageId,
        List<string>?  materialType,
        List<string>?  unit,
        List<decimal>? quantity)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.Add)) return Forbid();
        if (string.IsNullOrWhiteSpace(orderNumber))
            ModelState.AddModelError("orderNumber", "رقم الأمر مطلوب / Order number is required.");

        if (await _db.LoadingOrders.AnyAsync(o => o.OrderNumber == orderNumber.Trim()))
            ModelState.AddModelError("orderNumber", "رقم الأمر مستخدم مسبقاً / Order number already exists.");

        // Package is mandatory
        if (!packageId.HasValue)
        {
            TempData["Error"] = "يجب إنشاء أمر التحميل ضمن حزمة. / Loading orders must be created within a package.";
            return RedirectToAction("Index", "Packages");
        }

        LoadingOrderPackage? pkg = await _db.LoadingOrderPackages.FindAsync(packageId.Value);
        if (pkg == null || pkg.Status != PackageStatus.Draft)
        {
            ModelState.AddModelError("packageId", "الحزمة غير صالحة أو مُرسَلة.");
        }

        var vendors      = await _vendorService.GetAllAsync();
        var vendor       = vendorId.HasValue ? vendors.FirstOrDefault(v => v.Id == vendorId.Value) : null;
        var supplierName = vendor?.Name ?? "";

        var customers        = await _customerService.GetAllAsync();
        var customer         = customerId.HasValue ? customers.FirstOrDefault(c => c.Id == customerId.Value) : null;
        var destinationName  = customer?.Name ?? "";

        if (!ModelState.IsValid)
        {
            ViewBag.NextNumber    = orderNumber;
            ViewBag.PackageId     = packageId;
            ViewBag.PackageNumber = pkg?.PackageNumber;
            await PopulateVendorsAsync(vendorId);
            await PopulateCustomersAsync(customerId);
            return View();
        }

        var order = new LoadingOrder
        {
            Id              = Guid.NewGuid(),
            OrderNumber     = orderNumber.Trim(),
            Date            = date,
            SupplierName    = supplierName,
            SupplierRef     = supplierRef?.Trim()    ?? "",
            ReceiptNumber   = receiptNumber?.Trim()  ?? "",
            CrusherName     = crusherName?.Trim()    ?? "",
            ScreenNumber    = screenNumber?.Trim()   ?? "",
            Notes           = notes?.Trim()          ?? "",
            CustomerId      = customerId,
            DestinationName = destinationName,
            PackageId       = packageId,
            CreatedAt       = DateTime.UtcNow
        };

        int count = materialType?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            var mtStr = materialType![i];
            if (string.IsNullOrEmpty(mtStr)) continue;
            if (!Enum.TryParse<MaterialType>(mtStr, out var mt)) continue;

            var qty = quantity?[i] ?? 0;
            order.Items.Add(new LoadingOrderItem
            {
                Id             = Guid.NewGuid(),
                LoadingOrderId = order.Id,
                MaterialType   = mt,
                Unit           = unit?[i]?.Trim() ?? "ton",
                Quantity       = qty,
                Price          = 0,
                Total          = 0
            });
        }

        _db.LoadingOrders.Add(order);
        await _db.SaveChangesAsync();

        TempData["Success"] = "تم حفظ أمر التحميل / Loading order saved.";
        if (packageId.HasValue)
            return RedirectToAction("Details", "Packages", new { id = packageId.Value });
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    // ── Details ────────────────────────────────────────────────────────────

    public async Task<IActionResult> Details(Guid id)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.View)) return Forbid();
        var order = await _db.LoadingOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }

    // ── Edit ───────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.Edit)) return Forbid();
        var order = await _db.LoadingOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        var vendors = await _vendorService.GetAllAsync();
        var matched = vendors.FirstOrDefault(v => v.Name == order.SupplierName);
        await PopulateVendorsAsync(matched?.Id);
        await PopulateCustomersAsync(order.CustomerId);
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        string? orderNumber, string? date,
        Guid? vendorId, string? supplierRef,
        string? receiptNumber, string? crusherName, string? screenNumber, string? notes,
        Guid? customerId,
        List<string>? materialType,
        List<string>? unit,
        List<string>? quantity)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.Edit)) return Forbid();
        var order = await _db.LoadingOrders.FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        var trimmedNumber = orderNumber?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(trimmedNumber))
            ModelState.AddModelError("orderNumber", "رقم الأمر مطلوب / Order number is required.");
        else if (await _db.LoadingOrders.AnyAsync(o => o.OrderNumber == trimmedNumber && o.Id != id))
            ModelState.AddModelError("orderNumber", "رقم الأمر مستخدم مسبقاً / Order number already exists.");

        if (!DateTime.TryParseExact(date, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var parsedDate))
            ModelState.AddModelError("date", "التاريخ غير صالح / Invalid date.");

        var vendors         = await _vendorService.GetAllAsync();
        var vendor          = vendorId.HasValue ? vendors.FirstOrDefault(v => v.Id == vendorId.Value) : null;
        var supplierName    = vendor?.Name ?? order.SupplierName;

        var customers       = await _customerService.GetAllAsync();
        var customer        = customerId.HasValue ? customers.FirstOrDefault(c => c.Id == customerId.Value) : null;
        var destinationName = customer?.Name ?? "";

        if (!ModelState.IsValid)
        {
            order.Items = await _db.LoadingOrderItems.Where(i => i.LoadingOrderId == id).ToListAsync();
            await PopulateVendorsAsync(vendorId);
            await PopulateCustomersAsync(customerId);
            return View(order);
        }

        // Update header fields
        order.OrderNumber     = trimmedNumber;
        order.Date            = parsedDate;
        order.SupplierName    = supplierName;
        order.SupplierRef     = supplierRef?.Trim()   ?? "";
        order.ReceiptNumber   = receiptNumber?.Trim() ?? "";
        order.CrusherName     = crusherName?.Trim()   ?? "";
        order.ScreenNumber    = screenNumber?.Trim()  ?? "";
        order.Notes           = notes?.Trim()         ?? "";
        order.CustomerId      = customerId;
        order.DestinationName = destinationName;

        // Replace items — reload from DB then delete, to avoid EF tracking conflicts
        var existingItems = await _db.LoadingOrderItems.Where(i => i.LoadingOrderId == id).ToListAsync();
        _db.LoadingOrderItems.RemoveRange(existingItems);

        int count = materialType?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            var mtStr = materialType![i];
            if (string.IsNullOrEmpty(mtStr)) continue;
            if (!Enum.TryParse<MaterialType>(mtStr, out var mt)) continue;

            decimal.TryParse(quantity?[i], System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var qty);

            _db.LoadingOrderItems.Add(new LoadingOrderItem
            {
                Id             = Guid.NewGuid(),
                LoadingOrderId = order.Id,
                MaterialType   = mt,
                Unit           = unit?[i]?.Trim() ?? "ton",
                Quantity       = qty,
                Price          = 0,
                Total          = 0
            });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "تم تحديث أمر التحميل / Loading order updated.";
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    // ── Delete ─────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.Delete)) return Forbid();
        var order = await _db.LoadingOrders.FindAsync(id);
        if (order != null)
        {
            _db.LoadingOrders.Remove(order);
            await _db.SaveChangesAsync();
        }
        TempData["Success"] = "تم الحذف / Deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ── Export PDF ─────────────────────────────────────────────────────────

    public async Task<IActionResult> ExportPdf(Guid id)
    {
        if (!User.HasPermission(Permissions.LoadingOrders.View)) return Forbid();
        var order = await _db.LoadingOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        QuestPDF.Settings.License = LicenseType.Community;

        var companyNameAr = _config["CompanyInfo:NameAr"] ?? "";
        var companyNameEn = _config["CompanyInfo:NameEn"] ?? "";
        var companyTax    = _config["CompanyInfo:TaxNumber"] ?? "";
        var companyPhone  = _config["CompanyInfo:Phone"] ?? "";
        var logoPath      = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");

        const string gold   = "#BF9830";
        const string navy   = "#0A2947";
        const string border = "#CCCCCC";
        const string grey   = "#888888";

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(25);
            page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Amiri"));

            page.Content().Column(col =>
            {
                // ── HEADER: logo left · company name right ──
                col.Item().PaddingBottom(6).Row(row =>
                {
                    if (System.IO.File.Exists(logoPath))
                        row.ConstantItem(140).Image(logoPath).FitWidth();
                    else
                        row.ConstantItem(140);
                    row.RelativeItem();
                    row.AutoItem().Column(c =>
                    {
                        c.Item().AlignRight().Text(companyNameAr).Bold().FontSize(22).FontColor(navy).FontFamily("Amiri");
                        c.Item().AlignRight().Text(companyNameEn.ToUpper()).Bold().FontSize(10).FontColor(gold);
                    });
                });

                col.Item().LineHorizontal(1.5f).LineColor(navy);
                col.Item().Height(8);

                // ── No. | أمر تحميل | Date ──
                col.Item().PaddingBottom(6).Row(row =>
                {
                    row.ConstantItem(70).Row(r =>
                    {
                        r.AutoItem().PaddingRight(3).AlignMiddle().Text("No.").FontSize(7);
                        r.RelativeItem().MinHeight(10).CornerRadius(3).Border(1).BorderColor(border)
                            .PaddingHorizontal(2).AlignMiddle().Text(order.OrderNumber).Bold().FontSize(8);
                    });

                    row.RelativeItem().AlignCenter().Column(c =>
                    {
                        c.Item().AlignCenter().Text("أمـر تحميل").Bold().FontSize(13).FontColor(navy).FontFamily("Amiri");
                        c.Item().AlignCenter().Text("LOAD ORDER").Bold().FontSize(8).FontColor(gold);
                    });

                    row.ConstantItem(110).Row(r =>
                    {
                        r.RelativeItem().MinHeight(10).CornerRadius(3).Border(1).BorderColor(border)
                            .AlignCenter().AlignMiddle().Text(order.Date.Year.ToString()).FontSize(7);
                        r.RelativeItem().MinHeight(10).CornerRadius(3).Border(1).BorderColor(border)
                            .AlignCenter().AlignMiddle().Text(order.Date.Month.ToString("D2")).FontSize(7);
                        r.RelativeItem().MinHeight(10).CornerRadius(3).Border(1).BorderColor(border)
                            .AlignCenter().AlignMiddle().Text(order.Date.Day.ToString("D2")).FontSize(7);
                        r.ConstantItem(3);
                        r.AutoItem().AlignMiddle().Text("التاريخ").FontSize(7).FontFamily("Amiri");
                    });
                });

                // ── helper: labelled field row ──
                void FieldRow(string arLabel, string enLabel, string value)
                {
                    col.Item().PaddingBottom(4).Row(row =>
                    {
                        row.RelativeItem().MinHeight(16).CornerRadius(3).Border(1).BorderColor(border)
                            .PaddingHorizontal(5).PaddingVertical(2).AlignCenter().AlignMiddle().Text(value).FontSize(8);
                        row.ConstantItem(4);
                        row.ConstantItem(85).CornerRadius(3).Background(gold).PaddingHorizontal(4).PaddingVertical(3).Column(c =>
                        {
                            c.Item().AlignCenter().Text(arLabel).Bold().FontSize(7).FontColor(Colors.White).FontFamily("Amiri");
                            c.Item().AlignCenter().Text(enLabel).FontSize(6).FontColor(Colors.White);
                        });
                    });
                }

                col.Item().Height(4);
                FieldRow("اسم العميل",  "Customer Name", order.DestinationName ?? "");
                FieldRow("اسم الناقل",  "Carrier Name",  order.CrusherName);
                FieldRow("لوحة السيارة","Car Plate No.",  order.ScreenNumber);

                // ── MATERIALS GRID ──
                col.Item().PaddingBottom(4).Row(row =>
                {
                    var items = order.Items.ToList();
                    if (items.Any())
                    {
                        row.RelativeItem().CornerRadius(3).Border(1).BorderColor(border).Table(t =>
                        {
                            t.ColumnsDefinition(c => { foreach (var _ in items) c.RelativeColumn(); });

                            // material type name row
                            foreach (var item in items)
                                t.Cell().CornerRadius(3).Border(1).BorderColor(border).Background("#f0f0f0")
                                    .PaddingHorizontal(4).PaddingVertical(3).AlignCenter()
                                    .Text(MaterialLabel(item.MaterialType)).Bold().FontSize(7).FontFamily("Amiri");

                            // quantity label row (underneath material type)
                            foreach (var item in items)
                                t.Cell().CornerRadius(3).Border(1).BorderColor(border)
                                    .PaddingHorizontal(4).PaddingVertical(2).AlignCenter()
                                    .Text("الكمية").FontSize(6).FontColor(grey).FontFamily("Amiri");

                            // spacer
                            foreach (var _ in items)
                                t.Cell().Height(5);

                            // quantity value row
                            foreach (var item in items)
                                t.Cell().MinHeight(18).CornerRadius(3).Border(1).BorderColor(border)
                                    .PaddingHorizontal(4).PaddingVertical(4).AlignCenter().AlignMiddle()
                                    .Text(item.Quantity.ToString("N3")).Bold().FontSize(13);
                        });
                    }
                    else
                    {
                        row.RelativeItem().MinHeight(25).CornerRadius(3).Border(1).BorderColor(border);
                    }

                    row.ConstantItem(4);
                    row.ConstantItem(85).CornerRadius(3).Background(gold).PaddingHorizontal(4).PaddingVertical(3).Column(c =>
                    {
                        c.Item().AlignCenter().Text("نوع المواد").Bold().FontSize(7).FontColor(Colors.White).FontFamily("Amiri");
                        c.Item().AlignCenter().Text("Material Type").FontSize(6).FontColor(Colors.White);
                    });
                });

                FieldRow("ملاحظات", "Notes", order.Notes ?? "");

                col.Item().PaddingTop(2).PaddingBottom(6).MinHeight(12).CornerRadius(3).Border(1).BorderColor(border);

                // ── SIGNATURES ──
                col.Item().PaddingTop(16).Row(r =>
                {
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Accountant's sign    توقيع المحاسب").FontSize(9).FontFamily("Amiri");
                        c.Item().PaddingTop(22).LineHorizontal(0.5f).LineColor(Colors.Grey.Darken1);
                    });
                    r.ConstantItem(60);
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().AlignRight().Text("توقيع السائق    Driver Sign.").FontSize(9).FontFamily("Amiri");
                        c.Item().PaddingTop(22).LineHorizontal(0.5f).LineColor(Colors.Grey.Darken1);
                    });
                });

                // ── FOOTER ──
                col.Item().PaddingTop(18).Row(outerRow =>
                {
                    outerRow.ConstantItem(10).Background(gold);
                    outerRow.RelativeItem().Background(navy).Padding(12).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            if (!string.IsNullOrEmpty(companyPhone))
                                c.Item().Text($"☎  {companyPhone}").FontColor(Colors.White).FontSize(9);
                            if (!string.IsNullOrEmpty(companyTax))
                                c.Item().PaddingTop(2).Text($"CR: {companyTax}").FontColor(Colors.White).FontSize(9);
                        });
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignRight().Text("المملكة العربية السعودية - الرياض").FontColor(Colors.White).FontSize(9).FontFamily("Amiri");
                            c.Item().AlignRight().PaddingTop(2).Text("Kingdom of Saudi Arabia - Riyadh").FontColor(Colors.White).FontSize(9);
                        });
                    });
                });
            });
        }));

        return File(pdf.GeneratePdf(), "application/pdf",
            $"LoadingOrder_{order.OrderNumber}_{order.Date:yyyy-MM-dd}.pdf");
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static string MaterialLabel(MaterialType mt) => mt switch
    {
        MaterialType.ThreeFourths    => "3/4",
        MaterialType.ThreeEighths    => "3/8",
        MaterialType.ThreeSixteenths => "3/16",
        _                            => mt.ToString()
    };

    private IQueryable<LoadingOrder> BuildReconcileQuery(string? date, string? dateFrom, string? dateTo)
    {
        var q = _db.LoadingOrders.Include(o => o.Items).AsQueryable();
        if (!string.IsNullOrEmpty(date) &&
            DateTime.TryParseExact(date, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var d))
            return q.Where(o => o.Date.Date == d.Date);
        if (!string.IsNullOrEmpty(dateFrom) &&
            DateTime.TryParseExact(dateFrom, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var df))
            q = q.Where(o => o.Date.Date >= df.Date);
        if (!string.IsNullOrEmpty(dateTo) &&
            DateTime.TryParseExact(dateTo, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var dt))
            q = q.Where(o => o.Date.Date <= dt.Date);
        return q;
    }

    private static HashSet<string> ParseInvoiceNumbers(string? raw) =>
        (raw ?? "")
            .Split(new[] { '\n', '\r', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private async Task PopulateVendorsAsync(Guid? selectedId = null)
    {
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors = new SelectList(vendors, "Id", "Name", selectedId);
        ViewBag.VendorsJson = System.Text.Json.JsonSerializer.Serialize(
            vendors.Select(v => new { id = v.Id, name = v.Name, taxNumber = v.TaxNumber }));
    }

    private async Task PopulateCustomersAsync(Guid? selectedId = null)
    {
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers = new SelectList(customers, "Id", "Name", selectedId);
    }

    private async Task<string> NextOrderNumberAsync()
    {
        var last = await _db.LoadingOrders
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => o.OrderNumber)
            .FirstOrDefaultAsync();

        if (last != null && int.TryParse(last, out int n))
            return (n + 1).ToString();

        return (await _db.LoadingOrders.CountAsync() + 1).ToString();
    }

    [HttpGet]
    public async Task<IActionResult> Reconcile(string? date, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Matching.View)) return Forbid();
        var orders = await BuildReconcileQuery(date, dateFrom, dateTo)
            .OrderBy(o => o.IsMatched).ThenBy(o => o.Date).ThenBy(o => o.OrderNumber)
            .ToListAsync();

        ViewBag.Date     = date;
        ViewBag.DateFrom = dateFrom;
        ViewBag.DateTo   = dateTo;
        return View(orders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MatchInvoice(
        string? invoiceNumber, string? date, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Matching.Add)) return Forbid();
        var trimmed = invoiceNumber?.Trim() ?? "";
        if (!string.IsNullOrEmpty(trimmed))
        {
            var orders = await _db.LoadingOrders
                .Where(o => o.ReceiptNumber == trimmed)
                .ToListAsync();

            if (orders.Any())
            {
                foreach (var o in orders) { o.IsMatched = true; o.MatchedAt = DateTime.UtcNow; }
                await _db.SaveChangesAsync();

                // Auto-approve any submitted package where all orders are now matched
                var packageIds = orders
                    .Where(o => o.PackageId.HasValue)
                    .Select(o => o.PackageId!.Value)
                    .Distinct()
                    .ToList();

                foreach (var pkgId in packageIds)
                {
                    var pkg = await _db.LoadingOrderPackages
                        .Include(p => p.LoadingOrders)
                        .FirstOrDefaultAsync(p => p.Id == pkgId);

                    if (pkg != null
                        && pkg.Status == PackageStatus.Submitted
                        && pkg.LoadingOrders.Any()
                        && pkg.LoadingOrders.All(o => o.IsMatched))
                    {
                        pkg.Status     = PackageStatus.Approved;
                        pkg.ReviewedAt = DateTime.UtcNow;
                        pkg.ReviewNote = "تمت الموافقة تلقائياً عند استلام جميع الفواتير. / Auto-approved: all invoices received.";
                        await _db.SaveChangesAsync();
                    }
                }

                TempData["MatchSuccess"] = trimmed;
            }
            else
            {
                TempData["MatchNotFound"] = trimmed;
            }
        }
        return RedirectToAction(nameof(Reconcile), new { date, dateFrom, dateTo });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnmatchOrder(Guid id, string? date, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Matching.Add)) return Forbid();
        var order = await _db.LoadingOrders.FindAsync(id);
        if (order != null) { order.IsMatched = false; order.MatchedAt = null; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Reconcile), new { date, dateFrom, dateTo });
    }

    public async Task<IActionResult> ReconcilePdf(string? date, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Matching.View)) return Forbid();
        QuestPDF.Settings.License = LicenseType.Community;
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        var loadingOrders = await BuildReconcileQuery(date, dateFrom, dateTo)
            .OrderBy(o => o.IsMatched).ThenBy(o => o.Date).ThenBy(o => o.OrderNumber)
            .ToListAsync();

        var missing = loadingOrders.Where(o => !string.IsNullOrEmpty(o.ReceiptNumber) && !o.IsMatched).ToList();
        var matched = loadingOrders.Where(o => !string.IsNullOrEmpty(o.ReceiptNumber) &&  o.IsMatched).ToList();

        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";
        var logoPath    = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");

        string dateLabel = !string.IsNullOrEmpty(date)
            ? date
            : $"{dateFrom ?? "—"}  →  {dateTo ?? "—"}";

        var headers = isAr
            ? new[] { "رقم الإيصال", "رقم الأمر", "التاريخ", "المورد", "شركة النقل", "إجمالي الأمر" }
            : new[] { "Receipt #", "Order #", "Date", "Supplier", "Carrier", "Total" };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(25);
            page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Amiri"));

            page.Header().ShowOnce().Column(col =>
            {
                col.Item().Background("#0a2947").Padding(10).AlignCenter()
                    .Text(isAr ? "تقرير مطابقة الفواتير" : "Invoice Reconciliation Report")
                    .FontColor(Colors.White).Bold().FontSize(14);

                col.Item().PaddingTop(8).Row(r =>
                {
                    r.ConstantItem(100).Image(logoPath).FitWidth();
                    r.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text(t => t.Span(companyName).Bold().FontSize(11));
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "الرقم الضريبي: " : "Tax #: ").Bold().FontSize(9);
                                t.Span(companyTax).FontSize(9);
                            });
                        c.Item().PaddingTop(6).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "التاريخ: " : "Date: ").Bold().FontSize(9);
                            t.Span(dateLabel).FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "تاريخ الطباعة: " : "Printed: ").Bold().FontSize(9);
                            t.Span(DateTime.Now.ToString("yyyy-MM-dd")).FontSize(9);
                        });
                    });
                });

                // Summary row
                col.Item().PaddingTop(10).Row(r =>
                {
                    void SummaryBox(RowDescriptor row, string label, string value, string bg, string fg)
                        => row.RelativeItem().Padding(2).Background(bg)
                              .Border(1).BorderColor("#e5e7eb")
                              .Padding(8).Column(c =>
                              {
                                  c.Item().AlignCenter().Text(label).FontSize(8).FontColor(fg);
                                  c.Item().AlignCenter().Text(value).Bold().FontSize(16).FontColor(fg);
                              });

                    SummaryBox(r, isAr ? "الإجمالي المتوقع" : "Total Expected", loadingOrders.Count.ToString(), "#e8eef5", "#0a2947");
                    SummaryBox(r, isAr ? "مطابقة"           : "Matched",        matched.Count.ToString(),       "#f0fdf4", "#16a34a");
                    SummaryBox(r, isAr ? "غير مسجلة"           : "Missing",         missing.Count.ToString(),       "#fff5f5", "#dc2626");
                });

                col.Item().PaddingTop(8).LineHorizontal(1).LineColor("#0a2947");
            });

            var content = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            content.PaddingTop(4).Column(col =>
            {
                void RenderTable(ColumnDescriptor col, List<LoadingOrder> rows, string sectionTitle, string headerBg)
                {
                    if (!rows.Any()) return;

                    col.Item().PaddingTop(10).PaddingBottom(4)
                        .Text(sectionTitle).Bold().FontSize(10)
                        .FontColor(headerBg);

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(55); // Receipt
                            c.ConstantColumn(45); // Order
                            c.ConstantColumn(55); // Date
                            c.RelativeColumn(2);  // Supplier
                            c.RelativeColumn(2);  // Carrier
                            c.ConstantColumn(55); // Total
                        });

                        t.Header(h =>
                        {
                            foreach (var hdr in headers)
                                h.Cell().Background(headerBg)
                                    .Padding(4).AlignCenter()
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(8);
                        });

                        int n = 0;
                        foreach (var o in rows)
                        {
                            n++;
                            var bg = n % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(o.ReceiptNumber).FontSize(8).Bold();
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(o.OrderNumber).FontSize(8);
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(o.Date.ToString("yyyy-MM-dd")).FontSize(8);
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(o.SupplierName).FontSize(8);
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(o.CrusherName).FontSize(8);
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(o.Items.Sum(i => i.Total).ToString("N2")).FontSize(8);
                        }
                    });
                }

                RenderTable(col, missing, isAr ? "الفواتير المفقودة" : "Missing Invoices", "#dc2626");
                RenderTable(col, matched, isAr ? "الفواتير المطابقة" : "Matched Invoices",  "#16a34a");

            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                x.Span(isAr ? " من " : " of "); x.TotalPages();
            });
        }));

        return File(pdf.GeneratePdf(), "application/pdf",
            $"Reconciliation_{DateTime.Today:yyyy-MM-dd}.pdf");
    }
}
