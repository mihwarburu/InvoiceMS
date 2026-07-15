using InvoiceMS.Application.DTOs.CashReceipt;
using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.DTOs.VendorPayment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VouchersController : Controller
{
    private readonly IInvoiceService        _invoiceService;
    private readonly ICustomerService       _customerService;
    private readonly ICashReceiptService    _receiptService;
    private readonly IVendorService         _vendorService;
    private readonly IVendorPaymentService  _vendorPaymentService;

    public VouchersController(
        IInvoiceService       invoiceService,
        ICustomerService      customerService,
        ICashReceiptService   receiptService,
        IVendorService        vendorService,
        IVendorPaymentService vendorPaymentService)
    {
        _invoiceService       = invoiceService;
        _customerService      = customerService;
        _receiptService       = receiptService;
        _vendorService        = vendorService;
        _vendorPaymentService = vendorPaymentService;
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
            Date        = i.InvoiceDate,
            Description = $"Receipt Voucher — {i.InvoiceNumber}",
            Reference   = i.InvoiceNumber,
            Debit       = 0,
            Credit      = i.TotalAfterTax,
            SourceType  = "VendorReceipt",
            SourceId    = i.Id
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
