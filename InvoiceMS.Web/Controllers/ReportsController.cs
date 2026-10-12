using ClosedXML.Excel;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.Reports;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Infrastructure.Data;
using InvoiceMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IReportService _reportService;
    private readonly ICustomerService _customerService;
    private readonly IVendorService _vendorService;
    private readonly ICarrierService _carrierService;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private readonly AppDbContext _db;

    public ReportsController(
        IReportService reportService,
        ICustomerService customerService,
        IVendorService vendorService,
        ICarrierService carrierService,
        IWebHostEnvironment env,
        IConfiguration config,
        AppDbContext db)
    {
        _reportService = reportService;
        _customerService = customerService;
        _vendorService = vendorService;
        _carrierService = carrierService;
        _env = env;
        _config = config;
        _db = db;
    }

    private async Task PopulateMaterialReportDropdownsAsync()
    {
        var customers = await _customerService.GetAllAsync();
        var vendors = await _vendorService.GetAllAsync();
        var carriers = await _carrierService.GetAllAsync();

        ViewBag.Customers = customers
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
        ViewBag.Vendors = vendors
            .Select(v => new SelectListItem(v.Name, v.Id.ToString())).ToList();
        ViewBag.Carriers = carriers
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
        var _matIsAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        ViewBag.MaterialTypes = new List<SelectListItem>
        {
            new("3/4",                       "ThreeFourths"),
            new("3/8",                       "ThreeEighths"),
            new("3/16",                      "ThreeSixteenths"),
            new(_matIsAr ? "رمل" : "Sand",  "Sand"),
        };
    }

    public IActionResult Hub()
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        return View();
    }

    public async Task<IActionResult> Index(ReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        var result = await _reportService.GetReportAsync(filter);
        return View(result);
    }

    public async Task<IActionResult> ExportExcel(ReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        var result = await _reportService.GetReportAsync(filter);
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        string L(string en, string ar) => isAr ? ar : en;

        using var workbook = new XLWorkbook();

        // Sheet 1 — Pending
        var ws1 = workbook.Worksheets.Add(L("Awaiting Original", "في انتظار الأصل"));
        if (isAr) ws1.RightToLeft = true;
        ws1.Cell(1, 1).Value = L("Invoice #", "رقم الفاتورة");
        ws1.Cell(1, 2).Value = L("Date", "التاريخ");
        ws1.Cell(1, 3).Value = L("Vendor", "المورد");
        ws1.Cell(1, 4).Value = L("Carrier", "الناقل");
        ws1.Cell(1, 5).Value = L("Customer", "العميل");
        ws1.Cell(1, 6).Value = L("Amount", "المبلغ");
        ws1.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var inv in result.PendingInvoices)
        {
            ws1.Cell(row, 1).Value = inv.InvoiceNumber;
            ws1.Cell(row, 2).Value = inv.InvoiceDate.ToString("yyyy-MM-dd");
            ws1.Cell(row, 3).Value = inv.VendorName;
            ws1.Cell(row, 4).Value = inv.CarrierName;
            ws1.Cell(row, 5).Value = inv.CustomerName;
            ws1.Cell(row, 6).Value = inv.Total;
            row++;
        }
        ws1.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws1.Cell(row, 6).Value = result.PendingInvoices.Sum(i => i.Total);
        ws1.Row(row).Style.Font.Bold = true;
        ws1.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws1.Columns().AdjustToContents();

        // Sheet 2 — Matched
        var ws2 = workbook.Worksheets.Add(L("Matched", "مطابق"));
        if (isAr) ws2.RightToLeft = true;
        ws2.Cell(1, 1).Value = L("Invoice #", "رقم الفاتورة");
        ws2.Cell(1, 2).Value = L("Date", "التاريخ");
        ws2.Cell(1, 3).Value = L("Vendor", "المورد");
        ws2.Cell(1, 4).Value = L("Carrier", "الناقل");
        ws2.Cell(1, 5).Value = L("Customer", "العميل");
        ws2.Cell(1, 6).Value = L("Amount", "المبلغ");
        ws2.Row(1).Style.Font.Bold = true;

        row = 2;
        foreach (var inv in result.MatchedInvoices)
        {
            ws2.Cell(row, 1).Value = inv.InvoiceNumber;
            ws2.Cell(row, 2).Value = inv.InvoiceDate.ToString("yyyy-MM-dd");
            ws2.Cell(row, 3).Value = inv.VendorName;
            ws2.Cell(row, 4).Value = inv.CarrierName;
            ws2.Cell(row, 5).Value = inv.CustomerName;
            ws2.Cell(row, 6).Value = inv.Total;
            row++;
        }
        ws2.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws2.Cell(row, 6).Value = result.MatchedInvoices.Sum(i => i.Total);
        ws2.Row(row).Style.Font.Bold = true;
        ws2.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws2.Columns().AdjustToContents();

        // Sheet 3 — By Vendor
        var ws3 = workbook.Worksheets.Add(L("By Vendor", "حسب المورد"));
        if (isAr) ws3.RightToLeft = true;
        ws3.Cell(1, 1).Value = L("Vendor", "المورد");
        ws3.Cell(1, 2).Value = L("Count", "العدد");
        ws3.Cell(1, 3).Value = L("Total Amount", "إجمالي المبلغ");
        ws3.Row(1).Style.Font.Bold = true;
        row = 2;
        foreach (var v in result.ByVendor)
        {
            ws3.Cell(row, 1).Value = v.Name;
            ws3.Cell(row, 2).Value = v.InvoiceCount;
            ws3.Cell(row, 3).Value = v.TotalAmount;
            row++;
        }
        ws3.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws3.Cell(row, 2).Value = result.ByVendor.Sum(v => v.InvoiceCount);
        ws3.Cell(row, 3).Value = result.ByVendor.Sum(v => v.TotalAmount);
        ws3.Row(row).Style.Font.Bold = true;
        ws3.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws3.Columns().AdjustToContents();

        // Sheet 4 — By Carrier
        var ws4 = workbook.Worksheets.Add(L("By Carrier", "حسب الناقل"));
        if (isAr) ws4.RightToLeft = true;
        ws4.Cell(1, 1).Value = L("Carrier", "الناقل");
        ws4.Cell(1, 2).Value = L("Count", "العدد");
        ws4.Cell(1, 3).Value = L("Total Amount", "إجمالي المبلغ");
        ws4.Row(1).Style.Font.Bold = true;
        row = 2;
        foreach (var c in result.ByCarrier)
        {
            ws4.Cell(row, 1).Value = c.Name;
            ws4.Cell(row, 2).Value = c.InvoiceCount;
            ws4.Cell(row, 3).Value = c.TotalAmount;
            row++;
        }
        ws4.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws4.Cell(row, 2).Value = result.ByCarrier.Sum(c => c.InvoiceCount);
        ws4.Cell(row, 3).Value = result.ByCarrier.Sum(c => c.TotalAmount);
        ws4.Row(row).Style.Font.Bold = true;
        ws4.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws4.Columns().AdjustToContents();

        // Sheet 5 — By Customer
        var ws5 = workbook.Worksheets.Add(L("By Customer", "حسب العميل"));
        if (isAr) ws5.RightToLeft = true;
        ws5.Cell(1, 1).Value = L("Customer", "العميل");
        ws5.Cell(1, 2).Value = L("Count", "العدد");
        ws5.Cell(1, 3).Value = L("Total Amount", "إجمالي المبلغ");
        ws5.Row(1).Style.Font.Bold = true;
        row = 2;
        foreach (var c in result.ByCustomer)
        {
            ws5.Cell(row, 1).Value = c.Name;
            ws5.Cell(row, 2).Value = c.InvoiceCount;
            ws5.Cell(row, 3).Value = c.TotalAmount;
            row++;
        }
        ws5.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws5.Cell(row, 2).Value = result.ByCustomer.Sum(c => c.InvoiceCount);
        ws5.Cell(row, 3).Value = result.ByCustomer.Sum(c => c.TotalAmount);
        ws5.Row(row).Style.Font.Bold = true;
        ws5.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws5.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"InvoiceReport_{DateTime.Today:yyyy-MM-dd}.xlsx";
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }
    public async Task<IActionResult> EntityReport(EntityReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        await PopulateMaterialReportDropdownsAsync();
        var result = await _reportService.GetEntityReportAsync(filter);
        return View(result);
    }

    public async Task<IActionResult> ExportEntityExcel(EntityReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        var result = await _reportService.GetEntityReportAsync(filter);
        var isAr   = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        string L(string en, string ar) => isAr ? ar : en;

        var entityTypeLabel = filter.EntityType?.ToString() switch
        {
            "Customer" => L("Customer", "العميل"),
            "Vendor"   => L("Vendor",   "المورد"),
            "Carrier"  => L("Carrier",  "الناقل"),
            _          => L("Entity",   "الكيان"),
        };

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(entityTypeLabel);
        if (isAr) ws.RightToLeft = true;

        ws.Range(1, 1, 1, 6).Merge();
        ws.Cell(1, 1).Value = $"{entityTypeLabel}: {result.EntityName}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        ws.Cell(2, 1).Value = $"{L("Period", "الفترة")}: {result.DateFrom:yyyy-MM-dd} → {result.DateTo:yyyy-MM-dd}";
        ws.Cell(2, 1).Style.Font.FontSize = 9;
        ws.Cell(2, 1).Style.Font.Italic   = true;

        var headers = new[]
        {
            L("Material Type",    "نوع المادة"),
            L("Invoice Count",    "عدد الفواتير"),
            L("Weight",           "الوزن"),
            L("Total Before Tax", "قبل الضريبة"),
            L("Tax",              "الضريبة"),
            L("Total After Tax",  "بعد الضريبة"),
        };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(4, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0f172a");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = i >= 1
                ? XLAlignmentHorizontalValues.Right
                : XLAlignmentHorizontalValues.Left;
        }

        int row = 5;
        foreach (var r in result.Rows)
        {
            ws.Cell(row, 1).Value = r.MaterialLabel;
            ws.Cell(row, 2).Value = r.InvoiceCount;
            ws.Cell(row, 3).Value = r.Weight;
            ws.Cell(row, 4).Value = r.Total;
            ws.Cell(row, 5).Value = r.Tax;
            ws.Cell(row, 6).Value = r.TotalAfterTax;
            if (row % 2 == 0) ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8fafc");
            row++;
        }

        var totRow = row;
        ws.Cell(totRow, 1).Value = L("Total", "الإجمالي");
        ws.Cell(totRow, 2).Value = result.TotalInvoices;
        ws.Cell(totRow, 3).Value = result.TotalWeight;
        ws.Cell(totRow, 4).Value = result.TotalBeforeTax;
        ws.Cell(totRow, 5).Value = result.TotalTax;
        ws.Cell(totRow, 6).Value = result.TotalAfterTax;
        ws.Row(totRow).Style.Font.Bold = true;
        ws.Row(totRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var safeName = string.Concat(result.EntityName.Split(System.IO.Path.GetInvalidFileNameChars()));
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"EntityReport_{safeName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportEntityPdf(EntityReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        QuestPDF.Settings.License = LicenseType.Community;

        var result = await _reportService.GetEntityReportAsync(filter);
        var isAr   = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        string L(string en, string ar) => isAr ? ar : en;

        var entityTypeLabel = filter.EntityType?.ToString() switch
        {
            "Customer" => L("Customer", "العميل"),
            "Vendor"   => L("Vendor",   "المورد"),
            "Carrier"  => L("Carrier",  "الناقل"),
            _          => L("Entity",   "الكيان"),
        };

        var colHeaders = new[]
        {
            L("Material Type",    "نوع المادة"),
            L("Invoice Count",    "عدد الفواتير"),
            L("Weight",           "الوزن"),
            L("Before Tax",       "قبل الضريبة"),
            L("Tax",              "الضريبة"),
            L("Total After Tax",  "بعد الضريبة"),
        };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(s => s.FontFamily("Amiri"));

            page.Header().Column(col =>
            {
                col.Item().AlignCenter().Text($"{entityTypeLabel}: {result.EntityName}")
                    .FontSize(16).Bold();
                col.Item().AlignCenter().Text(
                    $"{L("Period", "الفترة")}: {result.DateFrom:yyyy-MM-dd} → {result.DateTo:yyyy-MM-dd}")
                    .FontSize(10).FontColor(Colors.Grey.Medium);
                col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
            });

            var content = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            content.PaddingTop(10).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn(1);
                    c.RelativeColumn(2);
                    c.RelativeColumn(2);
                    c.RelativeColumn(2);
                    c.RelativeColumn(2);
                });

                table.Header(h =>
                {
                    foreach (var t in colHeaders)
                        h.Cell().Background(Colors.BlueGrey.Darken3).Padding(5)
                            .AlignCenter().Text(t).FontColor(Colors.White).Bold().FontSize(9);
                });

                int num = 0;
                foreach (var r in result.Rows)
                {
                    num++;
                    var bg = num % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                    table.Cell().Background(bg).Padding(4).Text(r.MaterialLabel).FontSize(9);
                    table.Cell().Background(bg).Padding(4).AlignCenter().Text(r.InvoiceCount.ToString()).FontSize(9);
                    table.Cell().Background(bg).Padding(4).AlignRight().Text(r.Weight.ToString("N3")).FontSize(9);
                    table.Cell().Background(bg).Padding(4).AlignRight().Text(r.Total.ToString("N2")).FontSize(9);
                    table.Cell().Background(bg).Padding(4).AlignRight().Text(r.Tax.ToString("N2")).FontSize(9);
                    table.Cell().Background(bg).Padding(4).AlignRight().Text(r.TotalAfterTax.ToString("N2")).FontSize(9).Bold();
                }

                table.Cell().Background(Colors.Yellow.Lighten3).Padding(4)
                    .Text(L("Total", "الإجمالي")).Bold().FontSize(9);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(4)
                    .AlignCenter().Text(result.TotalInvoices.ToString()).Bold().FontSize(9);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(4)
                    .AlignRight().Text(result.TotalWeight.ToString("N3")).Bold().FontSize(9);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(4)
                    .AlignRight().Text(result.TotalBeforeTax.ToString("N2")).Bold().FontSize(9);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(4)
                    .AlignRight().Text(result.TotalTax.ToString("N2")).Bold().FontSize(9);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(4)
                    .AlignRight().Text(result.TotalAfterTax.ToString("N2")).Bold().FontSize(9);
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(L("Page ", "صفحة ")); x.CurrentPageNumber();
                x.Span(L(" of ", " من ")); x.TotalPages();
            });
        }));

        var bytes = pdf.GeneratePdf();
        var safeName = string.Concat(result.EntityName.Split(System.IO.Path.GetInvalidFileNameChars()));
        return File(bytes, "application/pdf", $"EntityReport_{safeName}_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> MaterialReport(MaterialReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        if (!filter.Year.HasValue && !filter.Month.HasValue && !filter.DateFrom.HasValue)
        {
            filter.Year = DateTime.Today.Year;
            filter.Month = DateTime.Today.Month;
        }
        await PopulateMaterialReportDropdownsAsync();
        var result = await _reportService.GetMaterialReportAsync(filter);
        return View(result);
    }

    public async Task<IActionResult> ExportMaterialExcel(MaterialReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        if (!filter.Year.HasValue && !filter.Month.HasValue && !filter.DateFrom.HasValue)
        {
            filter.Year = DateTime.Today.Year;
            filter.Month = DateTime.Today.Month;
        }
        var result = await _reportService.GetMaterialReportAsync(filter);
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");

        using var workbook = new XLWorkbook();

        AddMaterialSheet(workbook, isAr ? "حسب العميل" : "By Customer", result.ByCustomer, isAr);
        AddMaterialSheet(workbook, isAr ? "حسب المورد" : "By Vendor",   result.ByVendor,   isAr);
        AddMaterialSheet(workbook, isAr ? "حسب الناقل" : "By Carrier",  result.ByCarrier,  isAr);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"MaterialReport_{result.DateFrom:yyyy-MM-dd}_to_{result.DateTo:yyyy-MM-dd}.xlsx";
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private static void AddMaterialSheet(XLWorkbook workbook, string sheetName,
        List<InvoiceMS.Application.DTOs.Reports.MaterialReportRowDto> rows, bool isAr = false)
    {
        string L(string en, string ar) => isAr ? ar : en;

        var ws = workbook.Worksheets.Add(sheetName);
        if (isAr) ws.RightToLeft = true;
        ws.Cell(1,  1).Value = L("Name",          "الاسم");
        ws.Cell(1,  2).Value = L("3/4 Count",     "عدد 3/4");
        ws.Cell(1,  3).Value = L("3/4 Weight",    "وزن 3/4");
        ws.Cell(1,  4).Value = L("3/4 Total",     "إجمالي 3/4");
        ws.Cell(1,  5).Value = L("3/8 Count",     "عدد 3/8");
        ws.Cell(1,  6).Value = L("3/8 Weight",    "وزن 3/8");
        ws.Cell(1,  7).Value = L("3/8 Total",     "إجمالي 3/8");
        ws.Cell(1,  8).Value = L("3/16 Count",    "عدد 3/16");
        ws.Cell(1,  9).Value = L("3/16 Weight",   "وزن 3/16");
        ws.Cell(1, 10).Value = L("3/16 Total",    "إجمالي 3/16");
        ws.Cell(1, 11).Value = L("Sand Count",    "عدد الرمل");
        ws.Cell(1, 12).Value = L("Sand Weight",   "وزن الرمل");
        ws.Cell(1, 13).Value = L("Sand Total",    "إجمالي الرمل");
        ws.Cell(1, 14).Value = L("Total Count",   "إجمالي العدد");
        ws.Cell(1, 15).Value = L("Total Amount",  "إجمالي المبلغ");
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var r in rows)
        {
            ws.Cell(row,  1).Value = r.EntityName;
            ws.Cell(row,  2).Value = r.ThreeFourthsCount;
            ws.Cell(row,  3).Value = r.ThreeFourthsWeight;
            ws.Cell(row,  4).Value = r.ThreeFourthsTotal;
            ws.Cell(row,  5).Value = r.ThreeEighthsCount;
            ws.Cell(row,  6).Value = r.ThreeEighthsWeight;
            ws.Cell(row,  7).Value = r.ThreeEighthsTotal;
            ws.Cell(row,  8).Value = r.ThreeSixteenthsCount;
            ws.Cell(row,  9).Value = r.ThreeSixteenthsWeight;
            ws.Cell(row, 10).Value = r.ThreeSixteenthsTotal;
            ws.Cell(row, 11).Value = r.SandCount;
            ws.Cell(row, 12).Value = r.SandWeight;
            ws.Cell(row, 13).Value = r.SandTotal;
            ws.Cell(row, 14).Value = r.TotalCount;
            ws.Cell(row, 15).Value = r.TotalAmount;
            row++;
        }
        ws.Cell(row,  1).Value = L("Total", "الإجمالي");
        ws.Cell(row,  2).Value = rows.Sum(r => r.ThreeFourthsCount);
        ws.Cell(row,  3).Value = rows.Sum(r => r.ThreeFourthsWeight);
        ws.Cell(row,  4).Value = rows.Sum(r => r.ThreeFourthsTotal);
        ws.Cell(row,  5).Value = rows.Sum(r => r.ThreeEighthsCount);
        ws.Cell(row,  6).Value = rows.Sum(r => r.ThreeEighthsWeight);
        ws.Cell(row,  7).Value = rows.Sum(r => r.ThreeEighthsTotal);
        ws.Cell(row,  8).Value = rows.Sum(r => r.ThreeSixteenthsCount);
        ws.Cell(row,  9).Value = rows.Sum(r => r.ThreeSixteenthsWeight);
        ws.Cell(row, 10).Value = rows.Sum(r => r.ThreeSixteenthsTotal);
        ws.Cell(row, 11).Value = rows.Sum(r => r.SandCount);
        ws.Cell(row, 12).Value = rows.Sum(r => r.SandWeight);
        ws.Cell(row, 13).Value = rows.Sum(r => r.SandTotal);
        ws.Cell(row, 14).Value = rows.Sum(r => r.TotalCount);
        ws.Cell(row, 15).Value = rows.Sum(r => r.TotalAmount);
        ws.Row(row).Style.Font.Bold = true;
        ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();
    }

    public async Task<IActionResult> ExportMaterialPdf(MaterialReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        // ignore MaterialType filter so ALL types appear in every section
        filter.MaterialType = null;
        if (!filter.Year.HasValue && !filter.Month.HasValue && !filter.DateFrom.HasValue)
        {
            filter.Year  = DateTime.Today.Year;
            filter.Month = DateTime.Today.Month;
        }

        var result      = await _reportService.GetMaterialReportAsync(filter);
        var customerRows = result.ByCustomer;
        var vendorRows   = result.ByVendor;
        var carrierRows  = result.ByCarrier;

        QuestPDF.Settings.License = LicenseType.Community;
        bool isAr       = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string dateLabel = $"{result.DateFrom:yyyy-MM-dd}  →  {result.DateTo:yyyy-MM-dd}";
        string logoPath  = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");
        string coName    = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        string coTax     = _config["CompanyInfo:TaxNumber"] ?? "";
        const string navy   = "#0A2947";
        const string totBg  = "#fef9c3";
        const float  fz     = 6.5f;

        // 15 column headers (including Sand)
        string[] hdrs = isAr
            ? new[]{ "الاسم","عدد 3/4","وزن 3/4","إجمالي 3/4","عدد 3/8","وزن 3/8","إجمالي 3/8","عدد 3/16","وزن 3/16","إجمالي 3/16","عدد رمل","وزن رمل","إجمالي رمل","إجمالي عدد","إجمالي مبلغ" }
            : new[]{ "Name","3/4 Cnt","3/4 Wt","3/4 Total","3/8 Cnt","3/8 Wt","3/8 Total","3/16 Cnt","3/16 Wt","3/16 Total","Sand Cnt","Sand Wt","Sand Total","Tot.Cnt","Tot.Amt" };

        var bytes = Document.Create(dc =>
        {
            dc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(18);
                page.DefaultTextStyle(s => s.FontSize(fz).FontFamily("Amiri"));

                page.Header().Column(hc =>
                {
                    hc.Item().Row(hr =>
                    {
                        if (System.IO.File.Exists(logoPath)) hr.ConstantItem(60).Image(logoPath).FitWidth();
                        else hr.ConstantItem(60);
                        hr.RelativeItem().PaddingLeft(6).Column(cc =>
                        {
                            cc.Item().Text(coName).Bold().FontSize(11).FontColor(navy).FontFamily("Amiri");
                            if (!string.IsNullOrEmpty(coTax))
                                cc.Item().Text((isAr ? "الرقم الضريبي: " : "Tax #: ") + coTax).FontSize(7);
                        });
                        hr.RelativeItem().AlignRight().Column(cc =>
                        {
                            cc.Item().AlignRight().Text(isAr ? "تقرير المواد" : "Material Report")
                                .Bold().FontSize(11).FontColor(navy).FontFamily("Amiri");
                            cc.Item().AlignRight().Text((isAr ? "الفترة: " : "Period: ") + dateLabel).FontSize(7);
                            cc.Item().AlignRight().Text(DateTime.Now.ToString("yyyy-MM-dd HH:mm")).FontSize(6).FontColor("#888");
                        });
                    });
                    hc.Item().PaddingTop(4).LineHorizontal(1.5f).LineColor(navy);
                });

                page.Content().PaddingTop(6).Column(col =>
                {
                    // ═══════════════════ BY CUSTOMER ═══════════════════
                    col.Item().Background("#198754").Padding(4).PaddingHorizontal(10)
                        .Text(isAr ? "حسب العميل" : "By Customer")
                        .Bold().FontSize(9).FontColor(Colors.White).FontFamily("Amiri");

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(3); for (int i = 0; i < 14; i++) c.RelativeColumn(1.0f); });
                        t.Header(h => { foreach (var hdr in hdrs) h.Cell().Background(navy).Padding(2).AlignCenter().Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri"); });
                        int rn = 0;
                        foreach (var r in customerRows)
                        {
                            rn++; string bg = rn % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            t.Cell().Background(bg).Padding(2).AlignRight().Text(r.EntityName).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.TotalCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.TotalAmount.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(2).AlignRight().Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeFourthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeFourthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeFourthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeEighthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeEighthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeEighthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeSixteenthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeSixteenthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.ThreeSixteenthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.SandCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.SandWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.SandTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.TotalCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(customerRows.Sum(r => r.TotalAmount).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    });

                    // ═══════════════════ BY VENDOR ═══════════════════
                    col.Item().PaddingTop(12).Background("#0d6efd").Padding(4).PaddingHorizontal(10)
                        .Text(isAr ? "حسب المورد" : "By Vendor")
                        .Bold().FontSize(9).FontColor(Colors.White).FontFamily("Amiri");

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(3); for (int i = 0; i < 14; i++) c.RelativeColumn(1.0f); });
                        t.Header(h => { foreach (var hdr in hdrs) h.Cell().Background(navy).Padding(2).AlignCenter().Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri"); });
                        int rn = 0;
                        foreach (var r in vendorRows)
                        {
                            rn++; string bg = rn % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            t.Cell().Background(bg).Padding(2).AlignRight().Text(r.EntityName).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.TotalCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.TotalAmount.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(2).AlignRight().Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeFourthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeFourthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeFourthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeEighthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeEighthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeEighthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeSixteenthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeSixteenthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.ThreeSixteenthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.SandCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.SandWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.SandTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.TotalCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(vendorRows.Sum(r => r.TotalAmount).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    });

                    // ═══════════════════ BY CARRIER ═══════════════════
                    col.Item().PaddingTop(12).Background("#fd7e14").Padding(4).PaddingHorizontal(10)
                        .Text(isAr ? "حسب الناقل" : "By Carrier")
                        .Bold().FontSize(9).FontColor(Colors.White).FontFamily("Amiri");

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(3); for (int i = 0; i < 14; i++) c.RelativeColumn(1.0f); });
                        t.Header(h => { foreach (var hdr in hdrs) h.Cell().Background(navy).Padding(2).AlignCenter().Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri"); });
                        int rn = 0;
                        foreach (var r in carrierRows)
                        {
                            rn++; string bg = rn % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            t.Cell().Background(bg).Padding(2).AlignRight().Text(r.EntityName).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeFourthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeEighthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.ThreeSixteenthsTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandWeight.ToString("N3")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.SandTotal.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.TotalCount.ToString()).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(2).AlignCenter().Text(r.TotalAmount.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(2).AlignRight().Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeFourthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeFourthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeFourthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeEighthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeEighthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeEighthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeSixteenthsCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeSixteenthsWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.ThreeSixteenthsTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.SandCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.SandWeight).ToString("N3")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.SandTotal).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.TotalCount).ToString()).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(2).AlignCenter().Text(carrierRows.Sum(r => r.TotalAmount).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                    x.Span(isAr ? " من " : " of "); x.TotalPages();
                });
            });
        }).GeneratePdf();

        return File(bytes, "application/pdf",
            $"MaterialReport_{result.DateFrom:yyyy-MM-dd}_to_{result.DateTo:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportMaterialSummaryPdf(MaterialReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        if (!filter.Year.HasValue && !filter.Month.HasValue && !filter.DateFrom.HasValue)
        {
            filter.Year  = DateTime.Today.Year;
            filter.Month = DateTime.Today.Month;
        }

        var result = await _reportService.GetMaterialReportAsync(filter);
        QuestPDF.Settings.License = LicenseType.Community;
        bool isAr      = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string dateLbl = $"{result.DateFrom:yyyy-MM-dd}  →  {result.DateTo:yyyy-MM-dd}";
        string logoPath = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");
        string coName  = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        string coTax   = _config["CompanyInfo:TaxNumber"] ?? "";
        const string navy  = "#0A2947";
        const float  fz    = 7.5f;

        var mt = filter.MaterialType;
        bool showThree = mt == null || mt == InvoiceMS.Domain.Enums.MaterialType.ThreeFourths;
        bool showFour  = mt == null || mt == InvoiceMS.Domain.Enums.MaterialType.ThreeEighths;
        bool showOne   = mt == null || mt == InvoiceMS.Domain.Enums.MaterialType.ThreeSixteenths;
        bool showSand  = mt == null || mt == InvoiceMS.Domain.Enums.MaterialType.Sand;

        var c = result.ByCustomer;
        var v = result.ByVendor;
        var k = result.ByCarrier;

        decimal cW3 = showThree ? c.Sum(r => r.ThreeFourthsWeight)  : 0m; decimal cA3 = showThree ? c.Sum(r => r.ThreeFourthsTotal)  : 0m;
        decimal vW3 = showThree ? v.Sum(r => r.ThreeFourthsWeight)  : 0m; decimal vA3 = showThree ? v.Sum(r => r.ThreeFourthsTotal)  : 0m;
        decimal kW3 = showThree ? k.Sum(r => r.ThreeFourthsWeight)  : 0m; decimal kA3 = showThree ? k.Sum(r => r.ThreeFourthsTotal)  : 0m;
        decimal cW4 = showFour  ? c.Sum(r => r.ThreeEighthsWeight)  : 0m; decimal cA4 = showFour  ? c.Sum(r => r.ThreeEighthsTotal)  : 0m;
        decimal vW4 = showFour  ? v.Sum(r => r.ThreeEighthsWeight)  : 0m; decimal vA4 = showFour  ? v.Sum(r => r.ThreeEighthsTotal)  : 0m;
        decimal kW4 = showFour  ? k.Sum(r => r.ThreeEighthsWeight)  : 0m; decimal kA4 = showFour  ? k.Sum(r => r.ThreeEighthsTotal)  : 0m;
        decimal cW1 = showOne   ? c.Sum(r => r.ThreeSixteenthsWeight): 0m; decimal cA1 = showOne   ? c.Sum(r => r.ThreeSixteenthsTotal): 0m;
        decimal vW1 = showOne   ? v.Sum(r => r.ThreeSixteenthsWeight): 0m; decimal vA1 = showOne   ? v.Sum(r => r.ThreeSixteenthsTotal): 0m;
        decimal kW1 = showOne   ? k.Sum(r => r.ThreeSixteenthsWeight): 0m; decimal kA1 = showOne   ? k.Sum(r => r.ThreeSixteenthsTotal): 0m;
        decimal cWS = showSand  ? c.Sum(r => r.SandWeight)           : 0m; decimal cAS = showSand  ? c.Sum(r => r.SandTotal)           : 0m;
        decimal vWS = showSand  ? v.Sum(r => r.SandWeight)           : 0m; decimal vAS = showSand  ? v.Sum(r => r.SandTotal)           : 0m;
        decimal kWS = showSand  ? k.Sum(r => r.SandWeight)           : 0m; decimal kAS = showSand  ? k.Sum(r => r.SandTotal)           : 0m;
        decimal cWT = cW3+cW4+cW1+cWS; decimal cAT = cA3+cA4+cA1+cAS;
        decimal vWT = vW3+vW4+vW1+vWS; decimal vAT = vA3+vA4+vA1+vAS;
        decimal kWT = kW3+kW4+kW1+kWS; decimal kAT = kA3+kA4+kA1+kAS;
        decimal netA3 = cA3-vA3-kA3; decimal netA4 = cA4-vA4-kA4;
        decimal netA1 = cA1-vA1-kA1; decimal netAS = cAS-vAS-kAS;
        decimal netAT = cAT-vAT-kAT;

        string G(decimal d) => d.ToString("G29");
        string netClr(decimal d) => d >= 0 ? "#16a34a" : "#dc2626";

        var bytes = Document.Create(dc =>
        {
            dc.Page(pg =>
            {
                pg.Size(PageSizes.A4.Landscape());
                pg.Margin(18);
                pg.DefaultTextStyle(s => s.FontSize(fz).FontFamily("Amiri"));

                pg.Header().Column(hc =>
                {
                    hc.Item().Row(hr =>
                    {
                        if (System.IO.File.Exists(logoPath)) hr.ConstantItem(60).Image(logoPath).FitWidth();
                        else hr.ConstantItem(60);
                        hr.RelativeItem().PaddingLeft(6).Column(cc =>
                        {
                            cc.Item().Text(coName).Bold().FontSize(11).FontColor(navy).FontFamily("Amiri");
                            if (!string.IsNullOrEmpty(coTax))
                                cc.Item().Text((isAr ? "الرقم الضريبي: " : "Tax #: ") + coTax).FontSize(7);
                        });
                        hr.RelativeItem().AlignRight().Column(cc =>
                        {
                            cc.Item().AlignRight().Text(isAr ? "ملخص تقرير المواد" : "Material Report — Summary")
                                .Bold().FontSize(11).FontColor(navy).FontFamily("Amiri");
                            cc.Item().AlignRight().Text((isAr ? "الفترة: " : "Period: ") + dateLbl).FontSize(7);
                            cc.Item().AlignRight().Text(DateTime.Now.ToString("yyyy-MM-dd HH:mm")).FontSize(6).FontColor("#888");
                        });
                    });
                    hc.Item().PaddingTop(4).LineHorizontal(1.5f).LineColor(navy);
                });

                pg.Content().PaddingTop(10).Column(col =>
                {
                    col.Item().Background(navy).Padding(5).PaddingHorizontal(10)
                        .Text(isAr ? "الوزن والمبلغ الإجمالي حسب نوع المادة" : "Total Weight & Amount by Material Type")
                        .Bold().FontSize(9).FontColor(Colors.White).FontFamily("Amiri");

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd =>
                        {
                            cd.RelativeColumn(1.5f);
                            cd.RelativeColumn(1.4f); cd.RelativeColumn(1.6f);
                            cd.RelativeColumn(1.4f); cd.RelativeColumn(1.6f);
                            cd.RelativeColumn(1.4f); cd.RelativeColumn(1.6f);
                            cd.RelativeColumn(1.8f);
                        });
                        t.Header(h =>
                        {
                            // row 1: group headers
                            h.Cell().Background(navy).Padding(3).AlignCenter().Text(isAr ? "المادة" : "Material").FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                            h.Cell().ColumnSpan(2).Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(3).AlignCenter().Text(isAr ? "العملاء" : "Customers").FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                            h.Cell().ColumnSpan(2).Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(3).AlignCenter().Text(isAr ? "الموردون" : "Vendors").FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                            h.Cell().ColumnSpan(2).Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(3).AlignCenter().Text(isAr ? "الناقلون" : "Carriers").FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(3).AlignCenter().Text(isAr ? "صافي المبلغ" : "Net Amount").FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                            // row 2: sub-headers
                            h.Cell().Background(navy).Padding(2).AlignCenter().Text("").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(2).AlignCenter().Text(isAr ? "الوزن" : "Weight").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).Padding(2).AlignCenter().Text(isAr ? "المبلغ" : "Amount").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(2).AlignCenter().Text(isAr ? "الوزن" : "Weight").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).Padding(2).AlignCenter().Text(isAr ? "المبلغ" : "Amount").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).BorderLeft(1).BorderColor("#ffffff").Padding(2).AlignCenter().Text(isAr ? "الوزن" : "Weight").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).Padding(2).AlignCenter().Text(isAr ? "المبلغ" : "Amount").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                            h.Cell().Background(navy).Padding(2).AlignCenter().Text("").FontColor(Colors.White).FontSize(fz).FontFamily("Amiri");
                        });

                        int rn = 0;
                        void Row(string mat, decimal cw, decimal ca, decimal vw, decimal va, decimal kw, decimal ka, decimal net, string bg)
                        {
                            t.Cell().Background(bg).Padding(3).AlignCenter().Text(mat).Bold().FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().BorderLeft(1).BorderColor("#dee2e6").Text(G(cw)).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().Text(G(ca)).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().BorderLeft(1).BorderColor("#dee2e6").Text(G(vw)).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().Text(G(va)).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().BorderLeft(1).BorderColor("#dee2e6").Text(G(kw)).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().Text(G(ka)).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(3).AlignRight().BorderLeft(1).BorderColor("#dee2e6").Text(G(net)).Bold().FontSize(fz).FontColor(netClr(net)).FontFamily("Amiri");
                        }

                        if (showThree) { rn++; Row("3/4",  cW3,cA3,vW3,vA3,kW3,kA3,netA3, rn%2==0?"#f4f6f9":Colors.White); }
                        if (showFour)  { rn++; Row("3/8",  cW4,cA4,vW4,vA4,kW4,kA4,netA4, rn%2==0?"#f4f6f9":Colors.White); }
                        if (showOne)   { rn++; Row("3/16", cW1,cA1,vW1,vA1,kW1,kA1,netA1, rn%2==0?"#f4f6f9":Colors.White); }
                        if (showSand)  { rn++; Row(isAr?"رمل":"Sand", cWS,cAS,vWS,vAS,kWS,kAS,netAS, rn%2==0?"#f4f6f9":Colors.White); }
                        Row(isAr?"الإجمالي":"Total", cWT,cAT,vWT,vAT,kWT,kAT,netAT, "#fef9c3");
                    });

                    col.Item().PaddingTop(8).Background(netAT >= 0 ? "#dcfce7" : "#fee2e2")
                        .Padding(6).AlignCenter()
                        .Text(txt =>
                        {
                            txt.Span(isAr ? "الصافي = العملاء " : "Net = Customers ").FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(G(cAT)).Bold().FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(isAr ? " − الموردون " : " − Vendors ").FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(G(vAT)).Bold().FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(isAr ? " − الناقلون " : " − Carriers ").FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(G(kAT)).Bold().FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(" = ").FontSize(fz+1).FontFamily("Amiri");
                            txt.Span(G(netAT)).Bold().FontSize(10).FontColor(netClr(netAT)).FontFamily("Amiri");
                        });
                });

                pg.Footer().AlignCenter().Text(x =>
                {
                    x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                    x.Span(isAr ? " من " : " of "); x.TotalPages();
                });
            });
        }).GeneratePdf();

        return File(bytes, "application/pdf",
            $"MaterialSummary_{result.DateFrom:yyyy-MM-dd}_to_{result.DateTo:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportPdf(ReportFilterDto filter)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        QuestPDF.Settings.License = LicenseType.Community;

        var result = await _reportService.GetReportAsync(filter);
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");


        string L(string en, string ar) => isAr ? ar : en;

        var invoiceCols = isAr
            ? new[] { "رقم الفاتورة", "التاريخ", "المورد", "الناقل", "العميل", "المبلغ" }
            : new[] { "Invoice #",    "Date",     "Vendor", "Carrier", "Customer", "Amount" };

        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(s => s.FontFamily("Amiri"));

                page.Header().Text(L("Invoice Management Report", "تقرير إدارة الفواتير"))
                    .FontSize(18).Bold().AlignCenter();

                var content = isAr
                    ? page.Content().ContentFromRightToLeft()
                    : page.Content();

                content.Column(col =>
                {
                    col.Spacing(10);

                    // Summary
                    col.Item().Text($"{L("Generated", "تاريخ الإنشاء")}: {DateTime.Now:yyyy-MM-dd HH:mm}")
                        .FontSize(10).FontColor(Colors.Grey.Medium);

                    col.Item().Text($"{L("Awaiting Original", "في انتظار الأصل")}: {result.PendingInvoices.Count} {L("invoices", "فاتورة")}")
                        .FontSize(12).Bold();

                    col.Item().Text($"{L("Matched", "مطابق")}: {result.MatchedInvoices.Count} {L("invoices", "فاتورة")}")
                        .FontSize(12).Bold();

                    // Pending table
                    if (result.PendingInvoices.Any())
                    {
                        col.Item().Text(L("Awaiting Original Invoices", "الفواتير في انتظار الأصل"))
                            .FontSize(14).Bold().Underline();

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(1);
                            });

                            table.Header(h =>
                            {
                                foreach (var title in invoiceCols)
                                {
                                    h.Cell().Background(Colors.Grey.Lighten2)
                                        .Padding(4).Text(title).Bold().FontSize(9);
                                }
                            });

                            foreach (var inv in result.PendingInvoices)
                            {
                                table.Cell().Padding(3).Text(inv.InvoiceNumber).FontSize(8);
                                table.Cell().Padding(3).Text(inv.InvoiceDate.ToString("yyyy-MM-dd")).FontSize(8);
                                table.Cell().Padding(3).Text(inv.VendorName).FontSize(8);
                                table.Cell().Padding(3).Text(inv.CarrierName).FontSize(8);
                                table.Cell().Padding(3).Text(inv.CustomerName).FontSize(8);
                                table.Cell().Padding(3).Text(inv.Total.ToString("N2")).FontSize(8);
                            }
                            table.Cell().ColumnSpan(5).Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(L("Total", "الإجمالي")).Bold().FontSize(8);
                            table.Cell().Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(result.PendingInvoices.Sum(i => i.Total).ToString("N2")).Bold().FontSize(8);
                        });
                    }

                    // Matched table
                    if (result.MatchedInvoices.Any())
                    {
                        col.Item().Text(L("Matched Invoices", "الفواتير المطابقة"))
                            .FontSize(14).Bold().Underline();

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(2);
                                c.RelativeColumn(1);
                            });

                            table.Header(h =>
                            {
                                foreach (var title in invoiceCols)
                                {
                                    h.Cell().Background(Colors.Grey.Lighten2)
                                        .Padding(4).Text(title).Bold().FontSize(9);
                                }
                            });

                            foreach (var inv in result.MatchedInvoices)
                            {
                                table.Cell().Padding(3).Text(inv.InvoiceNumber).FontSize(8);
                                table.Cell().Padding(3).Text(inv.InvoiceDate.ToString("yyyy-MM-dd")).FontSize(8);
                                table.Cell().Padding(3).Text(inv.VendorName).FontSize(8);
                                table.Cell().Padding(3).Text(inv.CarrierName).FontSize(8);
                                table.Cell().Padding(3).Text(inv.CustomerName).FontSize(8);
                                table.Cell().Padding(3).Text(inv.Total.ToString("N2")).FontSize(8);
                            }
                            table.Cell().ColumnSpan(5).Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(L("Total", "الإجمالي")).Bold().FontSize(8);
                            table.Cell().Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(result.MatchedInvoices.Sum(i => i.Total).ToString("N2")).Bold().FontSize(8);
                        });
                    }

                    // By Vendor summary
                    col.Item().Text(L("Summary by Vendor", "ملخص حسب المورد"))
                        .FontSize(14).Bold().Underline();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(4);
                            c.RelativeColumn(1);
                            c.RelativeColumn(2);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Background(Colors.Grey.Lighten2)
                                .Padding(4).Text(L("Vendor", "المورد")).Bold().FontSize(9);
                            h.Cell().Background(Colors.Grey.Lighten2)
                                .Padding(4).Text(L("Count", "العدد")).Bold().FontSize(9);
                            h.Cell().Background(Colors.Grey.Lighten2)
                                .Padding(4).Text(L("Total", "الإجمالي")).Bold().FontSize(9);
                        });

                        foreach (var v in result.ByVendor)
                        {
                            table.Cell().Padding(3).Text(v.Name).FontSize(8);
                            table.Cell().Padding(3).Text(v.InvoiceCount.ToString()).FontSize(8);
                            table.Cell().Padding(3).Text(v.TotalAmount.ToString("N2")).FontSize(8);
                        }
                        table.Cell().Background(Colors.Yellow.Lighten3)
                            .Padding(3).Text(L("Total", "الإجمالي")).Bold().FontSize(8);
                        table.Cell().Background(Colors.Yellow.Lighten3)
                            .Padding(3).Text(result.ByVendor.Sum(v => v.InvoiceCount).ToString()).Bold().FontSize(8);
                        table.Cell().Background(Colors.Yellow.Lighten3)
                            .Padding(3).Text(result.ByVendor.Sum(v => v.TotalAmount).ToString("N2")).Bold().FontSize(8);
                    });
                });

                page.Footer().AlignCenter()
                    .Text(x =>
                    {
                        x.Span(L("Page ", "صفحة "));
                        x.CurrentPageNumber();
                        x.Span(L(" of ", " من "));
                        x.TotalPages();
                    });
            });
        });

        var bytes = pdf.GeneratePdf();
        var fileName = $"InvoiceReport_{DateTime.Today:yyyy-MM-dd}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    public async Task<IActionResult> SandClientReport(Guid? customerId, Guid? destinationId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();

        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers = customers.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();

        var invoices = new List<InvoiceMS.Domain.Entities.Invoice>();
        var availableDestinations = new List<InvoiceMS.Domain.Entities.SandDestination>();

        if (customerId.HasValue)
        {
            availableDestinations = await _db.SandDestinations
                .OrderBy(d => d.Name)
                .ToListAsync();

            var q = _db.Invoices
                .Include(i => i.Customer)
                .Include(i => i.Destination)
                .AsNoTracking()
                .Where(i => !i.IsDeleted
                         && i.InvoiceType == InvoiceType.SandCustomer
                         && i.CustomerId  == customerId.Value);

            if (dateFrom.HasValue)      q = q.Where(i => i.InvoiceDate >= dateFrom.Value);
            if (dateTo.HasValue)        q = q.Where(i => i.InvoiceDate <= dateTo.Value);
            if (destinationId.HasValue) q = q.Where(i => i.DestinationId == destinationId.Value);

            invoices = await q.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        }

        ViewBag.CustomerId            = customerId;
        ViewBag.SelectedDestinationId = destinationId;
        ViewBag.DateFrom              = dateFrom;
        ViewBag.DateTo                = dateTo;
        ViewBag.Destinations          = new SelectList(availableDestinations, "Id", "Name", destinationId);
        ViewBag.CustomerName          = customerId.HasValue
            ? customers.FirstOrDefault(c => c.Id == customerId.Value)?.Name
            : null;

        return View(invoices);
    }

    public async Task<IActionResult> ExportSandClientExcel(Guid? customerId, Guid? destinationId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        if (!customerId.HasValue) return BadRequest();

        var q = _db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Destination)
            .AsNoTracking()
            .Where(i => !i.IsDeleted
                     && i.InvoiceType == InvoiceType.SandCustomer
                     && i.CustomerId  == customerId.Value);

        if (dateFrom.HasValue)      q = q.Where(i => i.InvoiceDate >= dateFrom.Value);
        if (dateTo.HasValue)        q = q.Where(i => i.InvoiceDate <= dateTo.Value);
        if (destinationId.HasValue) q = q.Where(i => i.DestinationId == destinationId.Value);

        var invoices = await q.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(L("Sand Client Report", "تقرير عميل الرمل"));
        if (isAr) ws.RightToLeft = true;

        ws.Cell(1, 1).Value = L("Invoice #",       "رقم الفاتورة");
        ws.Cell(1, 2).Value = L("Date",             "التاريخ");
        ws.Cell(1, 3).Value = L("Plate #",          "رقم اللوحة");
        ws.Cell(1, 4).Value = L("Destination",      "الوجهة");
        ws.Cell(1, 5).Value = L("Quantity (m³)",    "الكمية (م³)");
        ws.Cell(1, 6).Value = L("Unit Price",       "سعر الوحدة");
        ws.Cell(1, 7).Value = L("Total",            "الإجمالي");
        ws.Cell(1, 8).Value = L("Tax",              "الضريبة");
        ws.Cell(1, 9).Value = L("Total After Tax",  "الإجمالي بعد الضريبة");
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var inv in invoices)
        {
            ws.Cell(row, 1).Value = inv.InvoiceNumber;
            ws.Cell(row, 2).Value = inv.InvoiceDate.ToString("yyyy-MM-dd");
            ws.Cell(row, 3).Value = inv.PlateNumber ?? "";
            ws.Cell(row, 4).Value = inv.Destination?.Name ?? L("No destination", "بدون وجهة");
            ws.Cell(row, 5).Value = inv.Weight;
            ws.Cell(row, 6).Value = inv.UnitPrice;
            ws.Cell(row, 7).Value = inv.Total;
            ws.Cell(row, 8).Value = inv.Tax;
            ws.Cell(row, 9).Value = inv.TotalAfterTax;
            row++;
        }
        ws.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws.Cell(row, 5).Value = invoices.Sum(i => i.Weight);
        ws.Cell(row, 7).Value = invoices.Sum(i => i.Total);
        ws.Cell(row, 8).Value = invoices.Sum(i => i.Tax);
        ws.Cell(row, 9).Value = invoices.Sum(i => i.TotalAfterTax);
        ws.Row(row).Style.Font.Bold = true;
        ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var customerName = invoices.FirstOrDefault()?.Customer?.Name ?? "Client";
        var safeName = string.Concat(customerName.Split(System.IO.Path.GetInvalidFileNameChars()));
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SandClientReport_{safeName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> SandCarrierReport(Guid? carrierId, Guid? destinationId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();

        var carriers = await _carrierService.GetAllAsync();
        ViewBag.Carriers = carriers.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();

        var invoices = new List<InvoiceMS.Domain.Entities.Invoice>();
        var availableDestinations = new List<InvoiceMS.Domain.Entities.SandDestination>();

        if (carrierId.HasValue)
        {
            availableDestinations = await _db.SandDestinations
                .OrderBy(d => d.Name)
                .ToListAsync();

            var q = _db.Invoices
                .Include(i => i.Carrier)
                .Include(i => i.Destination)
                .AsNoTracking()
                .Where(i => !i.IsDeleted
                         && i.InvoiceType == InvoiceType.SandCarrier
                         && i.CarrierId   == carrierId.Value);

            if (dateFrom.HasValue)      q = q.Where(i => i.InvoiceDate >= dateFrom.Value);
            if (dateTo.HasValue)        q = q.Where(i => i.InvoiceDate <= dateTo.Value);
            if (destinationId.HasValue) q = q.Where(i => i.DestinationId == destinationId.Value);

            invoices = await q.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        }

        ViewBag.CarrierId             = carrierId;
        ViewBag.SelectedDestinationId = destinationId;
        ViewBag.DateFrom              = dateFrom;
        ViewBag.DateTo                = dateTo;
        ViewBag.Destinations          = new SelectList(availableDestinations, "Id", "Name", destinationId);
        ViewBag.CarrierName           = carrierId.HasValue
            ? carriers.FirstOrDefault(c => c.Id == carrierId.Value)?.Name
            : null;

        return View(invoices);
    }

    public async Task<IActionResult> ExportSandCarrierExcel(Guid? carrierId, Guid? destinationId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        if (!carrierId.HasValue) return BadRequest();

        var q = _db.Invoices
            .Include(i => i.Carrier)
            .Include(i => i.Destination)
            .AsNoTracking()
            .Where(i => !i.IsDeleted
                     && i.InvoiceType == InvoiceType.SandCarrier
                     && i.CarrierId   == carrierId.Value);

        if (dateFrom.HasValue)      q = q.Where(i => i.InvoiceDate >= dateFrom.Value);
        if (dateTo.HasValue)        q = q.Where(i => i.InvoiceDate <= dateTo.Value);
        if (destinationId.HasValue) q = q.Where(i => i.DestinationId == destinationId.Value);

        var invoices = await q.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(L("Sand Carrier Report", "تقرير ناقل الرمل"));
        if (isAr) ws.RightToLeft = true;

        ws.Cell(1, 1).Value = L("Invoice #",      "رقم الفاتورة");
        ws.Cell(1, 2).Value = L("Date",            "التاريخ");
        ws.Cell(1, 3).Value = L("Plate #",         "رقم اللوحة");
        ws.Cell(1, 4).Value = L("Destination",     "الوجهة");
        ws.Cell(1, 5).Value = L("Quantity (m³)",   "الكمية (م³)");
        ws.Cell(1, 6).Value = L("Carry Price",     "سعر النقل");
        ws.Cell(1, 7).Value = L("Total",           "الإجمالي");
        ws.Cell(1, 8).Value = L("Tax",             "الضريبة");
        ws.Cell(1, 9).Value = L("Total After Tax", "الإجمالي بعد الضريبة");
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var inv in invoices)
        {
            ws.Cell(row, 1).Value = inv.InvoiceNumber;
            ws.Cell(row, 2).Value = inv.InvoiceDate.ToString("yyyy-MM-dd");
            ws.Cell(row, 3).Value = inv.PlateNumber ?? "";
            ws.Cell(row, 4).Value = inv.Destination?.Name ?? L("No destination", "بدون وجهة");
            ws.Cell(row, 5).Value = inv.Weight;
            ws.Cell(row, 6).Value = inv.UnitPrice;
            ws.Cell(row, 7).Value = inv.Total;
            ws.Cell(row, 8).Value = inv.Tax;
            ws.Cell(row, 9).Value = inv.TotalAfterTax;
            row++;
        }
        ws.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws.Cell(row, 5).Value = invoices.Sum(i => i.Weight);
        ws.Cell(row, 7).Value = invoices.Sum(i => i.Total);
        ws.Cell(row, 8).Value = invoices.Sum(i => i.Tax);
        ws.Cell(row, 9).Value = invoices.Sum(i => i.TotalAfterTax);
        ws.Row(row).Style.Font.Bold = true;
        ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var carrierName = invoices.FirstOrDefault()?.Carrier?.Name ?? "Carrier";
        var safeName = string.Concat(carrierName.Split(System.IO.Path.GetInvalidFileNameChars()));
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SandCarrierReport_{safeName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> SandReport(DateTime? dateFrom, DateTime? dateTo, Guid? destinationId)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();

        var query = _db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Carrier)
            .Include(i => i.Destination)
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.MaterialType == MaterialType.Sand);

        if (dateFrom.HasValue)     query = query.Where(i => i.InvoiceDate >= dateFrom.Value);
        if (dateTo.HasValue)       query = query.Where(i => i.InvoiceDate <= dateTo.Value);
        if (destinationId.HasValue) query = query.Where(i => i.DestinationId == destinationId.Value);

        var invoices = await query
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync();

        ViewBag.DateFrom              = dateFrom;
        ViewBag.DateTo                = dateTo;
        ViewBag.SelectedDestinationId = destinationId;

        var destinations = await _db.SandDestinations.OrderBy(d => d.Name).ToListAsync();
        ViewBag.Destinations = new SelectList(destinations, "Id", "Name", destinationId);

        return View(invoices);
    }

    public async Task<IActionResult> ExportSandExcel(DateTime? dateFrom, DateTime? dateTo, Guid? destinationId)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();

        var query = _db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Carrier)
            .Include(i => i.Destination)
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.MaterialType == MaterialType.Sand);

        if (dateFrom.HasValue)      query = query.Where(i => i.InvoiceDate >= dateFrom.Value);
        if (dateTo.HasValue)        query = query.Where(i => i.InvoiceDate <= dateTo.Value);
        if (destinationId.HasValue) query = query.Where(i => i.DestinationId == destinationId.Value);

        var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        string L(string en, string ar) => isAr ? ar : en;

        using var workbook = new XLWorkbook();

        // Sheet 1 — All sand invoices
        var ws1 = workbook.Worksheets.Add(L("Sand Invoices", "فواتير الرمل"));
        if (isAr) ws1.RightToLeft = true;
        ws1.Cell(1, 1).Value = L("Invoice #",    "رقم الفاتورة");
        ws1.Cell(1, 2).Value = L("Date",         "التاريخ");
        ws1.Cell(1, 3).Value = L("Type",         "النوع");
        ws1.Cell(1, 4).Value = L("Customer",     "العميل");
        ws1.Cell(1, 5).Value = L("Carrier",      "الناقل");
        ws1.Cell(1, 6).Value = L("Destination",  "الوجهة");
        ws1.Cell(1, 7).Value = L("Weight",       "الوزن");
        ws1.Cell(1, 8).Value = L("Total",        "الإجمالي");
        ws1.Cell(1, 9).Value = L("Tax",          "الضريبة");
        ws1.Cell(1, 10).Value = L("Total+Tax",   "الإجمالي بعد الضريبة");
        ws1.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var inv in invoices)
        {
            ws1.Cell(row, 1).Value  = inv.InvoiceNumber;
            ws1.Cell(row, 2).Value  = inv.InvoiceDate.ToString("yyyy-MM-dd");
            ws1.Cell(row, 3).Value  = inv.InvoiceType.ToString();
            ws1.Cell(row, 4).Value  = inv.Customer?.Name ?? "";
            ws1.Cell(row, 5).Value  = inv.Carrier?.Name  ?? "";
            ws1.Cell(row, 6).Value  = inv.Destination?.Name ?? L("No destination", "بدون وجهة");
            ws1.Cell(row, 7).Value  = inv.Weight;
            ws1.Cell(row, 8).Value  = inv.Total;
            ws1.Cell(row, 9).Value  = inv.Tax;
            ws1.Cell(row, 10).Value = inv.TotalAfterTax;
            row++;
        }
        ws1.Cell(row, 1).Value  = L("Total", "الإجمالي");
        ws1.Cell(row, 7).Value  = invoices.Sum(i => i.Weight);
        ws1.Cell(row, 8).Value  = invoices.Sum(i => i.Total);
        ws1.Cell(row, 9).Value  = invoices.Sum(i => i.Tax);
        ws1.Cell(row, 10).Value = invoices.Sum(i => i.TotalAfterTax);
        ws1.Row(row).Style.Font.Bold = true;
        ws1.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws1.Columns().AdjustToContents();

        // Sheet 2 — By Destination
        var ws2 = workbook.Worksheets.Add(L("By Destination", "حسب الوجهة"));
        if (isAr) ws2.RightToLeft = true;
        ws2.Cell(1, 1).Value = L("Destination",  "الوجهة");
        ws2.Cell(1, 2).Value = L("Count",        "العدد");
        ws2.Cell(1, 3).Value = L("Weight",       "الوزن");
        ws2.Cell(1, 4).Value = L("Total+Tax",    "الإجمالي بعد الضريبة");
        ws2.Row(1).Style.Font.Bold = true;
        row = 2;
        foreach (var g in invoices.GroupBy(i => i.Destination?.Name ?? L("No destination", "بدون وجهة")).OrderBy(g => g.Key))
        {
            ws2.Cell(row, 1).Value = g.Key;
            ws2.Cell(row, 2).Value = g.Count();
            ws2.Cell(row, 3).Value = g.Sum(i => i.Weight);
            ws2.Cell(row, 4).Value = g.Sum(i => i.TotalAfterTax);
            row++;
        }
        ws2.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws2.Cell(row, 2).Value = invoices.Count;
        ws2.Cell(row, 3).Value = invoices.Sum(i => i.Weight);
        ws2.Cell(row, 4).Value = invoices.Sum(i => i.TotalAfterTax);
        ws2.Row(row).Style.Font.Bold = true;
        ws2.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws2.Columns().AdjustToContents();

        // Sheet 3 — By Customer
        var ws3 = workbook.Worksheets.Add(L("By Customer", "حسب العميل"));
        if (isAr) ws3.RightToLeft = true;
        ws3.Cell(1, 1).Value = L("Customer",  "العميل");
        ws3.Cell(1, 2).Value = L("Count",     "العدد");
        ws3.Cell(1, 3).Value = L("Weight",    "الوزن");
        ws3.Cell(1, 4).Value = L("Total+Tax", "الإجمالي بعد الضريبة");
        ws3.Row(1).Style.Font.Bold = true;
        row = 2;
        foreach (var g in invoices.Where(i => i.Customer != null).GroupBy(i => i.Customer!.Name).OrderBy(g => g.Key))
        {
            ws3.Cell(row, 1).Value = g.Key;
            ws3.Cell(row, 2).Value = g.Count();
            ws3.Cell(row, 3).Value = g.Sum(i => i.Weight);
            ws3.Cell(row, 4).Value = g.Sum(i => i.TotalAfterTax);
            row++;
        }
        ws3.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SandReport_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ProfitSummary(int? year, int? month)
    {
        var now   = DateTime.Today;
        var y     = year  ?? now.Year;
        var m     = month ?? now.Month;

        var invoices = await _db.Invoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.InvoiceDate.Year == y && i.InvoiceDate.Month == m)
            .Select(i => new { i.InvoiceType, i.Total })
            .ToListAsync();

        var sales    = invoices.Where(i => i.InvoiceType == InvoiceType.Customer).ToList();
        var buys     = invoices.Where(i => i.InvoiceType == InvoiceType.Vendor).ToList();
        var transport = invoices.Where(i => i.InvoiceType == InvoiceType.Carrier).ToList();

        var salesTotal     = sales.Sum(i => i.Total);
        var buysTotal      = buys.Sum(i => i.Total);
        var transportTotal = transport.Sum(i => i.Total);
        var netProfit      = salesTotal - buysTotal - transportTotal;

        ViewBag.Year           = y;
        ViewBag.Month          = m;
        ViewBag.SalesTotal     = salesTotal;
        ViewBag.SalesCount     = sales.Count;
        ViewBag.BuysTotal      = buysTotal;
        ViewBag.BuysCount      = buys.Count;
        ViewBag.TransportTotal = transportTotal;
        ViewBag.TransportCount = transport.Count;
        ViewBag.NetProfit      = netProfit;
        ViewBag.ProfitMargin   = salesTotal > 0 ? Math.Round(netProfit / salesTotal * 100, 1) : 0m;

        var years = Enumerable.Range(now.Year - 3, 4).Reverse().ToList();
        ViewBag.Years = years;

        return View();
    }

    public async Task<IActionResult> KpiDashboard(int? year, int? month)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        var now = DateTime.Today;
        var y   = year  ?? now.Year;
        var m   = month ?? now.Month;
        if (m < 1 || m > 12) m = now.Month;
        if (y < 2000 || y > now.Year + 1) y = now.Year;
        var dto = await _reportService.GetKpiDashboardAsync(y, m);
        ViewBag.Years = Enumerable.Range(now.Year - 3, 5).Reverse().ToList();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveKpiTarget(string key, string value)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        decimal? v = string.IsNullOrWhiteSpace(value) ? null
                   : decimal.TryParse(value, System.Globalization.NumberStyles.Any,
                                      System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
        await _reportService.SaveKpiTargetsAsync(new Dictionary<string, decimal?> { [key] = v });
        return Ok();
    }

    public async Task<IActionResult> KpiTargets()
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        var items = await _reportService.GetKpiTargetDefinitionsAsync();
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KpiTargets(IFormCollection form)
    {
        if (!User.HasPermission(Permissions.Reports.View)) return Forbid();
        var targets = new Dictionary<string, decimal?>();
        foreach (var key in form.Keys.Where(k => k.StartsWith("t_")))
        {
            var kpiKey = key[2..];
            var raw    = form[key].ToString().Trim();
            targets[kpiKey] = string.IsNullOrEmpty(raw) ? null : decimal.TryParse(raw, out var v) ? v : null;
        }
        await _reportService.SaveKpiTargetsAsync(targets);
        TempData["Success"] = true;
        return RedirectToAction(nameof(KpiTargets));
    }
}