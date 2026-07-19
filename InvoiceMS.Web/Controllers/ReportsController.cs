using ClosedXML.Excel;
using InvoiceMS.Application.DTOs.Reports;
using InvoiceMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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

    public ReportsController(
        IReportService reportService,
        ICustomerService customerService,
        IVendorService vendorService,
        ICarrierService carrierService)
    {
        _reportService = reportService;
        _customerService = customerService;
        _vendorService = vendorService;
        _carrierService = carrierService;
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
        ViewBag.MaterialTypes = new List<SelectListItem>
        {
            new("3/8", "ThreeEighths"),
            new("4/8", "FourEighths"),
            new("1/8", "OneEighth"),
        };
    }

    public async Task<IActionResult> Index(ReportFilterDto filter)
    {
        var result = await _reportService.GetReportAsync(filter);
        return View(result);
    }

    public async Task<IActionResult> ExportExcel(ReportFilterDto filter)
    {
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
        await PopulateMaterialReportDropdownsAsync();
        var result = await _reportService.GetEntityReportAsync(filter);
        return View(result);
    }

    public async Task<IActionResult> MaterialReport(MaterialReportFilterDto filter)
    {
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
        ws.Cell(1, 1).Value = L("Name",         "الاسم");
        ws.Cell(1, 2).Value = L("3/8 Weight",   "وزن 3/8");
        ws.Cell(1, 3).Value = L("3/8 Total",    "إجمالي 3/8");
        ws.Cell(1, 4).Value = L("4/8 Weight",   "وزن 4/8");
        ws.Cell(1, 5).Value = L("4/8 Total",    "إجمالي 4/8");
        ws.Cell(1, 6).Value = L("1/8 Weight",   "وزن 1/8");
        ws.Cell(1, 7).Value = L("1/8 Total",    "إجمالي 1/8");
        ws.Cell(1, 8).Value = L("Total Weight", "إجمالي الوزن");
        ws.Cell(1, 9).Value = L("Total Amount", "إجمالي المبلغ");
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var r in rows)
        {
            ws.Cell(row, 1).Value = r.EntityName;
            ws.Cell(row, 2).Value = r.ThreeEighthsWeight;
            ws.Cell(row, 3).Value = r.ThreeEighthsTotal;
            ws.Cell(row, 4).Value = r.FourEighthsWeight;
            ws.Cell(row, 5).Value = r.FourEighthsTotal;
            ws.Cell(row, 6).Value = r.OneEighthWeight;
            ws.Cell(row, 7).Value = r.OneEighthTotal;
            ws.Cell(row, 8).Value = r.TotalWeight;
            ws.Cell(row, 9).Value = r.TotalAmount;
            row++;
        }
        ws.Columns().AdjustToContents();
    }

    public async Task<IActionResult> ExportPdf(ReportFilterDto filter)
    {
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


}