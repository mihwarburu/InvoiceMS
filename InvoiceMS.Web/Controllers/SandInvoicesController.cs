using System.Security.Claims;
using ClosedXML.Excel;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.CashReceipt;
using InvoiceMS.Application.DTOs.CarrierPayment;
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
public class SandInvoicesController : Controller
{
    private readonly ISandInvoiceService _sandInvoiceService;
    private readonly ICustomerService _customerService;
    private readonly ICarrierService _carrierService;
    private readonly IInvoiceService _invoiceService;
    private readonly ICashReceiptService _receiptService;
    private readonly ICarrierPaymentService _carrierPaymentService;
    private readonly IAuditService _audit;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SandInvoicesController> _logger;
    private readonly AppDbContext _db;

    public SandInvoicesController(
        ISandInvoiceService sandInvoiceService,
        ICustomerService customerService,
        ICarrierService carrierService,
        IInvoiceService invoiceService,
        ICashReceiptService receiptService,
        ICarrierPaymentService carrierPaymentService,
        IAuditService audit,
        IConfiguration config,
        IWebHostEnvironment env,
        ILogger<SandInvoicesController> logger,
        AppDbContext db)
    {
        _sandInvoiceService    = sandInvoiceService;
        _customerService       = customerService;
        _carrierService        = carrierService;
        _invoiceService        = invoiceService;
        _receiptService        = receiptService;
        _carrierPaymentService = carrierPaymentService;
        _audit                 = audit;
        _config                = config;
        _env                   = env;
        _logger                = logger;
        _db                    = db;
    }

    public IActionResult Hub()
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();
        return View();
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

