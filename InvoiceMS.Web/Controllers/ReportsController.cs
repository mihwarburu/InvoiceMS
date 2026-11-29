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
    private readonly AppDbContext _db;

    public ReportsController(
        IReportService reportService,
        ICustomerService customerService,
        IVendorService vendorService,
        ICarrierService carrierService,
        AppDbContext db)
    {
        _reportService = reportService;
        _customerService = customerService;
        _vendorService = vendorService;
        _carrierService = carrierService;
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
        var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        ViewBag.MaterialTypes = new List<SelectListItem>
        {
            new("3/4",                    "ThreeFourths"),
            new("3/8",                    "ThreeEighths"),
            new("3/16",                   "ThreeSixteenths"),
            new(isAr ? "رمل" : "Sand",    "Sand"),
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
            ws1.Cell(row, 6).Value = inv.TotalAfterTax;
            row++;
        }
        ws1.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws1.Cell(row, 6).Value = result.PendingInvoices.Sum(i => i.TotalAfterTax);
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
            ws2.Cell(row, 6).Value = inv.TotalAfterTax;
            row++;
        }
        ws2.Cell(row, 1).Value = L("Total", "الإجمالي");
        ws2.Cell(row, 6).Value = result.MatchedInvoices.Sum(i => i.TotalAfterTax);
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
        string L(string en, string ar) => isAr ? ar : en;

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(L("Material Report", "تقرير المواد"));
        if (isAr) ws.RightToLeft = true;

        int totalCols = 14;
        int row = 1;

        var sections = new[]
        {
            (L("By Customer", "حسب العميل"), result.ByCustomer, XLColor.FromHtml("#d1fae5")),
            (L("By Vendor",   "حسب المورد"), result.ByVendor,   XLColor.FromHtml("#fef3c7")),
            (L("By Carrier",  "حسب الناقل"), result.ByCarrier,  XLColor.FromHtml("#e0f2fe")),
        };

        foreach (var (sectionTitle, rows, sectionColor) in sections)
        {
            // Section header
            ws.Cell(row, 1).Value = sectionTitle;
            var sectionRange = ws.Range(row, 1, row, totalCols);
            sectionRange.Merge();
            sectionRange.Style.Font.Bold = true;
            sectionRange.Style.Font.FontSize = 12;
            sectionRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0a2947");
            sectionRange.Style.Font.FontColor = XLColor.White;
            sectionRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row++;

            // Column headers row 1 (group labels)
            ws.Cell(row, 1).Value = L("Name", "الاسم");
            ws.Range(row, 1, row + 1, 1).Merge().Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            ws.Cell(row, 2).Value = "3/4";
            ws.Range(row, 2, row, 4).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(row, 5).Value = "3/8";
            ws.Range(row, 5, row, 7).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(row, 8).Value = "3/16";
            ws.Range(row, 8, row, 10).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(row, 11).Value = L("Sand", "رمل");
            ws.Range(row, 11, row, 13).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws.Cell(row, 14).Value = L("Total Count", "إجمالي العدد");
            ws.Range(row, 14, row + 1, 14).Merge().Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            ws.Cell(row, 15).Value = L("Total Weight", "إجمالي الوزن");
            ws.Range(row, 15, row + 1, 15).Merge().Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            ws.Cell(row, 16).Value = L("Total Amount", "إجمالي المبلغ");
            ws.Range(row, 16, row + 1, 16).Merge().Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            ws.Range(row, 1, row, 16).Style.Fill.BackgroundColor = sectionColor;
            ws.Range(row, 1, row, 16).Style.Font.Bold = true;
            row++;

            // Column headers row 2 (sub-labels)
            ws.Cell(row, 2).Value  = L("Count", "عدد");
            ws.Cell(row, 3).Value  = L("Weight", "وزن");
            ws.Cell(row, 4).Value  = L("Total", "إجمالي");
            ws.Cell(row, 5).Value  = L("Count", "عدد");
            ws.Cell(row, 6).Value  = L("Weight", "وزن");
            ws.Cell(row, 7).Value  = L("Total", "إجمالي");
            ws.Cell(row, 8).Value  = L("Count", "عدد");
            ws.Cell(row, 9).Value  = L("Weight", "وزن");
            ws.Cell(row, 10).Value = L("Total", "إجمالي");
            ws.Cell(row, 11).Value = L("Count", "عدد");
            ws.Cell(row, 12).Value = L("Weight", "وزن");
            ws.Cell(row, 13).Value = L("Total", "إجمالي");
            ws.Range(row, 1, row, 16).Style.Fill.BackgroundColor = sectionColor;
            ws.Range(row, 1, row, 16).Style.Font.Bold = true;
            ws.Range(row, 1, row, 16).Style.Font.FontSize = 9;
            row++;

            // Data rows
            foreach (var r in rows)
            {
                ws.Cell(row, 1).Value  = r.EntityName;
                ws.Cell(row, 2).Value  = r.ThreeFourthsCount;
                ws.Cell(row, 3).Value  = r.ThreeFourthsWeight;
                ws.Cell(row, 4).Value  = r.ThreeFourthsTotal;
                ws.Cell(row, 5).Value  = r.ThreeEighthsCount;
                ws.Cell(row, 6).Value  = r.ThreeEighthsWeight;
                ws.Cell(row, 7).Value  = r.ThreeEighthsTotal;
                ws.Cell(row, 8).Value  = r.ThreeSixteenthsCount;
                ws.Cell(row, 9).Value  = r.ThreeSixteenthsWeight;
                ws.Cell(row, 10).Value = r.ThreeSixteenthsTotal;
                ws.Cell(row, 11).Value = r.SandCount;
                ws.Cell(row, 12).Value = r.SandWeight;
                ws.Cell(row, 13).Value = r.SandTotal;
                ws.Cell(row, 14).Value = r.TotalCount;
                ws.Cell(row, 15).Value = r.TotalWeight;
                ws.Cell(row, 16).Value = r.TotalAmount;
                row++;
            }

            // Totals row
            ws.Cell(row, 1).Value  = L("Total", "الإجمالي");
            ws.Cell(row, 2).Value  = rows.Sum(r => r.ThreeFourthsCount);
            ws.Cell(row, 3).Value  = rows.Sum(r => r.ThreeFourthsWeight);
            ws.Cell(row, 4).Value  = rows.Sum(r => r.ThreeFourthsTotal);
            ws.Cell(row, 5).Value  = rows.Sum(r => r.ThreeEighthsCount);
            ws.Cell(row, 6).Value  = rows.Sum(r => r.ThreeEighthsWeight);
            ws.Cell(row, 7).Value  = rows.Sum(r => r.ThreeEighthsTotal);
            ws.Cell(row, 8).Value  = rows.Sum(r => r.ThreeSixteenthsCount);
            ws.Cell(row, 9).Value  = rows.Sum(r => r.ThreeSixteenthsWeight);
            ws.Cell(row, 10).Value = rows.Sum(r => r.ThreeSixteenthsTotal);
            ws.Cell(row, 11).Value = rows.Sum(r => r.SandCount);
            ws.Cell(row, 12).Value = rows.Sum(r => r.SandWeight);
            ws.Cell(row, 13).Value = rows.Sum(r => r.SandTotal);
            ws.Cell(row, 14).Value = rows.Sum(r => r.TotalCount);
            ws.Cell(row, 15).Value = rows.Sum(r => r.TotalWeight);
            ws.Cell(row, 16).Value = rows.Sum(r => r.TotalAmount);
            ws.Range(row, 1, row, 16).Style.Font.Bold = true;
            ws.Range(row, 1, row, 16).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
            row += 2; // blank row between sections
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"MaterialReport_{result.DateFrom:yyyy-MM-dd}_to_{result.DateTo:yyyy-MM-dd}.xlsx";
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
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
                                table.Cell().Padding(3).Text(inv.TotalAfterTax.ToString("N2")).FontSize(8);
                            }
                            table.Cell().ColumnSpan(5).Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(L("Total", "الإجمالي")).Bold().FontSize(8);
                            table.Cell().Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(result.PendingInvoices.Sum(i => i.TotalAfterTax).ToString("N2")).Bold().FontSize(8);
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
                                table.Cell().Padding(3).Text(inv.TotalAfterTax.ToString("N2")).FontSize(8);
                            }
                            table.Cell().ColumnSpan(5).Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(L("Total", "الإجمالي")).Bold().FontSize(8);
                            table.Cell().Background(Colors.Yellow.Lighten3)
                                .Padding(3).Text(result.MatchedInvoices.Sum(i => i.TotalAfterTax).ToString("N2")).Bold().FontSize(8);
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
        ws.Cell(1, 1).Value = L("Invoice #",      "رقم الفاتورة");
        ws.Cell(1, 2).Value = L("Date",            "التاريخ");
        ws.Cell(1, 3).Value = L("Plate #",         "رقم اللوحة");
        ws.Cell(1, 4).Value = L("Destination",     "الوجهة");
        ws.Cell(1, 5).Value = L("Quantity (m³)",   "الكمية (م³)");
        ws.Cell(1, 6).Value = L("Unit Price",      "سعر الوحدة");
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

        if (dateFrom.HasValue)      query = query.Where(i => i.InvoiceDate >= dateFrom.Value);
        if (dateTo.HasValue)        query = query.Where(i => i.InvoiceDate <= dateTo.Value);
        if (destinationId.HasValue) query = query.Where(i => i.DestinationId == destinationId.Value);

        var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();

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
        var ws1 = workbook.Worksheets.Add(L("Sand Invoices", "فواتير الرمل"));
        if (isAr) ws1.RightToLeft = true;
        ws1.Cell(1, 1).Value  = L("Invoice #",   "رقم الفاتورة");
        ws1.Cell(1, 2).Value  = L("Date",        "التاريخ");
        ws1.Cell(1, 3).Value  = L("Type",        "النوع");
        ws1.Cell(1, 4).Value  = L("Customer",    "العميل");
        ws1.Cell(1, 5).Value  = L("Carrier",     "الناقل");
        ws1.Cell(1, 6).Value  = L("Destination", "الوجهة");
        ws1.Cell(1, 7).Value  = L("Weight",      "الوزن");
        ws1.Cell(1, 8).Value  = L("Total",       "الإجمالي");
        ws1.Cell(1, 9).Value  = L("Tax",         "الضريبة");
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
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SandReport_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ProfitSummary(int? year, int? month)
    {
        var now = DateTime.Today;
        var y   = year  ?? now.Year;
        var m   = month ?? now.Month;

        var invoices = await _db.Invoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.InvoiceDate.Year == y && i.InvoiceDate.Month == m)
            .Select(i => new { i.InvoiceType, i.Total })
            .ToListAsync();

        var sales     = invoices.Where(i => i.InvoiceType == InvoiceType.Customer).ToList();
        var buys      = invoices.Where(i => i.InvoiceType == InvoiceType.Vendor).ToList();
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
        ViewBag.Years          = Enumerable.Range(now.Year - 3, 4).Reverse().ToList();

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