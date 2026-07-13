using InvoiceMS.Application.DTOs.CashReceipt;
using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VouchersController : Controller
{
    private readonly IInvoiceService      _invoiceService;
    private readonly ICustomerService     _customerService;
    private readonly ICashReceiptService  _receiptService;

    public VouchersController(
        IInvoiceService     invoiceService,
        ICustomerService    customerService,
        ICashReceiptService receiptService)
    {
        _invoiceService  = invoiceService;
        _customerService = customerService;
        _receiptService  = receiptService;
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
            Date        = i.InvoiceDate,
            Description = $"Delivery Note — {i.InvoiceNumber}",
            Reference   = i.InvoiceNumber,
            Debit       = i.TotalAfterTax,
            Credit      = 0,
            SourceType  = "DeliveryNote",
            SourceId    = i.Id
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
}