        var invoices   = await _invoiceService.GetAllAsync(filter);
        var total      = await _invoiceService.GetTotalAsync(filter);
        var totalCount = await _invoiceService.CountAsync(new InvoiceMS.Application.DTOs.Invoice.InvoiceFilterDto
        {
            InvoiceType   = InvoiceMS.Domain.Enums.InvoiceType.SandCustomer,
            InvoiceNumber = search,
            DateFrom = from,
            DateTo   = to
        });
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / 15.0));
        page = Math.Clamp(page, 1, totalPages);

        ViewBag.Search     = search;
        ViewBag.From       = from?.ToString("yyyy-MM-dd");
        ViewBag.To         = to?.ToString("yyyy-MM-dd");
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;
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

    public async Task<IActionResult> AccountStatement(
        string entityType = "Customer",
        Guid? entityId = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        bool useAfterTax = true,
        decimal? manualOb = null)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        var customers = await _customerService.GetAllAsync();
        var carriers  = await _carrierService.GetAllAsync();

        ViewBag.Customers   = customers;
        ViewBag.Carriers    = carriers;
        ViewBag.EntityType  = entityType;
        ViewBag.EntityId    = entityId;
        ViewBag.DateFrom    = dateFrom;
        ViewBag.DateTo      = dateTo;
        ViewBag.UseAfterTax = useAfterTax;
        ViewBag.ManualOb    = manualOb;

        if (!entityId.HasValue)
            return View(new List<SandStatementRow>());

        bool isCustomer = entityType == "Customer";
        var invoiceType = isCustomer ? InvoiceType.SandCustomer : InvoiceType.SandCarrier;

        decimal baseOb = 0m;
        if (isCustomer)
        {
            var c = await _customerService.GetByIdAsync(entityId.Value);
            var regularOb       = c?.OpeningBalance ?? 0m;
            var regularInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { CustomerId = entityId, InvoiceType = InvoiceType.Customer });
            var allReceipts     = await _receiptService.GetByCustomerAsync(entityId.Value);
            baseOb = regularOb + regularInvoices.Sum(i => i.TotalAfterTax) - allReceipts.Sum(r => r.Amount);
            ViewBag.EntityName = c?.Name ?? "";
        }
        else
        {
            var c = await _carrierService.GetByIdAsync(entityId.Value);
            var regularOb       = c?.OpeningBalance ?? 0m;
            var regularInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { CarrierId = entityId, InvoiceType = InvoiceType.Carrier });
            var allPayments     = await _carrierPaymentService.GetByCarrierAsync(entityId.Value);
            baseOb = -regularOb + regularInvoices.Sum(i => useAfterTax ? i.TotalAfterTax : i.Total) - allPayments.Sum(p => p.Amount);
            ViewBag.EntityName = c?.Name ?? "";
        }

        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            var preInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                InvoiceType = invoiceType,
                CustomerId  = isCustomer ? entityId : null,
                CarrierId   = !isCustomer ? entityId : null,
                DateTo      = dateFrom.Value.AddDays(-1)
            });
            autoOb = preInvoices.Sum(i => useAfterTax ? i.TotalAfterTax : i.Total);
        }

        decimal effectiveOb = (!isCustomer && manualOb.HasValue) ? manualOb.Value : baseOb + autoOb;
        ViewBag.OpeningBalance          = effectiveOb;
        ViewBag.EffectiveOpeningBalance = effectiveOb;

        var filter = new InvoiceFilterDto
        {
            InvoiceType = invoiceType,
            CustomerId  = isCustomer ? entityId : null,
            CarrierId   = !isCustomer ? entityId : null,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        };
        var invoices = await _invoiceService.GetAllAsync(filter);

        decimal running = effectiveOb;
        var rows = invoices
            .OrderBy(i => i.InvoiceDate)
            .ThenBy(i => i.InvoiceNumber)
            .Select(i =>
            {
                var amt = useAfterTax ? i.TotalAfterTax : i.Total;
                running += amt;
                return new SandStatementRow
                {
                    Date            = i.InvoiceDate,
                    InvoiceNumber   = i.InvoiceNumber,
                    PlateNumber     = i.PlateNumber,
                    DestinationName = i.DestinationName ?? "",
                    Weight          = i.Weight,
                    UnitPrice       = i.UnitPrice,
                    BeforeTax       = i.Total,
                    Tax             = i.Tax,
                    Amount          = amt,
                    Balance         = running,
                    InvoiceId       = i.Id
                };
            }).ToList();

        ViewBag.TotalAmount    = rows.Sum(r => r.Amount);
        ViewBag.ClosingBalance = running;

        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSandOpeningBalance(
        string entityType, Guid entityId, decimal openingBalance,
        string? balanceType, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Invoices.Edit)) return Forbid();
        var signed = Math.Round(balanceType == "Credit" ? -Math.Abs(openingBalance) : Math.Abs(openingBalance), 2);
        if (entityType == "Customer")
            await _customerService.SetOpeningBalanceAsync(entityId, signed);
        else
            await _carrierService.SetOpeningBalanceAsync(entityId, signed);
        return RedirectToAction("AccountStatement", new { entityType, entityId, dateFrom, dateTo });
    }

    public async Task<IActionResult> ExportSandAccountExcel(
        string entityType = "Customer",
        Guid? entityId = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();
        if (!entityId.HasValue) return BadRequest();

        bool isCustomer = entityType == "Customer";
        var invoiceType = isCustomer ? InvoiceType.SandCustomer : InvoiceType.SandCarrier;
        bool isAr       = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        string entityName = "";
        decimal baseOb    = 0m;
        if (isCustomer)
        {
            var c = await _customerService.GetByIdAsync(entityId.Value);
            entityName = c?.Name ?? "";
            var regularOb       = c?.OpeningBalance ?? 0m;
            var regularInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { CustomerId = entityId, InvoiceType = InvoiceType.Customer });
            var allReceipts     = await _receiptService.GetByCustomerAsync(entityId.Value);
            baseOb = regularOb + regularInvoices.Sum(i => i.TotalAfterTax) - allReceipts.Sum(r => r.Amount);
        }
        else
        {
            var c = await _carrierService.GetByIdAsync(entityId.Value);
            entityName = c?.Name ?? "";
            var regularOb       = c?.OpeningBalance ?? 0m;
            var regularInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { CarrierId = entityId, InvoiceType = InvoiceType.Carrier });
            var allPayments     = await _carrierPaymentService.GetByCarrierAsync(entityId.Value);
            baseOb = -regularOb + regularInvoices.Sum(i => i.TotalAfterTax) - allPayments.Sum(p => p.Amount);
        }

        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            var preInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                InvoiceType = invoiceType,
                CustomerId  = isCustomer ? entityId : null,
                CarrierId   = !isCustomer ? entityId : null,
                DateTo      = dateFrom.Value.AddDays(-1)
            });
            autoOb = preInvoices.Sum(i => i.TotalAfterTax);
        }
        decimal effectiveOb = baseOb + autoOb;

        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            InvoiceType = invoiceType,
            CustomerId  = isCustomer ? entityId : null,
            CarrierId   = !isCustomer ? entityId : null,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        decimal running = effectiveOb;
        var rows = invoices
            .OrderBy(i => i.InvoiceDate).ThenBy(i => i.InvoiceNumber)
            .Select(i =>
            {
                running += i.TotalAfterTax;
                return new SandStatementRow
                {
                    Date            = i.InvoiceDate,
                    InvoiceNumber   = i.InvoiceNumber,
                    PlateNumber     = i.PlateNumber,
                    DestinationName = i.DestinationName ?? "",
                    Weight          = i.Weight,
                    UnitPrice       = i.UnitPrice,
                    BeforeTax       = i.Total,
                    Tax             = i.Tax,
                    Amount          = i.TotalAfterTax,
                    Balance         = running
                };
            }).ToList();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(L("Sand Statement", "كشف رمل"));
        if (isAr) ws.RightToLeft = true;

        // Header info
        ws.Cell(1, 1).Value = entityName;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        if (dateFrom.HasValue || dateTo.HasValue)
        {
            ws.Cell(2, 1).Value = $"{L("From", "من")}: {dateFrom:yyyy-MM-dd}  {L("To", "إلى")}: {dateTo:yyyy-MM-dd}";
            ws.Cell(2, 1).Style.Font.Italic = true;
        }
        ws.Cell(3, 1).Value = $"{L("Opening Balance", "رصيد الافتتاح")}: {effectiveOb:N2}";
        ws.Cell(3, 1).Style.Font.Bold = true;
        ws.Range(1, 1, 3, 10).Style.Fill.BackgroundColor = XLColor.FromHtml("#eff6ff");

        // Table header
        int r = 5;
        string[] headers = isAr
            ? new[] { "#", "التاريخ", "رقم الفاتورة", "اللوحة", "الوجهة", "الوزن", "السعر", "قبل الضريبة", "الضريبة", "الإجمالي", "الرصيد" }
            : new[] { "#", "Date", "Invoice #", "Plate", "Destination", "Weight", "Unit Price", "Before Tax", "Tax", "Total", "Balance" };
        for (int c = 0; c < headers.Length; c++) ws.Cell(r, c + 1).Value = headers[c];
        ws.Row(r).Style.Font.Bold = true;
        ws.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#0a2947");
        ws.Row(r).Style.Font.FontColor = XLColor.White;
        r++;

        int n = 1;
        foreach (var row in rows)
        {
            ws.Cell(r, 1).Value  = n++;
            ws.Cell(r, 2).Value  = row.Date.ToString("yyyy-MM-dd");
            ws.Cell(r, 3).Value  = row.InvoiceNumber;
            ws.Cell(r, 4).Value  = row.PlateNumber;
            ws.Cell(r, 5).Value  = row.DestinationName;
            ws.Cell(r, 6).Value  = row.Weight;
            ws.Cell(r, 7).Value  = row.UnitPrice;
            ws.Cell(r, 8).Value  = row.BeforeTax;
            ws.Cell(r, 9).Value  = row.Tax;
            ws.Cell(r, 10).Value = row.Amount;
            ws.Cell(r, 11).Value = row.Balance;
            if (r % 2 == 0)
                ws.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#f4f6f9");
            r++;
        }

        // Totals row
        ws.Cell(r, 1).Value  = L("Total", "الإجمالي");
        ws.Cell(r, 10).Value = rows.Sum(x => x.Amount);
        ws.Cell(r, 11).Value = running;
        ws.Row(r).Style.Font.Bold = true;
        ws.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");

        // Closing balance
        r += 2;
        ws.Cell(r, 1).Value = L("Closing Balance", "الرصيد الختامي");
        ws.Cell(r, 2).Value = running;
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Cell(r, 2).Style.Font.Bold = true;
        ws.Cell(r, 2).Style.Fill.BackgroundColor = running >= 0 ? XLColor.FromHtml("#dcfce7") : XLColor.FromHtml("#fee2e2");

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var safeName = string.Concat(entityName.Split(System.IO.Path.GetInvalidFileNameChars()));
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SandStatement_{safeName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportSandAccountPdf(
        string entityType = "Customer",
        Guid? entityId = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();
        QuestPDF.Settings.License = LicenseType.Community;

        bool isCustomer = entityType == "Customer";
        var invoiceType = isCustomer ? InvoiceType.SandCustomer : InvoiceType.SandCarrier;
        bool isAr       = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        string entityName = "";
        decimal baseOb    = 0m;
        if (isCustomer)
        {
            var c = await _customerService.GetByIdAsync(entityId!.Value);
            entityName = c?.Name ?? "";
            var regularOb       = c?.OpeningBalance ?? 0m;
            var regularInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { CustomerId = entityId, InvoiceType = InvoiceType.Customer });
            var allReceipts     = await _receiptService.GetByCustomerAsync(entityId!.Value);
            baseOb = regularOb + regularInvoices.Sum(i => i.TotalAfterTax) - allReceipts.Sum(r => r.Amount);
        }
        else
        {
            var c = await _carrierService.GetByIdAsync(entityId!.Value);
            entityName = c?.Name ?? "";
            var regularOb       = c?.OpeningBalance ?? 0m;
            var regularInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { CarrierId = entityId, InvoiceType = InvoiceType.Carrier });
            var allPayments     = await _carrierPaymentService.GetByCarrierAsync(entityId!.Value);
            baseOb = -regularOb + regularInvoices.Sum(i => i.TotalAfterTax) - allPayments.Sum(p => p.Amount);
        }

        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            var preInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                InvoiceType = invoiceType,
                CustomerId  = isCustomer ? entityId : null,
                CarrierId   = !isCustomer ? entityId : null,
                DateTo      = dateFrom.Value.AddDays(-1)
            });
            autoOb = preInvoices.Sum(i => i.TotalAfterTax);
        }
        decimal effectiveOb = baseOb + autoOb;

        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            InvoiceType = invoiceType,
            CustomerId  = isCustomer ? entityId : null,
            CarrierId   = !isCustomer ? entityId : null,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        decimal running = effectiveOb;
        var rows = invoices
            .OrderBy(i => i.InvoiceDate).ThenBy(i => i.InvoiceNumber)
            .Select(i => { running += i.TotalAfterTax; return new SandStatementRow { Date = i.InvoiceDate, InvoiceNumber = i.InvoiceNumber, PlateNumber = i.PlateNumber, DestinationName = i.DestinationName ?? "", Weight = i.Weight, UnitPrice = i.UnitPrice, BeforeTax = i.Total, Tax = i.Tax, Amount = i.TotalAfterTax, Balance = running }; })
            .ToList();

        string coName   = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        string coTax    = _config["CompanyInfo:TaxNumber"] ?? "";
        string logoPath = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");
        string entityLabel = isAr ? (isCustomer ? "العميل" : "الناقل") : (isCustomer ? "Client" : "Carrier");
        string title    = isAr ? "كشف حساب رمل" : "Sand Account Statement";
        const string navy = "#0A2947";
        const float fz    = 8f;

        string[] hdrs = isAr
            ? new[] { "التاريخ", "رقم الفاتورة", "اللوحة", "الوجهة", "الوزن", "السعر", "قبل الضريبة", "الضريبة", "الإجمالي", "الرصيد" }
            : new[] { "Date", "Invoice #", "Plate", "Destination", "Weight", "Unit Price", "Before Tax", "Tax", "Total", "Balance" };

        var bytes = Document.Create(dc => dc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(20);
            page.DefaultTextStyle(s => s.FontSize(fz).FontFamily("Amiri"));

            page.Header().Column(hc =>
            {
                hc.Item().Row(hr =>
                {
                    if (System.IO.File.Exists(logoPath)) hr.ConstantItem(50).Image(logoPath).FitWidth();
                    else hr.ConstantItem(50);
                    hr.RelativeItem().PaddingLeft(8).Column(cc =>
                    {
                        cc.Item().Text(coName).Bold().FontSize(12).FontColor(navy).FontFamily("Amiri");
                        if (!string.IsNullOrEmpty(coTax))
                            cc.Item().Text((isAr ? "الرقم الضريبي: " : "Tax #: ") + coTax).FontSize(7);
                    });
                    hr.RelativeItem().AlignRight().Column(cc =>
                    {
                        cc.Item().AlignRight().Text(title).Bold().FontSize(12).FontColor(navy).FontFamily("Amiri");
                        cc.Item().AlignRight().Text($"{entityLabel}: {entityName}").FontSize(9).FontFamily("Amiri");
                        if (dateFrom.HasValue || dateTo.HasValue)
                            cc.Item().AlignRight().Text($"{dateFrom:yyyy-MM-dd} → {dateTo:yyyy-MM-dd}").FontSize(7);
                    });
                });
                hc.Item().PaddingTop(4).LineHorizontal(1.5f).LineColor(navy);
            });

            var content = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            content.PaddingTop(8).Column(col =>
            {
                col.Item().Text($"{(isAr ? "رصيد الافتتاح" : "Opening Balance")}: {effectiveOb:N2}")
                    .FontSize(9).Bold().FontFamily("Amiri");

                col.Item().PaddingTop(6).Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(1.5f); c.RelativeColumn(2f); c.RelativeColumn(1.5f);
                        c.RelativeColumn(2f);   c.RelativeColumn(1.2f); c.RelativeColumn(1.2f);
                        c.RelativeColumn(1.5f); c.RelativeColumn(1.2f); c.RelativeColumn(1.5f); c.RelativeColumn(1.5f);
                    });

                    t.Header(h =>
                    {
                        foreach (var hdr in hdrs)
                            h.Cell().Background(navy).Padding(4).AlignCenter()
                                .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz - 0.5f).FontFamily("Amiri");
                    });

                    int rn = 0;
                    foreach (var r in rows)
                    {
                        rn++;
                        var bg = rn % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                        t.Cell().Background(bg).Padding(3).AlignCenter().Text(r.Date.ToString("yyyy-MM-dd")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignCenter().Text(r.InvoiceNumber).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignCenter().Text(r.PlateNumber).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignCenter().Text(r.DestinationName).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignRight().Text(r.Weight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignRight().Text(r.UnitPrice.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignRight().Text(r.BeforeTax.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignRight().Text(r.Tax.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignRight().Text(r.Amount.ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(3).AlignRight().Text(r.Balance.ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri").FontColor(r.Balance >= 0 ? "#16a34a" : "#dc2626");
                    }

                    // Total row
                    var tot = rows.Sum(r => r.Amount);
                    t.Cell().ColumnSpan(8).Background("#fef9c3").Padding(3)
                        .AlignRight().Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background("#fef9c3").Padding(3).AlignRight()
                        .Text(tot.ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background("#fef9c3").Padding(3).AlignRight()
                        .Text(running.ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                });

                col.Item().PaddingTop(10).Row(r =>
                {
                    r.RelativeItem();
                    r.ConstantItem(200).Background(running >= 0 ? "#dcfce7" : "#fee2e2").Padding(8).Column(c =>
                    {
                        c.Item().Text(isAr ? "الرصيد الختامي" : "Closing Balance")
                            .Bold().FontSize(9).FontFamily("Amiri");
                        c.Item().Text(running.ToString("N2")).Bold().FontSize(14)
                            .FontColor(running >= 0 ? "#16a34a" : "#dc2626").FontFamily("Amiri");
                    });
                });
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                x.Span(isAr ? " من " : " of "); x.TotalPages();
            });
        })).GeneratePdf();

        var safeName = string.Concat(entityName.Split(System.IO.Path.GetInvalidFileNameChars()));
        return File(bytes, "application/pdf", $"SandStatement_{safeName}_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    // ── Sand Customer Cash Receipts ──────────────────────────────────────────

    public async Task<IActionResult> SandCustomerReceipts(Guid? customerId = null)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers       = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.NewReceipt      = new CreateCashReceiptDto { Date = DateTime.Today };

        if (!customerId.HasValue)
        {
            ViewBag.TotalPaid   = 0m;
            return View(new List<CashReceiptDto>());
        }

        var selectedCustomer = await _customerService.GetByIdAsync(customerId.Value);
        ViewBag.SelectedCustomer = selectedCustomer;

        var list      = await _receiptService.GetByCustomerAsync(customerId.Value);
        ViewBag.TotalPaid = list.Sum(r => r.Amount);
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSandCustomerReceipt(CreateCashReceiptDto dto)
    {
        if (!User.HasPermission(Permissions.Invoices.Add)) return Forbid();

        if (!ModelState.IsValid)
            return RedirectToAction("SandCustomerReceipts", new { customerId = dto.CustomerId });

        await _receiptService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "SandCashReceipt", dto.CustomerId.ToString(), "");

        TempData["Success"] = "تم حفظ سند القبض بنجاح.";
        return RedirectToAction("SandCustomerReceipts", new { customerId = dto.CustomerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSandCustomerReceipt(Guid id, Guid? customerId)
    {
        if (!User.HasPermission(Permissions.Invoices.Edit)) return Forbid();

        await _receiptService.DeleteAsync(id);
        return RedirectToAction("SandCustomerReceipts", new { customerId });
    }

    // ── Sand Carrier Payments ─────────────────────────────────────────────────

    public async Task<IActionResult> SandCarrierPayments(Guid? carrierId = null)
    {
        if (!User.HasPermission(Permissions.Invoices.View)) return Forbid();

        var carriers = await _carrierService.GetAllAsync();
        ViewBag.Carriers          = carriers;
        ViewBag.SelectedCarrierId = carrierId;
        ViewBag.NewPayment        = new CreateCarrierPaymentDto { Date = DateTime.Today };

        if (!carrierId.HasValue)
        {
            ViewBag.TotalPaid = 0m;
            return View(new List<CarrierPaymentDto>());
        }

        var selectedCarrier = await _carrierService.GetByIdAsync(carrierId.Value);
        ViewBag.SelectedCarrier = selectedCarrier;

        var list      = await _carrierPaymentService.GetByCarrierAsync(carrierId.Value);
        ViewBag.TotalPaid = list.Sum(p => p.Amount);
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSandCarrierPayment(CreateCarrierPaymentDto dto)
    {
        if (!User.HasPermission(Permissions.Invoices.Add)) return Forbid();

        if (!ModelState.IsValid)
            return RedirectToAction("SandCarrierPayments", new { carrierId = dto.CarrierId });

        await _carrierPaymentService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "SandCarrierPayment", dto.CarrierId.ToString(), "");

        TempData["Success"] = "تم حفظ سند الصرف بنجاح.";
        return RedirectToAction("SandCarrierPayments", new { carrierId = dto.CarrierId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSandCarrierPayment(Guid id, Guid? carrierId)
    {
        if (!User.HasPermission(Permissions.Invoices.Edit)) return Forbid();

        await _carrierPaymentService.DeleteAsync(id);
        return RedirectToAction("SandCarrierPayments", new { carrierId });
    }

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Customers = new SelectList(
            await _customerService.GetAllAsync(), "Id", "Name");
        ViewBag.Carriers = new SelectList(
            await _carrierService.GetAllAsync(), "Id", "Name");
        ViewBag.SandDestinations = new SelectList(
            await _db.SandDestinations.OrderBy(d => d.Name).ToListAsync(), "Id", "Name");
    }
}

public class SandStatementRow
{
    public DateTime Date            { get; set; }
    public string InvoiceNumber     { get; set; } = string.Empty;
    public string PlateNumber       { get; set; } = string.Empty;
    public string DestinationName   { get; set; } = string.Empty;
    public decimal Weight           { get; set; }
    public decimal UnitPrice        { get; set; }
    public decimal BeforeTax        { get; set; }
    public decimal Tax              { get; set; }
    public decimal Amount           { get; set; }
    public decimal Balance          { get; set; }
    public Guid InvoiceId           { get; set; }
}
