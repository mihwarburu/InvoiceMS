using ClosedXML.Excel;
using InvoiceMS.Application.DTOs.CashReceipt;
using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.DTOs.VendorPayment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VouchersController : Controller
{
    private readonly IInvoiceService        _invoiceService;
    private readonly ICustomerService       _customerService;
    private readonly ICashReceiptService    _receiptService;
    private readonly IVendorService         _vendorService;
    private readonly IVendorPaymentService  _vendorPaymentService;
    private readonly IConfiguration         _config;

    public VouchersController(
        IInvoiceService       invoiceService,
        ICustomerService      customerService,
        ICashReceiptService   receiptService,
        IVendorService        vendorService,
        IVendorPaymentService vendorPaymentService,
        IConfiguration        config)
    {
        _invoiceService       = invoiceService;
        _customerService      = customerService;
        _receiptService       = receiptService;
        _vendorService        = vendorService;
        _vendorPaymentService = vendorPaymentService;
        _config               = config;
    }

    private void SetCompanyViewBag()
    {
        ViewBag.CompanyNameAr  = _config["CompanyInfo:NameAr"]    ?? "اسم الشركة";
        ViewBag.CompanyNameEn  = _config["CompanyInfo:NameEn"]    ?? "Company Name";
        ViewBag.CompanyTax     = _config["CompanyInfo:TaxNumber"] ?? "";
        ViewBag.CompanyAddress = _config["CompanyInfo:Address"]   ?? "";
        ViewBag.CompanyPhone   = _config["CompanyInfo:Phone"]     ?? "";
    }

    // ── Delivery Notes ─────────────────────────────────────────────────────────

    public async Task<IActionResult> Index(Guid? customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers          = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.DateFrom           = dateFrom;
        ViewBag.DateTo             = dateTo;

        var invoices = new List<InvoiceDto>();

        if (customerId.HasValue)
        {
            ViewBag.SelectedCustomer = customers.FirstOrDefault(c => c.Id == customerId);
            invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                CustomerId  = customerId,
                InvoiceType = InvoiceType.Customer,
                DateFrom    = dateFrom,
                DateTo      = dateTo
            });
            ViewBag.CustomerTotal = invoices.Sum(i => i.TotalAfterTax);
        }

        return View(invoices);
    }

    // Printable Delivery Note
    public async Task<IActionResult> Generate(Guid id)
    {
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null || invoice.InvoiceType != InvoiceType.Customer)
            return NotFound();

        var allCustomerInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CustomerId  = invoice.CustomerId,
            InvoiceType = InvoiceType.Customer
        });

        ViewBag.FinalBalance = allCustomerInvoices.Sum(i => i.TotalAfterTax);
        return View(invoice);
    }

    // ── Cash Receipt Vouchers ──────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Receipts(Guid? customerId)
    {
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers          = customers;
        ViewBag.SelectedCustomerId = customerId;

        var receipts = new List<CashReceiptDto>();
        if (customerId.HasValue)
        {
            ViewBag.SelectedCustomer = customers.FirstOrDefault(c => c.Id == customerId);
            receipts = await _receiptService.GetByCustomerAsync(customerId.Value);
            ViewBag.TotalPaid = receipts.Sum(r => r.Amount);
        }

        ViewBag.NewReceipt = new CreateCashReceiptDto
        {
            CustomerId = customerId ?? Guid.Empty,
            Date       = DateTime.Today
        };

        return View(receipts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReceipt(CreateCashReceiptDto dto)
    {
        if (dto.Amount <= 0)
            ModelState.AddModelError("Amount", "Amount must be greater than zero.");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please fix validation errors.";
            return RedirectToAction(nameof(Receipts), new { customerId = dto.CustomerId });
        }

        await _receiptService.CreateAsync(dto);
        TempData["Success"] = "Cash receipt saved.";
        return RedirectToAction(nameof(Receipts), new { customerId = dto.CustomerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReceipt(Guid id, Guid customerId)
    {
        await _receiptService.DeleteAsync(id);
        TempData["Success"] = "Receipt deleted.";
        return RedirectToAction(nameof(Receipts), new { customerId });
    }

    // Printable Cash Receipt Voucher
    public async Task<IActionResult> PrintReceipt(Guid id)
    {
        var receipt = await _receiptService.GetByIdAsync(id);
        if (receipt == null) return NotFound();
        return View(receipt);
    }

    // ── Account Statement (Debit / Credit) ────────────────────────────────────

    public async Task<IActionResult> Account(Guid? customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        SetCompanyViewBag();
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers          = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.DateFrom           = dateFrom;
        ViewBag.DateTo             = dateTo;

        if (!customerId.HasValue)
            return View(new List<AccountEntryVm>());

        ViewBag.SelectedCustomer = customers.FirstOrDefault(c => c.Id == customerId);

        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CustomerId  = customerId,
            InvoiceType = InvoiceType.Customer,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        var receipts = await _receiptService.GetByCustomerAsync(customerId.Value);
        if (dateFrom.HasValue) receipts = receipts.Where(r => r.Date >= dateFrom).ToList();
        if (dateTo.HasValue)   receipts = receipts.Where(r => r.Date <= dateTo).ToList();

        // Build unified ledger rows
        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date         = i.InvoiceDate,
            Description  = $"Delivery Note — {i.InvoiceNumber}",
            Reference    = i.InvoiceNumber,
            Debit        = i.TotalAfterTax,
            Credit       = 0,
            SourceType   = "DeliveryNote",
            SourceId     = i.Id,
            CarrierName  = i.CarrierName,
            VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay,
            Weight       = i.Weight,
            UnitPrice    = i.UnitPrice,
            BeforeTax    = i.Total,
            Vat          = i.Tax
        })
        .Concat(receipts.Select(r => new AccountEntryVm
        {
            Date        = r.Date,
            Description = $"Cash Receipt — {r.ReferenceNumber} ({r.PaymentMethodDisplay})",
            Reference   = r.ReferenceNumber,
            Debit       = 0,
            Credit      = r.Amount,
            SourceType  = "CashReceipt",
            SourceId    = r.Id
        }))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.SourceType)
        .ToList();

        // Running balance
        decimal running = 0;
        foreach (var e in entries)
        {
            running += e.Debit - e.Credit;
            e.Balance = running;
        }

        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.NetBalance  = (decimal)ViewBag.TotalDebit - (decimal)ViewBag.TotalCredit;

        return View(entries);
    }

    // ── Vendor Receipt Vouchers (from vendor invoices) ─────────────────────────

    public async Task<IActionResult> VendorIndex(Guid? vendorId, DateTime? dateFrom, DateTime? dateTo)
    {
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors           = vendors;
        ViewBag.SelectedVendorId  = vendorId;
        ViewBag.DateFrom          = dateFrom;
        ViewBag.DateTo            = dateTo;

        var invoices = new List<InvoiceDto>();

        if (vendorId.HasValue)
        {
            ViewBag.SelectedVendor = vendors.FirstOrDefault(v => v.Id == vendorId);
            invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                VendorId    = vendorId,
                InvoiceType = InvoiceType.Vendor,
                DateFrom    = dateFrom,
                DateTo      = dateTo
            });
            ViewBag.VendorTotal = invoices.Sum(i => i.TotalAfterTax);
        }

        return View(invoices);
    }

    // Printable Receipt Voucher from vendor invoice
    public async Task<IActionResult> VendorReceipt(Guid id)
    {
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null || invoice.InvoiceType != InvoiceType.Vendor)
            return NotFound();

        var allVendorInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            VendorId    = invoice.VendorId,
            InvoiceType = InvoiceType.Vendor
        });

        ViewBag.TotalOwed = allVendorInvoices.Sum(i => i.TotalAfterTax);
        return View(invoice);
    }

    // ── Vendor Payment Vouchers ────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> VendorPayments(Guid? vendorId)
    {
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors          = vendors;
        ViewBag.SelectedVendorId = vendorId;

        var payments = new List<VendorPaymentDto>();
        if (vendorId.HasValue)
        {
            ViewBag.SelectedVendor = vendors.FirstOrDefault(v => v.Id == vendorId);
            payments = await _vendorPaymentService.GetByVendorAsync(vendorId.Value);
            ViewBag.TotalPaid = payments.Sum(p => p.Amount);
        }

        ViewBag.NewPayment = new CreateVendorPaymentDto
        {
            VendorId = vendorId ?? Guid.Empty,
            Date     = DateTime.Today
        };

        return View(payments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVendorPayment(CreateVendorPaymentDto dto)
    {
        if (dto.Amount <= 0)
            ModelState.AddModelError("Amount", "Amount must be greater than zero.");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please fix validation errors.";
            return RedirectToAction(nameof(VendorPayments), new { vendorId = dto.VendorId });
        }

        await _vendorPaymentService.CreateAsync(dto);
        TempData["Success"] = "Payment voucher saved.";
        return RedirectToAction(nameof(VendorPayments), new { vendorId = dto.VendorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVendorPayment(Guid id, Guid vendorId)
    {
        await _vendorPaymentService.DeleteAsync(id);
        TempData["Success"] = "Payment deleted.";
        return RedirectToAction(nameof(VendorPayments), new { vendorId });
    }

    // Printable Vendor Payment Voucher
    public async Task<IActionResult> PrintVendorPayment(Guid id)
    {
        var payment = await _vendorPaymentService.GetByIdAsync(id);
        if (payment == null) return NotFound();
        return View(payment);
    }

    // ── Vendor Account Statement ───────────────────────────────────────────────

    public async Task<IActionResult> VendorAccount(Guid? vendorId, DateTime? dateFrom, DateTime? dateTo)
    {
        SetCompanyViewBag();
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors          = vendors;
        ViewBag.SelectedVendorId = vendorId;
        ViewBag.DateFrom         = dateFrom;
        ViewBag.DateTo           = dateTo;

        if (!vendorId.HasValue)
            return View(new List<AccountEntryVm>());

        ViewBag.SelectedVendor = vendors.FirstOrDefault(v => v.Id == vendorId);

        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            VendorId    = vendorId,
            InvoiceType = InvoiceType.Vendor,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        var payments = await _vendorPaymentService.GetByVendorAsync(vendorId.Value);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date >= dateFrom).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date <= dateTo).ToList();

        // Vendor: invoices = Credit (what we owe), payments = Debit (what we paid)
        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date         = i.InvoiceDate,
            Description  = $"Receipt Voucher — {i.InvoiceNumber}",
            Reference    = i.InvoiceNumber,
            Debit        = 0,
            Credit       = i.TotalAfterTax,
            SourceType   = "VendorReceipt",
            SourceId     = i.Id,
            CarrierName  = i.CarrierName,
            VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay,
            Weight       = i.Weight,
            UnitPrice    = i.UnitPrice,
            BeforeTax    = i.Total,
            Vat          = i.Tax
        })
        .Concat(payments.Select(p => new AccountEntryVm
        {
            Date        = p.Date,
            Description = $"Payment Voucher — {p.ReferenceNumber} ({p.PaymentMethodDisplay})",
            Reference   = p.ReferenceNumber,
            Debit       = p.Amount,
            Credit      = 0,
            SourceType  = "VendorPayment",
            SourceId    = p.Id
        }))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.SourceType)
        .ToList();

        // Running balance: positive = still owe vendor
        decimal running = 0;
        foreach (var e in entries)
        {
            running += e.Credit - e.Debit;
            e.Balance = running;
        }

        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.NetBalance  = (decimal)ViewBag.TotalCredit - (decimal)ViewBag.TotalDebit;

        return View(entries);
    }

    // ── Account Statement Exports ──────────────────────────────────────────────

    public async Task<IActionResult> ExportAccountExcel(Guid customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        var isAr    = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var entries  = await BuildCustomerEntries(customerId, dateFrom, dateTo);
        var customer = (await _customerService.GetAllAsync()).FirstOrDefault(c => c.Id == customerId);
        var entityName  = customer?.Name ?? customerId.ToString();
        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(isAr ? "كشف الحساب" : "Account Statement");
        ws.RightToLeft = isAr;

        ws.Cell(1, 1).Value = companyName;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = $"{(isAr ? "العميل" : "Customer")}: {entityName}";
        if (!string.IsNullOrEmpty(customer?.TaxId))
            ws.Cell(3, 1).Value = $"{(isAr ? "الرقم الضريبي" : "Tax ID")}: {customer.TaxId}";
        if (!string.IsNullOrEmpty(companyTax))
            ws.Cell(3, 2).Value = $"{(isAr ? "الرقم الضريبي للشركة" : "Company Tax #")}: {companyTax}";
        ws.Cell(4, 1).Value = $"{(isAr ? "الفترة" : "Period")}: {dateFrom?.ToString("yyyy-MM-dd") ?? "—"} → {dateTo?.ToString("yyyy-MM-dd") ?? "—"}";
        ws.Cell(5, 1).Value = $"{(isAr ? "تاريخ الطباعة" : "Printed")}: {DateTime.Now:yyyy-MM-dd HH:mm}";

        int hRow = 7;
        var headers = isAr
            ? new[] { "#", "التاريخ", "النوع", "المرجع", "الناقل", "اللوحة", "المادة", "الوزن", "سعر البيع", "قبل الضريبة", "الضريبة", "مدين", "دائن", "الرصيد" }
            : new[] { "#", "Date", "Type", "Reference", "Carrier", "Plate", "Material", "Weight", "Unit Price", "Before Tax", "VAT", "Debit", "Credit", "Balance" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(hRow, i + 1).Value = headers[i];
            ws.Cell(hRow, i + 1).Style.Font.Bold = true;
            ws.Cell(hRow, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#0a2947");
            ws.Cell(hRow, i + 1).Style.Font.FontColor = XLColor.White;
        }

        int row = hRow + 1, num = 0;
        foreach (var e in entries)
        {
            num++;
            ws.Cell(row, 1).Value  = num;
            ws.Cell(row, 2).Value  = e.Date.ToString("yyyy-MM-dd");
            ws.Cell(row, 3).Value  = e.SourceType == "DeliveryNote" ? (isAr ? "إشعار تسليم" : "DN") : (isAr ? "سند قبض" : "RCP");
            ws.Cell(row, 4).Value  = e.Reference;
            ws.Cell(row, 5).Value  = e.CarrierName ?? "";
            ws.Cell(row, 6).Value  = e.VehiclePlate ?? "";
            ws.Cell(row, 7).Value  = e.MaterialType ?? "";
            ws.Cell(row, 8).Value  = e.Weight ?? 0;
            ws.Cell(row, 9).Value  = e.UnitPrice ?? 0;
            ws.Cell(row, 10).Value = e.BeforeTax ?? 0;
            ws.Cell(row, 11).Value = e.Vat ?? 0;
            ws.Cell(row, 12).Value = e.Debit;
            ws.Cell(row, 13).Value = e.Credit;
            ws.Cell(row, 14).Value = e.Balance;
            if (row % 2 == 0) ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8fafc");
            row++;
        }

        var totalDebit  = entries.Sum(e => e.Debit);
        var totalCredit = entries.Sum(e => e.Credit);
        var net = totalDebit - totalCredit;
        ws.Cell(row, 1).Value  = isAr ? "الإجمالي" : "Total";
        ws.Cell(row, 12).Value = totalDebit;
        ws.Cell(row, 13).Value = totalCredit;
        ws.Cell(row, 14).Value = net;
        ws.Row(row).Style.Font.Bold = true;
        ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"AccountStatement_{entityName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportAccountPdf(Guid customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var isAr       = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var entries    = await BuildCustomerEntries(customerId, dateFrom, dateTo);
        var customer   = (await _customerService.GetAllAsync()).FirstOrDefault(c => c.Id == customerId);
        var entityName  = customer?.Name ?? "";
        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";
        var totalDebit  = entries.Sum(e => e.Debit);
        var totalCredit = entries.Sum(e => e.Credit);
        var net         = totalDebit - totalCredit;

        var colHeaders = isAr
            ? new[] { "#","التاريخ","النوع","المرجع","الناقل","اللوحة","المادة","الوزن","سعر البيع","قبل الضريبة","الضريبة","مدين","دائن","الرصيد" }
            : new[] { "#","Date","Type","Reference","Carrier","Plate","Material","Weight","Unit Price","Before Tax","VAT","Debit","Credit","Balance" };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Arial"));

            page.Header().Column(col =>
            {
                col.Item().AlignCenter().Text(isAr ? "كشف حساب العميل" : "Customer Account Statement").FontSize(16).Bold();
                col.Item().PaddingTop(4).Row(r =>
                {
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"{(isAr ? "الشركة" : "Company")}: {companyName}").Bold();
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().Text($"{(isAr ? "الرقم الضريبي للشركة" : "Company Tax #")}: {companyTax}");
                    });
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"{(isAr ? "العميل" : "Customer")}: {entityName}").Bold();
                        if (!string.IsNullOrEmpty(customer?.TaxId))
                            c.Item().Text($"{(isAr ? "الرقم الضريبي" : "Tax ID")}: {customer.TaxId}");
                    });
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"{(isAr ? "من" : "From")}: {dateFrom?.ToString("yyyy-MM-dd") ?? "—"}");
                        c.Item().Text($"{(isAr ? "إلى" : "To")}: {dateTo?.ToString("yyyy-MM-dd") ?? "—"}");
                        c.Item().Text($"{(isAr ? "تاريخ الطباعة" : "Printed")}: {DateTime.Now:yyyy-MM-dd}");
                    });
                });
                col.Item().PaddingTop(6).LineHorizontal(2).LineColor(Colors.Blue.Darken4);
            });

            page.Content().PaddingTop(8).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(18); c.ConstantColumn(52); c.ConstantColumn(24);
                    c.RelativeColumn(2);  c.RelativeColumn(2);  c.ConstantColumn(42);
                    c.RelativeColumn(1.5f); c.ConstantColumn(38); c.ConstantColumn(38);
                    c.ConstantColumn(42); c.ConstantColumn(36); c.ConstantColumn(46);
                    c.ConstantColumn(46); c.ConstantColumn(50);
                });

                table.Header(h =>
                {
                    foreach (var t in colHeaders)
                        h.Cell().Background(Colors.Blue.Darken4).Padding(3).Text(t).FontColor(Colors.White).Bold().FontSize(7);
                });

                int num = 0;
                foreach (var e in entries)
                {
                    num++;
                    var bg = num % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                    table.Cell().Background(bg).Padding(3).Text(num.ToString()).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.Date.ToString("yyyy-MM-dd")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.SourceType == "DeliveryNote" ? (isAr ? "إشعار تسليم" : "DN") : (isAr ? "سند قبض" : "RCP")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.Reference).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.CarrierName ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.VehiclePlate ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.MaterialType ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Weight.HasValue ? e.Weight.Value.ToString("N3") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.UnitPrice.HasValue ? e.UnitPrice.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.BeforeTax.HasValue ? e.BeforeTax.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Vat.HasValue ? e.Vat.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Debit > 0 ? e.Debit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Credit > 0 ? e.Credit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Balance.ToString("N2")).FontSize(7).Bold();
                }

                table.Cell().ColumnSpan(11).Background(Colors.Yellow.Lighten3).Padding(3).Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(7);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(3).AlignRight().Text(totalDebit.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(3).AlignRight().Text(totalCredit.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(3).AlignRight().Text(net.ToString("N2")).Bold().FontSize(7);
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                x.Span(isAr ? " من " : " of "); x.TotalPages();
            });
        }));

        return File(pdf.GeneratePdf(), "application/pdf",
            $"AccountStatement_{entityName}_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportVendorAccountExcel(Guid vendorId, DateTime? dateFrom, DateTime? dateTo)
    {
        var isAr       = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var entries    = await BuildVendorEntries(vendorId, dateFrom, dateTo);
        var vendor     = (await _vendorService.GetAllAsync()).FirstOrDefault(v => v.Id == vendorId);
        var entityName  = vendor?.Name ?? vendorId.ToString();
        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(isAr ? "كشف حساب المورد" : "Vendor Account Statement");
        ws.RightToLeft = isAr;

        ws.Cell(1, 1).Value = companyName;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = $"{(isAr ? "المورد" : "Vendor")}: {entityName}";
        if (!string.IsNullOrEmpty(vendor?.TaxId))
            ws.Cell(3, 1).Value = $"{(isAr ? "الرقم الضريبي" : "Tax ID")}: {vendor.TaxId}";
        if (!string.IsNullOrEmpty(companyTax))
            ws.Cell(3, 2).Value = $"{(isAr ? "الرقم الضريبي للشركة" : "Company Tax #")}: {companyTax}";
        ws.Cell(4, 1).Value = $"{(isAr ? "الفترة" : "Period")}: {dateFrom?.ToString("yyyy-MM-dd") ?? "—"} → {dateTo?.ToString("yyyy-MM-dd") ?? "—"}";
        ws.Cell(5, 1).Value = $"{(isAr ? "تاريخ الطباعة" : "Printed")}: {DateTime.Now:yyyy-MM-dd HH:mm}";

        int hRow = 7;
        var headers = isAr
            ? new[] { "#", "التاريخ", "النوع", "المرجع", "الناقل", "اللوحة", "المادة", "الوزن", "سعر الشراء", "قبل الضريبة", "الضريبة", "مدين", "دائن", "الرصيد" }
            : new[] { "#", "Date", "Type", "Reference", "Carrier", "Plate", "Material", "Weight", "Unit Price", "Before Tax", "VAT", "Debit", "Credit", "Balance" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(hRow, i + 1).Value = headers[i];
            ws.Cell(hRow, i + 1).Style.Font.Bold = true;
            ws.Cell(hRow, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#92400e");
            ws.Cell(hRow, i + 1).Style.Font.FontColor = XLColor.White;
        }

        int row = hRow + 1, num = 0;
        foreach (var e in entries)
        {
            num++;
            ws.Cell(row, 1).Value  = num;
            ws.Cell(row, 2).Value  = e.Date.ToString("yyyy-MM-dd");
            ws.Cell(row, 3).Value  = e.SourceType == "VendorReceipt" ? (isAr ? "سند استلام" : "RV") : (isAr ? "سند صرف" : "VPM");
            ws.Cell(row, 4).Value  = e.Reference;
            ws.Cell(row, 5).Value  = e.CarrierName ?? "";
            ws.Cell(row, 6).Value  = e.VehiclePlate ?? "";
            ws.Cell(row, 7).Value  = e.MaterialType ?? "";
            ws.Cell(row, 8).Value  = e.Weight ?? 0;
            ws.Cell(row, 9).Value  = e.UnitPrice ?? 0;
            ws.Cell(row, 10).Value = e.BeforeTax ?? 0;
            ws.Cell(row, 11).Value = e.Vat ?? 0;
            ws.Cell(row, 12).Value = e.Debit;
            ws.Cell(row, 13).Value = e.Credit;
            ws.Cell(row, 14).Value = e.Balance;
            if (row % 2 == 0) ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fffbf5");
            row++;
        }

        var totalDebit  = entries.Sum(e => e.Debit);
        var totalCredit = entries.Sum(e => e.Credit);
        ws.Cell(row, 1).Value  = isAr ? "الإجمالي" : "Total";
        ws.Cell(row, 12).Value = totalDebit;
        ws.Cell(row, 13).Value = totalCredit;
        ws.Cell(row, 14).Value = totalCredit - totalDebit;
        ws.Row(row).Style.Font.Bold = true;
        ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"VendorAccountStatement_{entityName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportVendorAccountPdf(Guid vendorId, DateTime? dateFrom, DateTime? dateTo)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var isAr        = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var entries     = await BuildVendorEntries(vendorId, dateFrom, dateTo);
        var vendor      = (await _vendorService.GetAllAsync()).FirstOrDefault(v => v.Id == vendorId);
        var entityName  = vendor?.Name ?? "";
        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";
        var totalDebit  = entries.Sum(e => e.Debit);
        var totalCredit = entries.Sum(e => e.Credit);
        var net         = totalCredit - totalDebit;

        var colHeaders = isAr
            ? new[] { "#","التاريخ","النوع","المرجع","الناقل","اللوحة","المادة","الوزن","سعر الشراء","قبل الضريبة","الضريبة","مدين","دائن","الرصيد" }
            : new[] { "#","Date","Type","Reference","Carrier","Plate","Material","Weight","Unit Price","Before Tax","VAT","Debit","Credit","Balance" };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Arial"));

            page.Header().Column(col =>
            {
                col.Item().AlignCenter().Text(isAr ? "كشف حساب المورد" : "Vendor Account Statement").FontSize(16).Bold();
                col.Item().PaddingTop(4).Row(r =>
                {
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"{(isAr ? "الشركة" : "Company")}: {companyName}").Bold();
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().Text($"{(isAr ? "الرقم الضريبي للشركة" : "Company Tax #")}: {companyTax}");
                    });
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"{(isAr ? "المورد" : "Vendor")}: {entityName}").Bold();
                        if (!string.IsNullOrEmpty(vendor?.TaxId))
                            c.Item().Text($"{(isAr ? "الرقم الضريبي" : "Tax ID")}: {vendor.TaxId}");
                    });
                    r.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"{(isAr ? "من" : "From")}: {dateFrom?.ToString("yyyy-MM-dd") ?? "—"}");
                        c.Item().Text($"{(isAr ? "إلى" : "To")}: {dateTo?.ToString("yyyy-MM-dd") ?? "—"}");
                        c.Item().Text($"{(isAr ? "تاريخ الطباعة" : "Printed")}: {DateTime.Now:yyyy-MM-dd}");
                    });
                });
                col.Item().PaddingTop(6).LineHorizontal(2).LineColor(Colors.Orange.Darken2);
            });

            page.Content().PaddingTop(8).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(18); c.ConstantColumn(52); c.ConstantColumn(24);
                    c.RelativeColumn(2);  c.RelativeColumn(2);  c.ConstantColumn(42);
                    c.RelativeColumn(1.5f); c.ConstantColumn(38); c.ConstantColumn(38);
                    c.ConstantColumn(42); c.ConstantColumn(36); c.ConstantColumn(46);
                    c.ConstantColumn(46); c.ConstantColumn(50);
                });

                table.Header(h =>
                {
                    foreach (var t in colHeaders)
                        h.Cell().Background(Colors.Orange.Darken4).Padding(3).Text(t).FontColor(Colors.White).Bold().FontSize(7);
                });

                int num = 0;
                foreach (var e in entries)
                {
                    num++;
                    var bg = num % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                    table.Cell().Background(bg).Padding(3).Text(num.ToString()).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.Date.ToString("yyyy-MM-dd")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.SourceType == "VendorReceipt" ? (isAr ? "سند استلام" : "RV") : (isAr ? "سند صرف" : "VPM")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.Reference).FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.CarrierName ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.VehiclePlate ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).Text(e.MaterialType ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Weight.HasValue ? e.Weight.Value.ToString("N3") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.UnitPrice.HasValue ? e.UnitPrice.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.BeforeTax.HasValue ? e.BeforeTax.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Vat.HasValue ? e.Vat.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Debit > 0 ? e.Debit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Credit > 0 ? e.Credit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().Text(e.Balance.ToString("N2")).FontSize(7).Bold();
                }

                table.Cell().ColumnSpan(11).Background(Colors.Yellow.Lighten3).Padding(3).Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(7);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(3).AlignRight().Text(totalDebit.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(3).AlignRight().Text(totalCredit.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Yellow.Lighten3).Padding(3).AlignRight().Text(net.ToString("N2")).Bold().FontSize(7);
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                x.Span(isAr ? " من " : " of "); x.TotalPages();
            });
        }));

        return File(pdf.GeneratePdf(), "application/pdf",
            $"VendorAccountStatement_{entityName}_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private async Task<List<AccountEntryVm>> BuildCustomerEntries(Guid customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CustomerId = customerId, InvoiceType = InvoiceType.Customer,
            DateFrom = dateFrom, DateTo = dateTo
        });
        var receipts = await _receiptService.GetByCustomerAsync(customerId);
        if (dateFrom.HasValue) receipts = receipts.Where(r => r.Date >= dateFrom).ToList();
        if (dateTo.HasValue)   receipts = receipts.Where(r => r.Date <= dateTo).ToList();

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date = i.InvoiceDate, Description = $"DN — {i.InvoiceNumber}", Reference = i.InvoiceNumber,
            Debit = i.TotalAfterTax, Credit = 0, SourceType = "DeliveryNote", SourceId = i.Id,
            CarrierName = i.CarrierName, VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay, Weight = i.Weight,
            UnitPrice = i.UnitPrice, BeforeTax = i.Total, Vat = i.Tax
        })
        .Concat(receipts.Select(r => new AccountEntryVm
        {
            Date = r.Date, Description = $"RCP — {r.ReferenceNumber}", Reference = r.ReferenceNumber,
            Debit = 0, Credit = r.Amount, SourceType = "CashReceipt", SourceId = r.Id
        }))
        .OrderBy(e => e.Date).ThenBy(e => e.SourceType).ToList();

        decimal running = 0;
        foreach (var e in entries) { running += e.Debit - e.Credit; e.Balance = running; }
        return entries;
    }

    private async Task<List<AccountEntryVm>> BuildVendorEntries(Guid vendorId, DateTime? dateFrom, DateTime? dateTo)
    {
        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            VendorId = vendorId, InvoiceType = InvoiceType.Vendor,
            DateFrom = dateFrom, DateTo = dateTo
        });
        var payments = await _vendorPaymentService.GetByVendorAsync(vendorId);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date >= dateFrom).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date <= dateTo).ToList();

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date = i.InvoiceDate, Description = $"RV — {i.InvoiceNumber}", Reference = i.InvoiceNumber,
            Debit = 0, Credit = i.TotalAfterTax, SourceType = "VendorReceipt", SourceId = i.Id,
            CarrierName = i.CarrierName, VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay, Weight = i.Weight,
            UnitPrice = i.UnitPrice, BeforeTax = i.Total, Vat = i.Tax
        })
        .Concat(payments.Select(p => new AccountEntryVm
        {
            Date = p.Date, Description = $"VPM — {p.ReferenceNumber}", Reference = p.ReferenceNumber,
            Debit = p.Amount, Credit = 0, SourceType = "VendorPayment", SourceId = p.Id
        }))
        .OrderBy(e => e.Date).ThenBy(e => e.SourceType).ToList();

        decimal running = 0;
        foreach (var e in entries) { running += e.Credit - e.Debit; e.Balance = running; }
        return entries;
    }
}

public class AccountEntryVm
{
    public DateTime Date        { get; set; }
    public string Description   { get; set; } = string.Empty;
    public string Reference     { get; set; } = string.Empty;
    public decimal Debit        { get; set; }
    public decimal Credit       { get; set; }
    public decimal Balance      { get; set; }
    public string SourceType    { get; set; } = string.Empty;
    public Guid SourceId        { get; set; }

    // Populated for DeliveryNote / VendorReceipt rows
    public string? CarrierName    { get; set; }
    public string? VehiclePlate   { get; set; }
    public string? MaterialType   { get; set; }
    public decimal? Weight        { get; set; }
    public decimal? UnitPrice     { get; set; }
    public decimal? BeforeTax     { get; set; }
    public decimal? Vat           { get; set; }
}
