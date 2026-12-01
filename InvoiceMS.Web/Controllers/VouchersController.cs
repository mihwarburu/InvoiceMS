using System.Security.Claims;
using ClosedXML.Excel;
using InvoiceMS.Application.Constants;
using InvoiceMS.Application.DTOs.CarrierPayment;
using InvoiceMS.Application.DTOs.CashReceipt;
using InvoiceMS.Application.DTOs.EquipmentCompanyPayment;
using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.DTOs.VendorPayment;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Application.DTOs.Employee;
using InvoiceMS.Web.Extensions;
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
    private readonly IInvoiceService                  _invoiceService;
    private readonly ICustomerService                 _customerService;
    private readonly ICashReceiptService              _receiptService;
    private readonly IVendorService                   _vendorService;
    private readonly IVendorPaymentService            _vendorPaymentService;
    private readonly ICarrierService                  _carrierService;
    private readonly ICarrierPaymentService           _carrierPaymentService;
    private readonly IEquipmentCompanyService         _eqCompanyService;
    private readonly IEquipmentCompanyPaymentService  _eqCompanyPaymentService;
    private readonly IEquipmentCardService            _eqCardService;
    private readonly IEmployeeService                 _employeeService;
    private readonly IConfiguration                   _config;
    private readonly IWebHostEnvironment              _env;
    private readonly IAuditService                    _audit;

    public VouchersController(
        IInvoiceService                 invoiceService,
        ICustomerService                customerService,
        ICashReceiptService             receiptService,
        IVendorService                  vendorService,
        IVendorPaymentService           vendorPaymentService,
        ICarrierService                 carrierService,
        ICarrierPaymentService          carrierPaymentService,
        IEquipmentCompanyService        eqCompanyService,
        IEquipmentCompanyPaymentService eqCompanyPaymentService,
        IEquipmentCardService           eqCardService,
        IEmployeeService                employeeService,
        IConfiguration                  config,
        IWebHostEnvironment             env,
        IAuditService                   audit)
    {
        _invoiceService          = invoiceService;
        _customerService         = customerService;
        _receiptService          = receiptService;
        _vendorService           = vendorService;
        _vendorPaymentService    = vendorPaymentService;
        _carrierService          = carrierService;
        _carrierPaymentService   = carrierPaymentService;
        _eqCompanyService        = eqCompanyService;
        _eqCompanyPaymentService = eqCompanyPaymentService;
        _eqCardService           = eqCardService;
        _employeeService         = employeeService;
        _config                  = config;
        _env                     = env;
        _audit                   = audit;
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

    private const int CustomerIndexPageSize = 20;

    public async Task<IActionResult> Index(Guid? customerId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers          = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.DateFrom           = dateFrom;
        ViewBag.DateTo             = dateTo;
        ViewBag.SelectedCustomer   = customerId.HasValue ? customers.FirstOrDefault(c => c.Id == customerId) : null;

        var all = (await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CustomerId  = customerId,
            InvoiceType = InvoiceType.Customer,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        })).Where(i => i.MaterialType != InvoiceMS.Domain.Enums.MaterialType.Block).ToList();

        ViewBag.TotalWeight    = all.Sum(i => i.Weight);
        ViewBag.TotalBeforeTax = all.Sum(i => i.Total);
        ViewBag.TotalVat       = all.Sum(i => i.Tax);
        ViewBag.CustomerTotal  = all.Sum(i => i.TotalAfterTax);

        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)CustomerIndexPageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * CustomerIndexPageSize).Take(CustomerIndexPageSize).ToList());
    }

    // Printable Delivery Note
    public async Task<IActionResult> Generate(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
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

    private const int ReceiptPageSize = 20;

    public async Task<IActionResult> Receipts(Guid? customerId, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers          = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.SelectedCustomer   = customerId.HasValue ? customers.FirstOrDefault(c => c.Id == customerId) : null;

        var totalCount = await _receiptService.CountAsync(customerId);
        var totalPages = (int)Math.Ceiling(totalCount / (double)ReceiptPageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

        var receipts = customerId.HasValue
            ? await _receiptService.GetByCustomerAsync(customerId.Value, page)
            : await _receiptService.GetAllAsync(page);

        ViewBag.TotalPaid  = await _receiptService.SumAmountAsync(customerId);
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;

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
        if (!User.HasPermission(Permissions.Vouchers.Add)) return Forbid();
        if (dto.Date.Date > DateTime.Today)
            ModelState.AddModelError("Date", "Date cannot be in the future.");
        if (dto.Amount <= 0)
            ModelState.AddModelError("Amount", "Amount must be greater than zero.");

        if (!ModelState.IsValid)
        {
            var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = errors;
            return RedirectToAction(nameof(Receipts), new { customerId = dto.CustomerId });
        }

        var receipt = await _receiptService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "CashReceipt", receipt.Id.ToString(),
            $"{receipt.ReferenceNumber} — {receipt.CustomerName} — {receipt.Amount:N2} SAR");
        TempData["Success"] = "Cash receipt saved.";
        return RedirectToAction(nameof(Receipts), new { customerId = dto.CustomerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditReceipt(Guid id, Guid customerId, CreateCashReceiptDto dto)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        dto.CustomerId = customerId;
        await _receiptService.UpdateAsync(id, dto);
        TempData["Success"] = "Receipt voucher updated.";
        return RedirectToAction(nameof(Receipts), new { customerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReceipt(Guid id, Guid customerId)
    {
        if (!User.HasPermission(Permissions.Vouchers.Delete)) return Forbid();
        await _receiptService.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Deleted", "CashReceipt", id.ToString(), id.ToString());
        TempData["Success"] = "Receipt deleted.";
        return RedirectToAction(nameof(Receipts), new { customerId });
    }

    // Printable Cash Receipt Voucher
    public async Task<IActionResult> PrintReceipt(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var receipt = await _receiptService.GetByIdAsync(id);
        if (receipt == null) return NotFound();
        return View(receipt);
    }

    // ── Account Statement (Debit / Credit) ────────────────────────────────────

    public async Task<IActionResult> Account(Guid? customerId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        SetCompanyViewBag();
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers          = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.DateFrom           = dateFrom;
        ViewBag.DateTo             = dateTo;

        if (!customerId.HasValue)
            return View(new List<AccountEntryVm>());

        var selCustomer = customers.FirstOrDefault(c => c.Id == customerId);
        ViewBag.SelectedCustomer = selCustomer;

        // ── Opening balance ─────────────────────────────────────────────────────
        decimal storedOb = selCustomer?.OpeningBalance ?? 0m;

        // Auto: if a start date is set, sum all transactions strictly before it
        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            var preInvoices = (await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                CustomerId  = customerId,
                InvoiceType = InvoiceType.Customer,
                DateTo      = dateFrom.Value.AddDays(-1)
            })).Where(i => i.InvoiceType == InvoiceType.Customer).ToList();
            var allReceipts = await _receiptService.GetByCustomerAsync(customerId.Value);
            var preReceipts = allReceipts.Where(r => r.Date < dateFrom.Value);
            autoOb = preInvoices.Sum(i => i.TotalAfterTax) - preReceipts.Sum(r => r.Amount);
        }

        decimal effectiveOb = storedOb + autoOb;
        ViewBag.StoredOpeningBalance    = storedOb;
        ViewBag.EffectiveOpeningBalance = effectiveOb;

        // ── Period transactions ──────────────────────────────────────────────────
        var invoices = (await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CustomerId  = customerId,
            InvoiceType = InvoiceType.Customer,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        })).Where(i => i.InvoiceType == InvoiceType.Customer).ToList();

        var receipts = await _receiptService.GetByCustomerAsync(customerId.Value);
        if (dateFrom.HasValue) receipts = receipts.Where(r => r.Date >= dateFrom).ToList();
        if (dateTo.HasValue)   receipts = receipts.Where(r => r.Date <= dateTo).ToList();

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date            = i.InvoiceDate,
            Description     = $"Delivery Note — {i.InvoiceNumber}",
            Reference       = i.InvoiceNumber,
            Debit           = i.TotalAfterTax,
            Credit          = 0,
            SourceType      = "DeliveryNote",
            SourceId        = i.Id,
            CarrierName     = i.CarrierName,
            VehiclePlate    = i.CarrierVehicleNumber,
            MaterialType    = i.MaterialTypeDisplay,
            DestinationName = i.DestinationName,
            Weight          = i.Weight,
            UnitPrice       = i.UnitPrice,
            BeforeTax       = i.Total,
            Vat             = i.Tax,
            IsMatched       = i.Status == InvoiceStatus.Matched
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

        // Sort newest-first for display, then compute running balance bottom-up
        // so each row shows the cumulative balance after that transaction in time.
        entries = entries
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.SourceType)
            .ToList();

        decimal running = effectiveOb + entries.Sum(e => e.Debit - e.Credit);
        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].Balance = running;
            running -= entries[i].Debit - entries[i].Credit;
        }

        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.NetBalance  = effectiveOb + (decimal)ViewBag.TotalDebit - (decimal)ViewBag.TotalCredit;

        // Sand invoices for same customer + same date range → added to closing balance
        var sandInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CustomerId  = customerId,
            InvoiceType = InvoiceType.SandCustomer,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });
        decimal sandTotal = sandInvoices.Sum(i => i.TotalAfterTax);
        ViewBag.SandInvoicesTotal = sandTotal;
        ViewBag.CombinedBalance   = (decimal)ViewBag.NetBalance + sandTotal;

        const int acctPageSize = 20;
        int acctTotal  = entries.Count;
        int acctPages  = Math.Max(1, (int)Math.Ceiling(acctTotal / (double)acctPageSize));
        page = Math.Max(1, Math.Min(page, acctPages));

        decimal acctPageOb = effectiveOb;
        if (page > 1)
            acctPageOb = entries[(page - 1) * acctPageSize - 1].Balance;

        ViewBag.Page               = page;
        ViewBag.TotalPages         = acctPages;
        ViewBag.TotalCount         = acctTotal;
        ViewBag.FirstRowNum        = (page - 1) * acctPageSize + 1;
        ViewBag.PageOpeningBalance = acctPageOb;

        return View(entries.Skip((page - 1) * acctPageSize).Take(acctPageSize).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCustomerOpeningBalance(Guid customerId, decimal openingBalance,
        string? balanceType, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        var signed = balanceType == "Credit" ? -Math.Abs(openingBalance) : Math.Abs(openingBalance);
        await _customerService.SetOpeningBalanceAsync(customerId, signed);
        return RedirectToAction("Account", new { customerId, dateFrom, dateTo });
    }

    // ── Customer Balances ────────────────────────────────────────────────────────

    public async Task<IActionResult> CustomerBalances()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var customers   = await _customerService.GetAllAsync();
        var allInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Customer });
        var allReceipts = await _receiptService.GetAllAsync();

        var invoicesByCustomer = allInvoices.GroupBy(i => i.CustomerId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax));
        var receiptsByCustomer = allReceipts.GroupBy(r => r.CustomerId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));

        var rows = customers.Select(c =>
        {
            var ob            = c.OpeningBalance;
            var totalInvoices = invoicesByCustomer.GetValueOrDefault(c.Id, 0m);
            var totalPaid     = receiptsByCustomer.GetValueOrDefault(c.Id, 0m);
            return new CustomerBalanceVm
            {
                CustomerId    = c.Id,
                CustomerName  = c.Name,
                OpeningBalance = ob,
                TotalInvoices = totalInvoices,
                TotalPaid     = totalPaid,
                Balance       = ob + totalInvoices - totalPaid
            };
        })
        .OrderByDescending(r => r.Balance)
        .ToList();

        return View(rows);
    }

    // ── Vendor Receipt Vouchers (from vendor invoices) ─────────────────────────

    public async Task<IActionResult> VendorBalances()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var vendors      = await _vendorService.GetAllAsync();
        var allInvoices  = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Vendor });
        var allPayments  = await _vendorPaymentService.GetAllAsync();

        var invoicesByVendor  = allInvoices.GroupBy(i => i.VendorId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0)));
        var paymentsByVendor  = allPayments.GroupBy(p => p.VendorId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var rows = vendors.Select(v =>
        {
            var ob            = v.OpeningBalance;
            var totalInvoices = invoicesByVendor.GetValueOrDefault(v.Id, 0m);
            var totalPaid     = paymentsByVendor.GetValueOrDefault(v.Id, 0m);
            return new VendorBalanceVm
            {
                VendorId       = v.Id,
                VendorName     = v.Name,
                OpeningBalance = ob,
                TotalInvoices  = totalInvoices,
                TotalPaid      = totalPaid,
                Balance        = -ob + totalInvoices - totalPaid
            };
        })
        .OrderByDescending(r => r.Balance)
        .ToList();

        var companies       = await _eqCompanyService.GetAllAsync();
        var allEqPayments   = await _eqCompanyPaymentService.GetAllAsync();

        var eqPaymentsByCompany = allEqPayments.GroupBy(p => p.EquipmentCompanyId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var companyCardTotals = new Dictionary<Guid, (decimal BeforeTax, decimal AfterTax)>();
        foreach (var company in companies)
        {
            var (netAmount, totalDue) = await _eqCardService.GetTotalsByCompanyAsync(company.Id);
            companyCardTotals[company.Id] = (netAmount, totalDue);
        }

        var eqRows = companies.Select(c =>
        {
            var ob                  = c.PreviousBalance;
            var (beforeTax, afterTax) = companyCardTotals.GetValueOrDefault(c.Id, (0m, 0m));
            var totalCards          = c.UseAfterTax ? afterTax : beforeTax;
            var totalPaid           = eqPaymentsByCompany.GetValueOrDefault(c.Id, 0m);
            return new EquipmentCompanyBalanceVm
            {
                CompanyId      = c.Id,
                CompanyName    = c.Name,
                OpeningBalance = ob,
                TotalCards     = totalCards,
                TotalPaid      = totalPaid,
                Balance        = ob + totalCards - totalPaid,
                UseAfterTax    = c.UseAfterTax
            };
        })
        .OrderByDescending(r => r.Balance)
        .ToList();

        ViewBag.EquipmentCompanies = eqRows;

        return View(rows);
    }

    private const int VendorIndexPageSize = 20;

    public async Task<IActionResult> VendorIndex(Guid? vendorId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors          = vendors;
        ViewBag.SelectedVendorId = vendorId;
        ViewBag.DateFrom         = dateFrom;
        ViewBag.DateTo           = dateTo;
        ViewBag.SelectedVendor   = vendorId.HasValue ? vendors.FirstOrDefault(v => v.Id == vendorId) : null;

        var all = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            VendorId    = vendorId,
            InvoiceType = InvoiceType.Vendor,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        ViewBag.TotalWeight    = all.Sum(i => i.Weight);
        ViewBag.TotalBeforeTax = all.Sum(i => i.Total);
        ViewBag.TotalVat       = all.Sum(i => i.Tax);
        ViewBag.VendorTotal    = all.Sum(i => i.TotalAfterTax);

        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)VendorIndexPageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));

        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * VendorIndexPageSize).Take(VendorIndexPageSize).ToList());
    }

    // Printable Receipt Voucher from vendor invoice
    public async Task<IActionResult> VendorReceipt(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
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

    private const int VendorPaymentPageSize = 20;

    public async Task<IActionResult> VendorPayments(Guid? vendorId, Guid? ecCompanyId, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var vendors   = await _vendorService.GetAllAsync();
        var companies = await _eqCompanyService.GetAllAsync();

        var selVendor  = vendorId.HasValue    ? vendors.FirstOrDefault(v => v.Id == vendorId)    : null;
        var selCompany = ecCompanyId.HasValue ? companies.FirstOrDefault(c => c.Id == ecCompanyId) : null;

        ViewBag.Vendors             = vendors;
        ViewBag.Companies           = companies;
        ViewBag.SelectedVendorId    = vendorId;
        ViewBag.SelectedEcCompanyId = ecCompanyId;
        ViewBag.SelectedVendor      = selVendor;
        ViewBag.SelectedCompany     = selCompany;

        List<PaymentRowVm> rows;
        decimal totalPaid;
        int totalCount, totalPages;

        if (vendorId.HasValue)
        {
            totalCount = await _vendorPaymentService.CountAsync(vendorId);
            totalPages = (int)Math.Ceiling(totalCount / (double)VendorPaymentPageSize);
            page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));
            var vp = await _vendorPaymentService.GetByVendorAsync(vendorId.Value, page);
            rows      = vp.Select(p => new PaymentRowVm
            {
                Id = p.Id, ReferenceNumber = p.ReferenceNumber, Date = p.Date,
                EntityName = p.VendorName, EntityId = p.VendorId, RowType = "Vendor",
                PaymentMethod = p.PaymentMethod, BankName = p.BankName, Amount = p.Amount, Notes = p.Notes
            }).ToList();
            totalPaid = await _vendorPaymentService.SumAmountAsync(vendorId);
            ViewBag.NewPayment = new CreateVendorPaymentDto { VendorId = vendorId.Value, Date = DateTime.Today };
        }
        else if (ecCompanyId.HasValue)
        {
            totalCount = await _eqCompanyPaymentService.CountAsync(ecCompanyId);
            totalPages = (int)Math.Ceiling(totalCount / (double)VendorPaymentPageSize);
            page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));
            var ep = await _eqCompanyPaymentService.GetByCompanyAsync(ecCompanyId.Value, page);
            rows      = ep.Select(p => new PaymentRowVm
            {
                Id = p.Id, ReferenceNumber = p.ReferenceNumber, Date = p.Date,
                EntityName = p.EquipmentCompanyName, EntityId = p.EquipmentCompanyId, RowType = "Equipment",
                PaymentMethod = p.PaymentMethod, BankName = p.BankName, Amount = p.Amount, Notes = p.Notes
            }).ToList();
            totalPaid = await _eqCompanyPaymentService.SumAmountAsync(ecCompanyId);
            ViewBag.NewPayment = new CreateEquipmentCompanyPaymentDto { EquipmentCompanyId = ecCompanyId.Value, Date = DateTime.Today };
            totalCount = rows.Count; totalPages = 1;
        }
        else
        {
            // Combined: all vendor + all equipment company payments sorted by date
            var allVp = await _vendorPaymentService.GetAllAsync(0);
            var allEp = await _eqCompanyPaymentService.GetAllAsync(0);
            var vendorRows = allVp.Select(p => new PaymentRowVm
            {
                Id = p.Id, ReferenceNumber = p.ReferenceNumber, Date = p.Date,
                EntityName = p.VendorName, EntityId = p.VendorId, RowType = "Vendor",
                PaymentMethod = p.PaymentMethod, BankName = p.BankName, Amount = p.Amount, Notes = p.Notes
            });
            var ecRows = allEp.Select(p => new PaymentRowVm
            {
                Id = p.Id, ReferenceNumber = p.ReferenceNumber, Date = p.Date,
                EntityName = p.EquipmentCompanyName, EntityId = p.EquipmentCompanyId, RowType = "Equipment",
                PaymentMethod = p.PaymentMethod, BankName = p.BankName, Amount = p.Amount, Notes = p.Notes
            });
            rows       = vendorRows.Concat(ecRows).OrderByDescending(r => r.Date).ToList();
            totalPaid  = rows.Sum(r => r.Amount);
            totalCount = rows.Count;
            totalPages = 1;
        }

        ViewBag.TotalPaid  = totalPaid;
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;

        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVendorPayment(CreateVendorPaymentDto dto)
    {
        if (!User.HasPermission(Permissions.Vouchers.Add)) return Forbid();
        if (dto.Date.Date > DateTime.Today)
            ModelState.AddModelError("Date", "Date cannot be in the future.");
        if (dto.Amount <= 0)
            ModelState.AddModelError("Amount", "Amount must be greater than zero.");

        if (!ModelState.IsValid)
        {
            var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = errors;
            return RedirectToAction(nameof(VendorPayments), new { vendorId = dto.VendorId });
        }

        var vpmt = await _vendorPaymentService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "VendorPayment", vpmt.Id.ToString(),
            $"{vpmt.ReferenceNumber} — {vpmt.VendorName} — {vpmt.Amount:N2} SAR");
        TempData["Success"] = "Payment voucher saved.";
        return RedirectToAction(nameof(VendorPayments), new { vendorId = dto.VendorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVendorPayment(Guid id, Guid vendorId, CreateVendorPaymentDto dto)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        dto.VendorId = vendorId;
        await _vendorPaymentService.UpdateAsync(id, dto);
        TempData["Success"] = "Payment voucher updated.";
        return RedirectToAction(nameof(VendorPayments), new { vendorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEquipmentCompanyPayment(Guid id, Guid companyId, CreateEquipmentCompanyPaymentDto dto)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        dto.EquipmentCompanyId = companyId;
        await _eqCompanyPaymentService.UpdateAsync(id, dto);
        TempData["Success"] = "Payment voucher updated.";
        return RedirectToAction(nameof(VendorPayments), new { ecCompanyId = companyId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVendorPayment(Guid id, Guid vendorId)
    {
        if (!User.HasPermission(Permissions.Vouchers.Delete)) return Forbid();
        await _vendorPaymentService.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Deleted", "VendorPayment", id.ToString(), id.ToString());
        TempData["Success"] = "Payment deleted.";
        return RedirectToAction(nameof(VendorPayments), new { vendorId });
    }

    // Printable Vendor Payment Voucher
    public async Task<IActionResult> PrintVendorPayment(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var payment = await _vendorPaymentService.GetByIdAsync(id);
        if (payment == null) return NotFound();
        return View(payment);
    }

    // ── Vendor Account Statement ───────────────────────────────────────────────

    public async Task<IActionResult> VendorAccount(Guid? vendorId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        SetCompanyViewBag();
        var vendors = await _vendorService.GetAllAsync();
        ViewBag.Vendors          = vendors;
        ViewBag.Companies        = await _eqCompanyService.GetAllAsync();
        ViewBag.SelectedVendorId = vendorId;
        ViewBag.DateFrom         = dateFrom;
        ViewBag.DateTo           = dateTo;

        if (!vendorId.HasValue)
            return View(new List<AccountEntryVm>());

        var selVendor = vendors.FirstOrDefault(v => v.Id == vendorId);
        ViewBag.SelectedVendor = selVendor;

        // ── Opening balance ────────────────────────────────────────────────────
        decimal storedOb = selVendor?.OpeningBalance ?? 0m;

        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            var preInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                VendorId    = vendorId,
                InvoiceType = InvoiceType.Vendor,
                DateTo      = dateFrom.Value.AddDays(-1)
            });
            var allPayments = await _vendorPaymentService.GetByVendorAsync(vendorId.Value);
            var prePayments = allPayments.Where(p => p.Date.Date < dateFrom.Value.Date);
            autoOb = preInvoices.Sum(i => i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0))
                   - prePayments.Sum(p => p.Amount);
        }

        // Vendor ledger: positive = we owe them. storedOb is Debit-positive (entity owes us),
        // so negate it to align with the ledger's credit-positive convention.
        decimal effectiveOb = autoOb - storedOb;
        ViewBag.StoredOpeningBalance    = storedOb;
        ViewBag.EffectiveOpeningBalance = effectiveOb;

        // ── Period transactions ────────────────────────────────────────────────
        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            VendorId    = vendorId,
            InvoiceType = InvoiceType.Vendor,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        var payments = await _vendorPaymentService.GetByVendorAsync(vendorId.Value);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date.Date >= dateFrom.Value.Date).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date.Date <= dateTo.Value.Date).ToList();

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date         = i.InvoiceDate,
            Description  = $"Receipt Voucher — {i.InvoiceNumber}",
            Reference    = i.InvoiceNumber,
            Debit        = 0,
            Credit       = i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0),
            SourceType   = "VendorReceipt",
            SourceId     = i.Id,
            CarrierName  = i.CarrierName,
            VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay,
            Weight       = i.Weight,
            UnitPrice    = i.UnitPrice,
            BeforeTax    = i.Total,
            Vat          = i.Tax,
            IsMatched    = i.Status == InvoiceStatus.Matched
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

        // Running balance starts from effective opening balance; positive = still owe vendor
        decimal running = effectiveOb;
        foreach (var e in entries)
        {
            running += e.Credit - e.Debit;
            e.Balance = running;
        }

        entries = entries
            .OrderByDescending(e => int.TryParse(e.Reference, out var n) ? n : -1)
            .ThenByDescending(e => e.Reference)
            .ToList();

        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.NetBalance  = effectiveOb + (decimal)ViewBag.TotalCredit - (decimal)ViewBag.TotalDebit;

        const int pageSize = 20;
        int totalCount = entries.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Max(1, Math.Min(page, totalPages));

        decimal pageOb = effectiveOb;
        if (page > 1)
            pageOb = entries[(page - 1) * pageSize - 1].Balance;

        ViewBag.Page               = page;
        ViewBag.TotalPages         = totalPages;
        ViewBag.TotalCount         = totalCount;
        ViewBag.FirstRowNum        = (page - 1) * pageSize + 1;
        ViewBag.PageOpeningBalance = pageOb;

        return View(entries.Skip((page - 1) * pageSize).Take(pageSize).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVendorOpeningBalance(Guid vendorId, decimal openingBalance,
        string? balanceType, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        var signed = balanceType == "Credit" ? -Math.Abs(openingBalance) : Math.Abs(openingBalance);
        await _vendorService.SetOpeningBalanceAsync(vendorId, signed);
        return RedirectToAction("VendorAccount", new { vendorId, dateFrom, dateTo });
    }

    // ── Carrier Balances ─────────────────────────────────────────────────────────

    public async Task<IActionResult> CarrierBalances()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var carriers        = await _carrierService.GetAllAsync();
        var allInvoices     = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Carrier });
        var sandInvoices    = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.SandCarrier });
        var allPayments     = await _carrierPaymentService.GetAllAsync();

        var taxMap = carriers.ToDictionary(c => c.Id, c => c.UseAfterTax);
        var invoicesByCarrier = allInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => taxMap.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var sandByCarrier = sandInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => taxMap.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var paymentsByCarrier = allPayments.GroupBy(p => p.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var rows = carriers.Select(c =>
        {
            var ob            = c.OpeningBalance;
            var totalInvoices = invoicesByCarrier.GetValueOrDefault(c.Id, 0m) + sandByCarrier.GetValueOrDefault(c.Id, 0m);
            var totalPaid     = paymentsByCarrier.GetValueOrDefault(c.Id, 0m);
            return new CarrierBalanceVm
            {
                CarrierId      = c.Id,
                CarrierName    = c.Name,
                OpeningBalance = ob,
                TotalInvoices  = totalInvoices,
                TotalPaid      = totalPaid,
                Balance        = -ob + totalInvoices - totalPaid
            };
        })
        .OrderByDescending(r => r.Balance)
        .ToList();

        return View(rows);
    }

    // ── Balance PDF exports ───────────────────────────────────────────────────

    public async Task<IActionResult> ExportCustomerBalancesPdf()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var customers   = await _customerService.GetAllAsync();
        var allInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Customer });
        var allReceipts = await _receiptService.GetAllAsync();
        var invoicesByCustomer = allInvoices.GroupBy(i => i.CustomerId).ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax));
        var receiptsByCustomer = allReceipts.GroupBy(r => r.CustomerId).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        var rows = customers.Select(c => new CustomerBalanceVm
        {
            CustomerId     = c.Id,
            CustomerName   = c.Name,
            OpeningBalance = c.OpeningBalance,
            TotalInvoices  = invoicesByCustomer.GetValueOrDefault(c.Id, 0m),
            TotalPaid      = receiptsByCustomer.GetValueOrDefault(c.Id, 0m),
            Balance        = c.OpeningBalance + invoicesByCustomer.GetValueOrDefault(c.Id, 0m) - receiptsByCustomer.GetValueOrDefault(c.Id, 0m)
        }).OrderByDescending(r => r.Balance).ToList();

        var bytes = BuildBalancePdf(
            isAr: System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar"),
            titleEn: "Client Balances", titleAr: "أرصدة العملاء",
            nameHeaderEn: "Client", nameHeaderAr: "العميل",
            rows: rows.Select(r => (r.CustomerName, r.OpeningBalance, r.TotalInvoices, r.TotalPaid, r.Balance)).ToList());

        return File(bytes, "application/pdf", $"ClientBalances_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportVendorBalancesPdf()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var vendors     = await _vendorService.GetAllAsync();
        var allInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Vendor });
        var allPayments = await _vendorPaymentService.GetAllAsync();
        var invoicesByVendor = allInvoices.GroupBy(i => i.VendorId).ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0)));
        var paymentsByVendor = allPayments.GroupBy(p => p.VendorId).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var rows = vendors.Select(v => new VendorBalanceVm
        {
            VendorId       = v.Id,
            VendorName     = v.Name,
            OpeningBalance = v.OpeningBalance,
            TotalInvoices  = invoicesByVendor.GetValueOrDefault(v.Id, 0m),
            TotalPaid      = paymentsByVendor.GetValueOrDefault(v.Id, 0m),
            Balance        = -v.OpeningBalance + invoicesByVendor.GetValueOrDefault(v.Id, 0m) - paymentsByVendor.GetValueOrDefault(v.Id, 0m)
        }).OrderByDescending(r => r.Balance).ToList();

        var bytes = BuildBalancePdf(
            isAr: System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar"),
            titleEn: "Vendor Balances", titleAr: "أرصدة الموردين",
            nameHeaderEn: "Vendor", nameHeaderAr: "المورد",
            rows: rows.Select(r => (r.VendorName, r.OpeningBalance, r.TotalInvoices, r.TotalPaid, r.Balance)).ToList());

        return File(bytes, "application/pdf", $"VendorBalances_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportCarrierBalancesPdf()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var carriers        = await _carrierService.GetAllAsync();
        var allInvoices     = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Carrier });
        var sandInvoicesPdf = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.SandCarrier });
        var allPayments     = await _carrierPaymentService.GetAllAsync();
        var taxMapPdf = carriers.ToDictionary(c => c.Id, c => c.UseAfterTax);
        var invoicesByCarrier = allInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => taxMapPdf.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var sandByCarrierPdf = sandInvoicesPdf.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => taxMapPdf.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var paymentsByCarrier = allPayments.GroupBy(p => p.CarrierId).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var rows = carriers.Select(c => new CarrierBalanceVm
        {
            CarrierId      = c.Id,
            CarrierName    = c.Name,
            OpeningBalance = c.OpeningBalance,
            TotalInvoices  = invoicesByCarrier.GetValueOrDefault(c.Id, 0m) + sandByCarrierPdf.GetValueOrDefault(c.Id, 0m),
            TotalPaid      = paymentsByCarrier.GetValueOrDefault(c.Id, 0m),
            Balance        = -c.OpeningBalance + invoicesByCarrier.GetValueOrDefault(c.Id, 0m) + sandByCarrierPdf.GetValueOrDefault(c.Id, 0m) - paymentsByCarrier.GetValueOrDefault(c.Id, 0m)
        }).OrderByDescending(r => r.Balance).ToList();

        var bytes = BuildBalancePdf(
            isAr: System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar"),
            titleEn: "Carrier Balances", titleAr: "أرصدة الناقلين",
            nameHeaderEn: "Carrier", nameHeaderAr: "الناقل",
            rows: rows.Select(r => (r.CarrierName, r.OpeningBalance, r.TotalInvoices, r.TotalPaid, r.Balance)).ToList());

        return File(bytes, "application/pdf", $"CarrierBalances_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    private byte[] BuildBalancePdf(bool isAr, string titleEn, string titleAr,
        string nameHeaderEn, string nameHeaderAr,
        List<(string Name, decimal Opening, decimal Invoices, decimal Paid, decimal Balance)> rows)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        string L(string en, string ar) => isAr ? ar : en;
        const string navy  = "#0A2947";
        const string totBg = "#fef9c3";
        const float  fz    = 8f;
        string logoPath  = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");
        string coName    = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        string coTax     = _config["CompanyInfo:TaxNumber"] ?? "";
        string printed   = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        return Document.Create(dc => dc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(20);
            page.DefaultTextStyle(s => s.FontSize(fz).FontFamily("Amiri"));

            page.Header().Column(hc =>
            {
                hc.Item().Row(hr =>
                {
                    if (System.IO.File.Exists(logoPath)) hr.ConstantItem(60).Image(logoPath).FitWidth();
                    else hr.ConstantItem(60);
                    hr.RelativeItem().PaddingLeft(8).Column(cc =>
                    {
                        cc.Item().Text(coName).Bold().FontSize(13).FontColor(navy).FontFamily("Amiri");
                        if (!string.IsNullOrEmpty(coTax))
                            cc.Item().Text(L("Tax #: ", "الرقم الضريبي: ") + coTax).FontSize(7.5f);
                    });
                    hr.RelativeItem().AlignRight().Column(cc =>
                    {
                        cc.Item().AlignRight().Text(L(titleEn, titleAr)).Bold().FontSize(13).FontColor(navy).FontFamily("Amiri");
                        cc.Item().AlignRight().Text(L("Printed: ", "طباعة: ") + printed).FontSize(7).FontColor("#888");
                    });
                });
                hc.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(navy);
            });

            page.Content().PaddingTop(10).Table(t =>
            {
                if (isAr)
                {
                    // RTL layout: Opening | Invoices | Paid | Vendor (rightmost, replaces Balance)
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                        c.RelativeColumn(3);
                    });

                    t.Header(h =>
                    {
                        foreach (var hdr in new[] { "الافتتاحي", "الفواتير", "المدفوع", nameHeaderAr })
                            h.Cell().Background(navy).Padding(5).AlignCenter()
                                .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                    });

                    int n = 0;
                    foreach (var (name, opening, invoices, paid, _) in rows)
                    {
                        n++;
                        string bg = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                        t.Cell().Background(bg).Padding(4).AlignCenter()
                            .Text(opening == 0 ? "—" : opening.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(4).AlignCenter()
                            .Text(invoices.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(4).AlignCenter()
                            .Text(paid.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(4).AlignRight()
                            .Text(name).FontSize(fz).FontFamily("Amiri");
                    }

                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Opening).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Invoices).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Paid).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignRight()
                        .Text("الإجمالي").Bold().FontSize(fz).FontFamily("Amiri");
                }
                else
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(3);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                    });

                    t.Header(h =>
                    {
                        foreach (var hdr in new[]
                        {
                            nameHeaderEn,
                            "Opening",
                            "Invoices",
                            "Paid",
                            "Balance"
                        })
                            h.Cell().Background(navy).Padding(5).AlignCenter()
                                .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                    });

                    int n = 0;
                    foreach (var (name, opening, invoices, paid, balance) in rows)
                    {
                        n++;
                        string bg     = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                        string balBg  = balance > 0 ? "#fef9c3" : "#f0fdf4";
                        string balClr = balance > 0 ? "#a16207" : "#15803d";

                        t.Cell().Background(bg).Padding(4).AlignLeft()
                            .Text(name).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(4).AlignCenter()
                            .Text(opening == 0 ? "—" : opening.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(4).AlignCenter()
                            .Text(invoices.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(bg).Padding(4).AlignCenter()
                            .Text(paid.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(balBg).Padding(4).AlignCenter()
                            .Text(balance.ToString("N2")).Bold().FontSize(fz).FontColor(balClr).FontFamily("Amiri");
                    }

                    t.Cell().Background(totBg).Padding(4).AlignLeft()
                        .Text("Total").Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Opening).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Invoices).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Paid).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    t.Cell().Background(totBg).Padding(4).AlignCenter()
                        .Text(rows.Sum(r => r.Balance).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                }
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(L("Page ", "صفحة ")); x.CurrentPageNumber();
                x.Span(L(" of ", " من ")); x.TotalPages();
            });
        })).GeneratePdf();
    }

    // ── Carrier Receipt Vouchers (from carrier invoices) ──────────────────────

    private const int CarrierIndexPageSize = 20;

    public async Task<IActionResult> CarrierIndex(Guid? carrierId, DateTime? dateFrom, DateTime? dateTo, string? materialType = null, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var carriers = await _carrierService.GetAllAsync();
        ViewBag.Carriers          = carriers;
        ViewBag.SelectedCarrierId = carrierId;
        ViewBag.DateFrom          = dateFrom;
        ViewBag.DateTo            = dateTo;
        ViewBag.MaterialType      = materialType;
        ViewBag.SelectedCarrier   = carrierId.HasValue ? carriers.FirstOrDefault(c => c.Id == carrierId) : null;

        MaterialType? parsedMt = Enum.TryParse<MaterialType>(materialType, out var mt) ? mt : null;

        var all = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CarrierId    = carrierId,
            InvoiceType  = InvoiceType.Carrier,
            DateFrom     = dateFrom,
            DateTo       = dateTo,
            MaterialType = parsedMt
        });

        ViewBag.TotalWeight    = all.Sum(i => i.Weight);
        ViewBag.TotalBeforeTax = all.Sum(i => i.Total);
        ViewBag.TotalVat       = all.Sum(i => i.Tax);
        ViewBag.CarrierTotal   = all.Sum(i => i.TotalAfterTax);

        int totalCount = all.Count;
        int pageCount  = (int)Math.Ceiling(totalCount / (double)CarrierIndexPageSize);
        page = Math.Clamp(page, 1, Math.Max(1, pageCount));
        ViewBag.Page       = page;
        ViewBag.PageCount  = pageCount;
        ViewBag.TotalCount = totalCount;

        return View(all.Skip((page - 1) * CarrierIndexPageSize).Take(CarrierIndexPageSize).ToList());
    }

    // Printable Receipt Voucher from carrier invoice
    public async Task<IActionResult> CarrierReceipt(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null || invoice.InvoiceType != InvoiceType.Carrier)
            return NotFound();

        var allCarrierInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CarrierId   = invoice.CarrierId,
            InvoiceType = InvoiceType.Carrier
        });

        ViewBag.TotalOwed = allCarrierInvoices.Sum(i => i.TotalAfterTax);
        return View(invoice);
    }

    // ── Carrier Payment Vouchers ───────────────────────────────────────────────

    private const int CarrierPaymentPageSize = 20;

    public async Task<IActionResult> CarrierPayments(Guid? carrierId, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var carriers = await _carrierService.GetAllAsync();
        ViewBag.Carriers          = carriers;
        ViewBag.SelectedCarrierId = carrierId;
        ViewBag.SelectedCarrier   = carrierId.HasValue ? carriers.FirstOrDefault(c => c.Id == carrierId) : null;

        var totalCount = await _carrierPaymentService.CountAsync(carrierId);
        var totalPages = (int)Math.Ceiling(totalCount / (double)CarrierPaymentPageSize);
        page = Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));

        var payments = carrierId.HasValue
            ? await _carrierPaymentService.GetByCarrierAsync(carrierId.Value, page)
            : await _carrierPaymentService.GetAllAsync(page);

        ViewBag.TotalPaid  = await _carrierPaymentService.SumAmountAsync(carrierId);
        ViewBag.Page       = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = totalCount;

        ViewBag.NewPayment = new CreateCarrierPaymentDto
        {
            CarrierId = carrierId ?? Guid.Empty,
            Date      = DateTime.Today
        };

        return View(payments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCarrierPayment(CreateCarrierPaymentDto dto)
    {
        if (!User.HasPermission(Permissions.Vouchers.Add)) return Forbid();
        if (dto.Date.Date > DateTime.Today)
            ModelState.AddModelError("Date", "Date cannot be in the future.");
        if (dto.Amount <= 0)
            ModelState.AddModelError("Amount", "Amount must be greater than zero.");

        if (!ModelState.IsValid)
        {
            var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = errors;
            return RedirectToAction(nameof(CarrierPayments), new { carrierId = dto.CarrierId });
        }

        var cpmt = await _carrierPaymentService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "CarrierPayment", cpmt.Id.ToString(),
            $"{cpmt.ReferenceNumber} — {cpmt.CarrierName} — {cpmt.Amount:N2} SAR");
        TempData["Success"] = "Payment voucher saved.";
        return RedirectToAction(nameof(CarrierPayments), new { carrierId = dto.CarrierId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCarrierPayment(Guid id, Guid carrierId)
    {
        if (!User.HasPermission(Permissions.Vouchers.Delete)) return Forbid();
        await _carrierPaymentService.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Deleted", "CarrierPayment", id.ToString(), id.ToString());
        TempData["Success"] = "Payment deleted.";
        return RedirectToAction(nameof(CarrierPayments), new { carrierId });
    }

    // Printable Carrier Payment Voucher
    public async Task<IActionResult> PrintCarrierPayment(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var payment = await _carrierPaymentService.GetByIdAsync(id);
        if (payment == null) return NotFound();
        return View(payment);
    }

    // ── Carrier Account Statement ──────────────────────────────────────────────

    public async Task<IActionResult> CarrierAccount(Guid? carrierId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        SetCompanyViewBag();
        var carriers = await _carrierService.GetAllAsync();
        ViewBag.Carriers          = carriers;
        ViewBag.SelectedCarrierId = carrierId;
        ViewBag.DateFrom          = dateFrom;
        ViewBag.DateTo            = dateTo;

        if (!carrierId.HasValue)
            return View(new List<AccountEntryVm>());

        var selCarrier = carriers.FirstOrDefault(c => c.Id == carrierId);
        ViewBag.SelectedCarrier = selCarrier;

        bool useAfterTax = selCarrier?.UseAfterTax ?? true;
        ViewBag.UseAfterTax = useAfterTax;

        // ── Opening balance ────────────────────────────────────────────────────
        decimal storedOb = selCarrier?.OpeningBalance ?? 0m;

        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            var preInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                CarrierId   = carrierId,
                InvoiceType = InvoiceType.Carrier,
                DateTo      = dateFrom.Value.AddDays(-1)
            });
            var preSandInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
            {
                CarrierId   = carrierId,
                InvoiceType = InvoiceType.SandCarrier,
                DateTo      = dateFrom.Value.AddDays(-1)
            });
            var allPayments = await _carrierPaymentService.GetByCarrierAsync(carrierId.Value);
            var prePayments = allPayments.Where(p => p.Date.Date < dateFrom.Value.Date);
            autoOb = preInvoices.Sum(i => useAfterTax ? i.TotalAfterTax : i.Total)
                   + preSandInvoices.Sum(i => useAfterTax ? i.TotalAfterTax : i.Total)
                   - prePayments.Sum(p => p.Amount);
        }

        // Carrier ledger: positive = we owe them. storedOb is Debit-positive (entity owes us),
        // so negate it to align with the ledger's credit-positive convention.
        decimal effectiveOb = autoOb - storedOb;
        ViewBag.StoredOpeningBalance    = storedOb;
        ViewBag.EffectiveOpeningBalance = effectiveOb;

        // ── Period transactions ────────────────────────────────────────────────
        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CarrierId   = carrierId,
            InvoiceType = InvoiceType.Carrier,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        var payments = await _carrierPaymentService.GetByCarrierAsync(carrierId.Value);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date.Date >= dateFrom.Value.Date).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date.Date <= dateTo.Value.Date).ToList();

        // Sand carrier invoices for same carrier + date range — included as ledger rows
        var sandCarrierInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CarrierId   = carrierId,
            InvoiceType = InvoiceType.SandCarrier,
            DateFrom    = dateFrom,
            DateTo      = dateTo
        });

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date         = i.InvoiceDate,
            Description  = $"Receipt Voucher — {i.InvoiceNumber}",
            Reference    = i.InvoiceNumber,
            Debit        = 0,
            Credit       = useAfterTax ? i.TotalAfterTax : i.Total,
            SourceType   = "CarrierReceipt",
            SourceId     = i.Id,
            VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay,
            Weight       = i.Weight,
            UnitPrice    = i.UnitPrice,
            BeforeTax    = i.Total,
            Vat          = i.Tax,
            IsMatched    = i.Status == InvoiceStatus.Matched
        })
        .Concat(sandCarrierInvoices.Select(i => new AccountEntryVm
        {
            Date         = i.InvoiceDate,
            Description  = $"Receipt Voucher — {i.InvoiceNumber}",
            Reference    = i.InvoiceNumber,
            Debit        = 0,
            Credit       = useAfterTax ? i.TotalAfterTax : i.Total,
            SourceType   = "CarrierReceipt",
            SourceId     = i.Id,
            VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay,
            Weight       = i.Weight,
            UnitPrice    = i.UnitPrice,
            BeforeTax    = i.Total,
            Vat          = i.Tax,
            IsMatched    = i.Status == InvoiceStatus.Matched
        }))
        .Concat(payments.Select(p => new AccountEntryVm
        {
            Date        = p.Date,
            Description = $"Payment Voucher — {p.ReferenceNumber} ({p.PaymentMethodDisplay})",
            Reference   = p.ReferenceNumber,
            Debit       = p.Amount,
            Credit      = 0,
            SourceType  = "CarrierPayment",
            SourceId    = p.Id
        }))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.SourceType)
        .ToList();

        // Running balance starts from effective opening balance; positive = still owe carrier
        decimal running = effectiveOb;
        foreach (var e in entries)
        {
            running += e.Credit - e.Debit;
            e.Balance = running;
        }

        entries = entries
            .OrderByDescending(e => int.TryParse(e.Reference, out var n) ? n : -1)
            .ThenByDescending(e => e.Reference)
            .ToList();

        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.NetBalance  = effectiveOb + (decimal)ViewBag.TotalCredit - (decimal)ViewBag.TotalDebit;
        ViewBag.SandInvoicesTotal = 0m;
        ViewBag.CombinedBalance   = ViewBag.NetBalance;

        const int carrierPageSize = 20;
        int carrierTotal  = entries.Count;
        int carrierPages  = Math.Max(1, (int)Math.Ceiling(carrierTotal / (double)carrierPageSize));
        page = Math.Max(1, Math.Min(page, carrierPages));

        decimal carrierPageOb = effectiveOb;
        if (page > 1)
            carrierPageOb = entries[(page - 1) * carrierPageSize - 1].Balance;

        ViewBag.Page               = page;
        ViewBag.TotalPages         = carrierPages;
        ViewBag.TotalCount         = carrierTotal;
        ViewBag.FirstRowNum        = (page - 1) * carrierPageSize + 1;
        ViewBag.PageOpeningBalance = carrierPageOb;

        return View(entries.Skip((page - 1) * carrierPageSize).Take(carrierPageSize).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCarrierOpeningBalance(Guid carrierId, decimal openingBalance,
        string? balanceType, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        var signed = balanceType == "Credit" ? -Math.Abs(openingBalance) : Math.Abs(openingBalance);
        await _carrierService.SetOpeningBalanceAsync(carrierId, signed);
        return RedirectToAction("CarrierAccount", new { carrierId, dateFrom, dateTo });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCarrierTaxMode(Guid carrierId, bool useAfterTax,
        string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        await _carrierService.SetTaxModeAsync(carrierId, useAfterTax);
        return RedirectToAction("CarrierAccount", new { carrierId, dateFrom, dateTo });
    }

    public async Task<IActionResult> ExportCarrierAccountExcel(Guid carrierId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var isAr        = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var carrier     = (await _carrierService.GetAllAsync()).FirstOrDefault(c => c.Id == carrierId);
        var entries     = await BuildCarrierEntries(carrierId, dateFrom, dateTo, carrier?.UseAfterTax ?? true);
        var entityName  = carrier?.Name ?? carrierId.ToString();
        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(isAr ? "كشف حساب الناقل" : "Carrier Account Statement");
        ws.RightToLeft = isAr;

        const int COLS = 13;
        var teal      = XLColor.FromHtml("#0e7490");
        var tealLight = XLColor.FromHtml("#ccfbf1");
        var altRow    = XLColor.FromHtml("#f0fdfa");
        const string numFmt = "#,##0.00";
        const string wgtFmt = "#,##0.000";

        // ── Row 1: Title ─────────────────────────────────────────────────────
        ws.Range(1, 1, 1, COLS).Merge();
        ws.Cell(1, 1).Value = isAr ? "كشف حساب الناقل" : "Carrier Account Statement";
        ws.Cell(1, 1).Style.Font.Bold      = true;
        ws.Cell(1, 1).Style.Font.FontSize  = 16;
        ws.Cell(1, 1).Style.Font.FontColor = teal;
        ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Row(1).Height = 28;

        // ── Rows 2-4: Info header (3 zones) ──────────────────────────────────
        // RTL sheet: col1=rightmost (Company) | cols5-9=center (Carrier) | cols10-13=left (Dates)
        void InfoCell(int r, int c1, int c2, string text, bool bold = false)
        {
            ws.Range(r, c1, r, c2).Merge();
            ws.Cell(r, c1).Value = text;
            ws.Cell(r, c1).Style.Font.Bold = bold;
            ws.Cell(r, c1).Style.Font.FontSize = 9;
            ws.Cell(r, c1).Style.Alignment.Horizontal = c1 <= 4
                ? XLAlignmentHorizontalValues.Right
                : c1 >= 10
                    ? XLAlignmentHorizontalValues.Left
                    : XLAlignmentHorizontalValues.Center;
        }

        InfoCell(2, 1, 4, isAr ? $"الشركة: {companyName}" : $"Company: {companyName}", bold: true);
        if (!string.IsNullOrEmpty(companyTax))
            InfoCell(3, 1, 4, isAr ? $"الرقم الضريبي: {companyTax}" : $"Tax #: {companyTax}");

        InfoCell(2, 5, 9, isAr ? $"الناقل: {entityName}" : $"Carrier: {entityName}", bold: true);
        if (!string.IsNullOrEmpty(carrier?.NationalId))
            InfoCell(3, 5, 9, isAr ? $"رقم الهوية: {carrier.NationalId}" : $"National ID: {carrier.NationalId}");
        if (!string.IsNullOrEmpty(carrier?.ContactInfo))
            InfoCell(4, 5, 9, isAr ? $"التواصل: {carrier.ContactInfo}" : $"Contact: {carrier.ContactInfo}");

        InfoCell(2, 10, COLS, isAr ? $"من: {dateFrom?.ToString("yyyy-MM-dd") ?? "—"}" : $"From: {dateFrom?.ToString("yyyy-MM-dd") ?? "—"}");
        InfoCell(3, 10, COLS, isAr ? $"إلى: {dateTo?.ToString("yyyy-MM-dd") ?? "—"}" : $"To: {dateTo?.ToString("yyyy-MM-dd") ?? "—"}");
        InfoCell(4, 10, COLS, isAr ? $"تاريخ الطباعة: {DateTime.Now:yyyy-MM-dd}" : $"Printed: {DateTime.Now:yyyy-MM-dd}");

        // ── Row 6: Column headers ─────────────────────────────────────────────
        // Col order: التاريخ(1) النوع(2) المرجع(3) اللوحة(4) المادة(5)
        //            الوزن(6) سعر النقل(7) قبل الضريبة(8) الضريبة(9)
        //            مدين(10) دائن(11) الرصيد(12) #(13)
        const int hRow = 6;
        var colTitles = isAr
            ? new[] { "التاريخ","النوع","المرجع","اللوحة","المادة","الوزن","سعر النقل","قبل الضريبة","الضريبة","مدين","دائن","الرصيد","#" }
            : new[] { "Date","Type","Reference","Plate","Material","Weight","Unit Price","Before Tax","VAT","Debit","Credit","Balance","#" };

        for (int i = 0; i < colTitles.Length; i++)
        {
            var cell = ws.Cell(hRow, i + 1);
            cell.Value = colTitles[i];
            cell.Style.Font.Bold      = true;
            cell.Style.Font.FontSize  = 9;
            cell.Style.Fill.BackgroundColor = teal;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = (i >= 5 && i <= 11)
                ? XLAlignmentHorizontalValues.Right
                : XLAlignmentHorizontalValues.Center;
        }
        ws.Row(hRow).Height = 22;

        // ── Data rows ─────────────────────────────────────────────────────────
        int dataRow = hRow + 1, rowNum = 0;
        foreach (var e in entries)
        {
            rowNum++;
            var bg = rowNum % 2 == 0 ? altRow : XLColor.White;
            ws.Row(dataRow).Style.Fill.BackgroundColor = bg;
            ws.Row(dataRow).Height = 18;

            ws.Cell(dataRow, 1).Value  = e.Date.ToString("yyyy-MM-dd");
            ws.Cell(dataRow, 2).Value  = e.SourceType == "CarrierReceipt" ? (isAr ? "سند استلام" : "RV") : (isAr ? "سند صرف" : "CPM");
            ws.Cell(dataRow, 3).Value  = e.Reference;
            ws.Cell(dataRow, 4).Value  = e.VehiclePlate ?? "";
            ws.Cell(dataRow, 5).Value  = e.MaterialType ?? "";
            if (e.Weight.HasValue)   { ws.Cell(dataRow, 6).Value = e.Weight.Value;   ws.Cell(dataRow, 6).Style.NumberFormat.Format = wgtFmt; }
            if (e.UnitPrice.HasValue){ ws.Cell(dataRow, 7).Value = e.UnitPrice.Value; ws.Cell(dataRow, 7).Style.NumberFormat.Format = numFmt; }
            if (e.BeforeTax.HasValue){ ws.Cell(dataRow, 8).Value = e.BeforeTax.Value; ws.Cell(dataRow, 8).Style.NumberFormat.Format = numFmt; }
            if (e.Vat.HasValue)      { ws.Cell(dataRow, 9).Value = e.Vat.Value;       ws.Cell(dataRow, 9).Style.NumberFormat.Format = numFmt; }
            if (e.Debit > 0)  { ws.Cell(dataRow, 10).Value = e.Debit;  ws.Cell(dataRow, 10).Style.NumberFormat.Format = numFmt; }
            if (e.Credit > 0) { ws.Cell(dataRow, 11).Value = e.Credit; ws.Cell(dataRow, 11).Style.NumberFormat.Format = numFmt; }
            ws.Cell(dataRow, 12).Value = e.Balance;
            ws.Cell(dataRow, 12).Style.NumberFormat.Format = numFmt;
            ws.Cell(dataRow, 12).Style.Font.Bold = true;
            ws.Cell(dataRow, 13).Value = rowNum;

            // Alignment
            ws.Cell(dataRow, 1).Style.Alignment.Horizontal  = XLAlignmentHorizontalValues.Center;
            ws.Cell(dataRow, 2).Style.Alignment.Horizontal  = isAr ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Center;
            ws.Cell(dataRow, 3).Style.Alignment.Horizontal  = XLAlignmentHorizontalValues.Right;
            ws.Cell(dataRow, 4).Style.Alignment.Horizontal  = XLAlignmentHorizontalValues.Center;
            ws.Cell(dataRow, 13).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            for (int c = 6; c <= 12; c++)
                ws.Cell(dataRow, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            dataRow++;
        }

        // ── Footer ───────────────────────────────────────────────────────────
        var totDebit  = entries.Sum(e => e.Debit);
        var totCredit = entries.Sum(e => e.Credit);
        var netBal    = totCredit - totDebit;

        ws.Range(dataRow, 1, dataRow, 9).Merge();
        ws.Cell(dataRow, 1).Value = isAr ? "الإجمالي" : "Total";
        ws.Cell(dataRow, 1).Style.Alignment.Horizontal = isAr ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Left;
        ws.Cell(dataRow, 10).Value = totDebit;  ws.Cell(dataRow, 10).Style.NumberFormat.Format = numFmt;
        ws.Cell(dataRow, 11).Value = totCredit; ws.Cell(dataRow, 11).Style.NumberFormat.Format = numFmt;
        ws.Cell(dataRow, 12).Value = netBal;    ws.Cell(dataRow, 12).Style.NumberFormat.Format = numFmt;
        for (int c = 10; c <= 12; c++)
            ws.Cell(dataRow, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Row(dataRow).Style.Font.Bold = true;
        ws.Row(dataRow).Style.Fill.BackgroundColor = tealLight;
        ws.Row(dataRow).Height = 20;

        // Borders on table area
        var tableRange = ws.Range(hRow, 1, dataRow, COLS);
        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.InsideBorder  = XLBorderStyleValues.Hair;
        tableRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#cbd5e1");

        // ── Column widths ─────────────────────────────────────────────────────
        ws.Column(1).Width  = 13;   // Date
        ws.Column(2).Width  = 14;   // Type
        ws.Column(3).Width  = 22;   // Reference
        ws.Column(4).Width  = 10;   // Plate
        ws.Column(5).Width  = 12;   // Material
        ws.Column(6).Width  = 10;   // Weight
        ws.Column(7).Width  = 11;   // Unit Price
        ws.Column(8).Width  = 13;   // Before Tax
        ws.Column(9).Width  = 10;   // VAT
        ws.Column(10).Width = 12;   // Debit
        ws.Column(11).Width = 12;   // Credit
        ws.Column(12).Width = 13;   // Balance
        ws.Column(13).Width = 5;    // #

        ws.SheetView.Freeze(hRow, 0);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"CarrierAccountStatement_{entityName}_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportCarrierAccountPdf(Guid carrierId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        QuestPDF.Settings.License = LicenseType.Community;
        var isAr        = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var carrier     = (await _carrierService.GetAllAsync()).FirstOrDefault(c => c.Id == carrierId);
        var entries     = await BuildCarrierEntries(carrierId, dateFrom, dateTo, carrier?.UseAfterTax ?? true);
        var entityName  = carrier?.Name ?? "";
        var companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        var companyTax  = _config["CompanyInfo:TaxNumber"] ?? "";
        var totalDebit  = entries.Sum(e => e.Debit);
        var totalCredit = entries.Sum(e => e.Credit);
        var net         = totalCredit - totalDebit;

        var colHeaders = isAr
            ? new[] { "التاريخ","النوع","المرجع","اللوحة","المادة","الوزن","سعر النقل","قبل الضريبة","الضريبة","مدين","دائن","الرصيد","#" }
            : new[] { "Date","Type","Reference","Plate","Material","Weight","Unit Price","Before Tax","VAT","Debit","Credit","Balance","#" };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Amiri"));

            var logoPath = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");

            page.Header().ShowOnce().Column(col =>
            {
                col.Item().Background(Colors.Teal.Darken2).Padding(8).AlignCenter()
                    .Text(isAr ? "كشف حساب الناقل" : "Carrier Account Statement")
                    .FontColor(Colors.White).Bold().FontSize(14);

                col.Item().PaddingTop(6).Row(r =>
                {
                    r.ConstantItem(150).Image(logoPath).FitWidth();
                    r.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text(t => t.Span(companyName).Bold().FontSize(11));
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "الرقم الضريبي: " : "Tax #: ").Bold().FontSize(9);
                                t.Span(companyTax).FontSize(9);
                            });
                        c.Item().PaddingTop(4).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "الناقل: " : "Carrier: ").Bold().FontSize(9);
                            t.Span(entityName).FontSize(9);
                        });
                        if (!string.IsNullOrEmpty(carrier?.NationalId))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "رقم الهوية: " : "National ID: ").Bold().FontSize(9);
                                t.Span(carrier.NationalId).FontSize(9);
                            });
                        if (!string.IsNullOrEmpty(carrier?.ContactInfo))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "التواصل: " : "Contact: ").Bold().FontSize(9);
                                t.Span(carrier.ContactInfo).FontSize(9);
                            });
                        c.Item().PaddingTop(4).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "من: " : "From: ").Bold().FontSize(9);
                            t.Span(dateFrom?.ToString("yyyy-MM-dd") ?? "—").FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "إلى: " : "To: ").Bold().FontSize(9);
                            t.Span(dateTo?.ToString("yyyy-MM-dd") ?? "—").FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "تاريخ الطباعة: " : "Printed: ").Bold().FontSize(9);
                            t.Span(DateTime.Now.ToString("yyyy-MM-dd")).FontSize(9);
                        });
                    });
                });
                col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Teal.Darken2);
            });

            var carrierContent = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            carrierContent.PaddingTop(2).Table(table =>
            {
                // A4 landscape ~802pt wide (842 − 40 margins)
                // Fixed: 50+60+36+36+36+40+32+44+44+48+16 = 442 → remaining 360 for 3 relative parts
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(50);          // Date
                    c.ConstantColumn(60);          // Type  (was 24 — too narrow for "سند استلام")
                    c.RelativeColumn(2);           // Reference
                    c.ConstantColumn(36);          // Plate
                    c.RelativeColumn(1);           // Material
                    c.ConstantColumn(36);          // Weight
                    c.ConstantColumn(36);          // Unit Price
                    c.ConstantColumn(40);          // Before Tax
                    c.ConstantColumn(32);          // VAT
                    c.ConstantColumn(44);          // Debit
                    c.ConstantColumn(44);          // Credit
                    c.ConstantColumn(48);          // Balance
                    c.ConstantColumn(16);          // #
                });

                table.Header(h =>
                {
                    foreach (var t in colHeaders)
                        h.Cell().Background(Colors.Cyan.Darken3).Padding(3).AlignCenter().AlignMiddle()
                          .Text(t).FontColor(Colors.White).Bold().FontSize(7);
                });

                int num = 0;
                foreach (var e in entries)
                {
                    num++;
                    var bg = num % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Date.ToString("yyyy-MM-dd")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle()
                        .Text(e.SourceType == "CarrierReceipt" ? (isAr ? "استلام" : "RV") : (isAr ? "صرف" : "CPM")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Reference).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.VehiclePlate ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.MaterialType ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Weight.HasValue ? e.Weight.Value.ToString("N3") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.UnitPrice.HasValue ? e.UnitPrice.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.BeforeTax.HasValue ? e.BeforeTax.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Vat.HasValue ? e.Vat.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Debit > 0 ? e.Debit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Credit > 0 ? e.Credit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Balance.ToString("N2")).FontSize(7).Bold();
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(num.ToString()).FontSize(7);
                }

                table.Cell().ColumnSpan(9).Background(Colors.Teal.Lighten4).Padding(3).AlignCenter().AlignMiddle()
                    .Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(7);
                table.Cell().Background(Colors.Teal.Lighten4).Padding(3).AlignCenter().AlignMiddle().Text(totalDebit.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Teal.Lighten4).Padding(3).AlignCenter().AlignMiddle().Text(totalCredit.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Teal.Lighten4).Padding(3).AlignCenter().AlignMiddle().Text(net.ToString("N2")).Bold().FontSize(7);
                table.Cell().Background(Colors.Teal.Lighten4).Padding(3).AlignCenter().AlignMiddle().Text("").FontSize(7);
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(isAr ? "صفحة " : "Page "); x.CurrentPageNumber();
                x.Span(isAr ? " من " : " of "); x.TotalPages();
            });
        }));

        return File(pdf.GeneratePdf(), "application/pdf",
            $"CarrierAccountStatement_{entityName}_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    // ── Account Statement Exports ──────────────────────────────────────────────

    public async Task<IActionResult> ExportAccountExcel(Guid customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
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
            ? new[] { "#", "التاريخ", "النوع", "المرجع", "الناقل", "اللوحة", "المادة", "الوجهة", "الوزن", "سعر البيع", "قبل الضريبة", "الضريبة", "مدين", "دائن", "الرصيد" }
            : new[] { "#", "Date", "Type", "Reference", "Carrier", "Plate", "Material", "Destination", "Weight", "Unit Price", "Before Tax", "VAT", "Debit", "Credit", "Balance" };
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
            ws.Cell(row, 8).Value  = e.DestinationName ?? "";
            ws.Cell(row, 9).Value  = e.Weight ?? 0;
            ws.Cell(row, 10).Value = e.UnitPrice ?? 0;
            ws.Cell(row, 11).Value = e.BeforeTax ?? 0;
            ws.Cell(row, 12).Value = e.Vat ?? 0;
            ws.Cell(row, 13).Value = e.Debit;
            ws.Cell(row, 14).Value = e.Credit;
            ws.Cell(row, 15).Value = e.Balance;
            if (row % 2 == 0) ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8fafc");
            row++;
        }

        var totalDebit  = entries.Sum(e => e.Debit);
        var totalCredit = entries.Sum(e => e.Credit);
        var net = totalDebit - totalCredit;
        ws.Cell(row, 1).Value  = isAr ? "الإجمالي" : "Total";
        ws.Cell(row, 13).Value = totalDebit;
        ws.Cell(row, 14).Value = totalCredit;
        ws.Cell(row, 15).Value = net;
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
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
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
            ? new[] { "#","التاريخ","النوع","المرجع","الناقل","اللوحة","المادة","الوجهة","الوزن","سعر البيع","قبل الضريبة","الضريبة","مدين","دائن","الرصيد" }
            : new[] { "#","Date","Type","Reference","Carrier","Plate","Material","Destination","Weight","Unit Price","Before Tax","VAT","Debit","Credit","Balance" };

        var pdf = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(20);
            page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Amiri"));

            var logoPath = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");

            page.Header().ShowOnce().Column(col =>
            {
                col.Item().Background(Colors.Blue.Darken4).Padding(8).AlignCenter()
                    .Text(isAr ? "كشف حساب العميل" : "Customer Account Statement")
                    .FontColor(Colors.White).Bold().FontSize(14);

                col.Item().PaddingTop(6).Row(r =>
                {
                    r.ConstantItem(150).Image(logoPath).FitWidth();
                    r.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text(t => t.Span(companyName).Bold().FontSize(11));
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "الرقم الضريبي: " : "Tax #: ").Bold().FontSize(9);
                                t.Span(companyTax).FontSize(9);
                            });
                        c.Item().PaddingTop(4).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "العميل: " : "Customer: ").Bold().FontSize(9);
                            t.Span(entityName).FontSize(9);
                        });
                        if (!string.IsNullOrEmpty(customer?.TaxId))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "الرقم الضريبي: " : "Tax ID: ").Bold().FontSize(9);
                                t.Span(customer.TaxId).FontSize(9);
                            });
                        c.Item().PaddingTop(4).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "من: " : "From: ").Bold().FontSize(9);
                            t.Span(dateFrom?.ToString("yyyy-MM-dd") ?? "—").FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "إلى: " : "To: ").Bold().FontSize(9);
                            t.Span(dateTo?.ToString("yyyy-MM-dd") ?? "—").FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "تاريخ الطباعة: " : "Printed: ").Bold().FontSize(9);
                            t.Span(DateTime.Now.ToString("yyyy-MM-dd")).FontSize(9);
                        });
                    });
                });
                col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Blue.Darken4);
            });

            var customerContent = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            customerContent.PaddingTop(2).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(18); c.ConstantColumn(52); c.ConstantColumn(24);
                    c.RelativeColumn(2);  c.RelativeColumn(2);  c.ConstantColumn(42);
                    c.RelativeColumn(1.5f); c.RelativeColumn(1.5f); c.ConstantColumn(38);
                    c.ConstantColumn(38); c.ConstantColumn(42); c.ConstantColumn(36);
                    c.ConstantColumn(46); c.ConstantColumn(46); c.ConstantColumn(50);
                });

                table.Header(h =>
                {
                    foreach (var t in colHeaders)
                        h.Cell().Background(Colors.Blue.Darken4).Padding(3).AlignCenter().AlignMiddle().Text(t).FontColor(Colors.White).Bold().FontSize(7);
                });

                int num = 0;
                foreach (var e in entries)
                {
                    num++;
                    var bg = num % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(num.ToString()).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Date.ToString("yyyy-MM-dd")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle()
                        .Text(e.SourceType == "DeliveryNote" ? (isAr ? "توصيل" : "DN") : (isAr ? "قبض" : "RCP")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Reference).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.CarrierName ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.VehiclePlate ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.MaterialType ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.DestinationName ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Weight.HasValue ? e.Weight.Value.ToString("N3") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.UnitPrice.HasValue ? e.UnitPrice.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.BeforeTax.HasValue ? e.BeforeTax.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Vat.HasValue ? e.Vat.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Debit > 0 ? e.Debit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Credit > 0 ? e.Credit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Balance.ToString("N2")).FontSize(7).Bold();
                }

                table.Cell().ColumnSpan(12).Background(Colors.Yellow.Lighten3).Padding(3).Text(isAr ? "الإجمالي" : "Total").Bold().FontSize(7);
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
            page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Amiri"));

            var logoPath = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");

            page.Header().ShowOnce().Column(col =>
            {
                col.Item().Background(Colors.Orange.Darken2).Padding(8).AlignCenter()
                    .Text(isAr ? "كشف حساب المورد" : "Vendor Account Statement")
                    .FontColor(Colors.White).Bold().FontSize(14);

                col.Item().PaddingTop(6).Row(r =>
                {
                    r.ConstantItem(150).Image(logoPath).FitWidth();
                    r.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text(t => t.Span(companyName).Bold().FontSize(11));
                        if (!string.IsNullOrEmpty(companyTax))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "الرقم الضريبي: " : "Tax #: ").Bold().FontSize(9);
                                t.Span(companyTax).FontSize(9);
                            });
                        c.Item().PaddingTop(4).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "المورد: " : "Vendor: ").Bold().FontSize(9);
                            t.Span(entityName).FontSize(9);
                        });
                        if (!string.IsNullOrEmpty(vendor?.TaxId))
                            c.Item().PaddingTop(2).AlignRight().Text(t =>
                            {
                                t.Span(isAr ? "الرقم الضريبي: " : "Tax ID: ").Bold().FontSize(9);
                                t.Span(vendor.TaxId).FontSize(9);
                            });
                        c.Item().PaddingTop(4).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "من: " : "From: ").Bold().FontSize(9);
                            t.Span(dateFrom?.ToString("yyyy-MM-dd") ?? "—").FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "إلى: " : "To: ").Bold().FontSize(9);
                            t.Span(dateTo?.ToString("yyyy-MM-dd") ?? "—").FontSize(9);
                        });
                        c.Item().PaddingTop(2).AlignRight().Text(t =>
                        {
                            t.Span(isAr ? "تاريخ الطباعة: " : "Printed: ").Bold().FontSize(9);
                            t.Span(DateTime.Now.ToString("yyyy-MM-dd")).FontSize(9);
                        });
                    });
                });
                col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Orange.Darken2);
            });

            var vendorContent = isAr ? page.Content().ContentFromRightToLeft() : page.Content();
            vendorContent.PaddingTop(2).Table(table =>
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
                        h.Cell().Background(Colors.Orange.Darken4).Padding(3).AlignCenter().AlignMiddle().Text(t).FontColor(Colors.White).Bold().FontSize(7);
                });

                int num = 0;
                foreach (var e in entries)
                {
                    num++;
                    var bg = num % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(num.ToString()).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Date.ToString("yyyy-MM-dd")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle()
                        .Text(e.SourceType == "VendorReceipt" ? (isAr ? "استلام" : "RV") : (isAr ? "صرف" : "VPM")).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.Reference).FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.CarrierName ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.VehiclePlate ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignCenter().AlignMiddle().Text(e.MaterialType ?? "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Weight.HasValue ? e.Weight.Value.ToString("N3") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.UnitPrice.HasValue ? e.UnitPrice.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.BeforeTax.HasValue ? e.BeforeTax.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Vat.HasValue ? e.Vat.Value.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Debit > 0 ? e.Debit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Credit > 0 ? e.Credit.ToString("N2") : "—").FontSize(7);
                    table.Cell().Background(bg).Padding(3).AlignRight().AlignMiddle().Text(e.Balance.ToString("N2")).FontSize(7).Bold();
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

    // ── Bank Account Statement ─────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> BankAccount(BankName? bank, DateTime? dateFrom, DateTime? dateTo)
    {
        var receipts        = (await _receiptService.GetAllAsync())
                                .Where(r => r.PaymentMethod == PaymentMethod.BankTransfer);
        var vendorPayments  = (await _vendorPaymentService.GetAllAsync())
                                .Where(p => p.PaymentMethod == PaymentMethod.BankTransfer);
        var carrierPayments = (await _carrierPaymentService.GetAllAsync())
                                .Where(p => p.PaymentMethod == PaymentMethod.BankTransfer);

        // Always compute full per-bank totals (ignoring date filter)
        BankSummaryVm BankTotals(BankName b) => new BankSummaryVm
        {
            Bank        = b,
            TotalDebit  = receipts.Where(r => r.BankName == b).Sum(r => r.Amount),
            TotalCredit = vendorPayments.Where(p => p.BankName == b).Sum(p => p.Amount)
                        + carrierPayments.Where(p => p.BankName == b).Sum(p => p.Amount)
        };
        ViewBag.AlRajhiSummary = BankTotals(BankName.AlRajhi);
        ViewBag.InmaSummary    = BankTotals(BankName.Inma);

        // Apply ledger filters
        if (bank.HasValue)
        {
            receipts        = receipts.Where(r => r.BankName == bank);
            vendorPayments  = vendorPayments.Where(p => p.BankName == bank);
            carrierPayments = carrierPayments.Where(p => p.BankName == bank);
        }
        if (dateFrom.HasValue)
        {
            receipts        = receipts.Where(r => r.Date.Date >= dateFrom.Value.Date);
            vendorPayments  = vendorPayments.Where(p => p.Date.Date >= dateFrom.Value.Date);
            carrierPayments = carrierPayments.Where(p => p.Date.Date >= dateFrom.Value.Date);
        }
        if (dateTo.HasValue)
        {
            receipts        = receipts.Where(r => r.Date.Date <= dateTo.Value.Date);
            vendorPayments  = vendorPayments.Where(p => p.Date.Date <= dateTo.Value.Date);
            carrierPayments = carrierPayments.Where(p => p.Date.Date <= dateTo.Value.Date);
        }

        var entries = receipts.Select(r => new BankLedgerEntryVm
        {
            Date      = r.Date,
            Reference = r.ReferenceNumber,
            Entity    = r.CustomerName,
            EntryType = "Receipt",
            Bank      = r.BankName,
            Debit     = r.Amount,
            Credit    = 0,
            Notes     = r.Notes
        })
        .Concat(vendorPayments.Select(p => new BankLedgerEntryVm
        {
            Date      = p.Date,
            Reference = p.ReferenceNumber,
            Entity    = p.VendorName,
            EntryType = "VendorPayment",
            Bank      = p.BankName,
            Debit     = 0,
            Credit    = p.Amount,
            Notes     = p.Notes
        }))
        .Concat(carrierPayments.Select(p => new BankLedgerEntryVm
        {
            Date      = p.Date,
            Reference = p.ReferenceNumber,
            Entity    = p.CarrierName,
            EntryType = "CarrierPayment",
            Bank      = p.BankName,
            Debit     = 0,
            Credit    = p.Amount,
            Notes     = p.Notes
        }))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.Reference)
        .ToList();

        decimal running = 0;
        foreach (var e in entries) { running += e.Debit - e.Credit; e.Balance = running; }

        ViewBag.BankFilter  = bank;
        ViewBag.DateFrom    = dateFrom;
        ViewBag.DateTo      = dateTo;
        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.NetBalance  = entries.Sum(e => e.Debit) - entries.Sum(e => e.Credit);

        return View(entries);
    }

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
            MaterialType = i.MaterialTypeDisplay, DestinationName = i.DestinationName,
            Weight = i.Weight, UnitPrice = i.UnitPrice, BeforeTax = i.Total, Vat = i.Tax,
            IsMatched = i.Status == InvoiceStatus.Matched
        })
        .Concat(receipts.Select(r => new AccountEntryVm
        {
            Date = r.Date, Description = $"RCP — {r.ReferenceNumber}", Reference = r.ReferenceNumber,
            Debit = 0, Credit = r.Amount, SourceType = "CashReceipt", SourceId = r.Id
        }))
        .OrderBy(e => e.Date).ThenBy(e => e.SourceType).ToList();

        decimal running = 0;
        foreach (var e in entries) { running += e.Debit - e.Credit; e.Balance = running; }
        return entries.OrderByDescending(e => int.TryParse(e.Reference, out var n) ? n : -1).ThenByDescending(e => e.Reference).ToList();
    }

    private async Task<List<AccountEntryVm>> BuildVendorEntries(Guid vendorId, DateTime? dateFrom, DateTime? dateTo)
    {
        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            VendorId = vendorId, InvoiceType = InvoiceType.Vendor,
            DateFrom = dateFrom, DateTo = dateTo
        });
        var payments = await _vendorPaymentService.GetByVendorAsync(vendorId);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date.Date >= dateFrom.Value.Date).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date.Date <= dateTo.Value.Date).ToList();

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date = i.InvoiceDate, Description = $"RV — {i.InvoiceNumber}", Reference = i.InvoiceNumber,
            Debit = 0, Credit = i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0),
            SourceType = "VendorReceipt", SourceId = i.Id,
            CarrierName = i.CarrierName, VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay, Weight = i.Weight,
            UnitPrice = i.UnitPrice, BeforeTax = i.Total, Vat = i.Tax,
            IsMatched = i.Status == InvoiceStatus.Matched
        })
        .Concat(payments.Select(p => new AccountEntryVm
        {
            Date = p.Date, Description = $"VPM — {p.ReferenceNumber}", Reference = p.ReferenceNumber,
            Debit = p.Amount, Credit = 0, SourceType = "VendorPayment", SourceId = p.Id
        }))
        .OrderBy(e => e.Date).ThenBy(e => e.SourceType).ToList();

        decimal running = 0;
        foreach (var e in entries) { running += e.Credit - e.Debit; e.Balance = running; }
        return entries.OrderByDescending(e => int.TryParse(e.Reference, out var n) ? n : -1).ThenByDescending(e => e.Reference).ToList();
    }

    private async Task<List<AccountEntryVm>> BuildCarrierEntries(Guid carrierId, DateTime? dateFrom, DateTime? dateTo,
        bool useAfterTax = true)
    {
        var invoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto
        {
            CarrierId = carrierId, InvoiceType = InvoiceType.Carrier,
            DateFrom = dateFrom, DateTo = dateTo
        });
        var payments = await _carrierPaymentService.GetByCarrierAsync(carrierId);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date.Date >= dateFrom.Value.Date).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date.Date <= dateTo.Value.Date).ToList();

        var entries = invoices.Select(i => new AccountEntryVm
        {
            Date = i.InvoiceDate, Description = $"RV — {i.InvoiceNumber}", Reference = i.InvoiceNumber,
            Debit = 0, Credit = useAfterTax ? i.TotalAfterTax : i.Total, SourceType = "CarrierReceipt", SourceId = i.Id,
            VehiclePlate = i.CarrierVehicleNumber,
            MaterialType = i.MaterialTypeDisplay, Weight = i.Weight,
            UnitPrice = i.UnitPrice, BeforeTax = i.Total, Vat = i.Tax,
            IsMatched = i.Status == InvoiceStatus.Matched
        })
        .Concat(payments.Select(p => new AccountEntryVm
        {
            Date = p.Date, Description = $"CPM — {p.ReferenceNumber}", Reference = p.ReferenceNumber,
            Debit = p.Amount, Credit = 0, SourceType = "CarrierPayment", SourceId = p.Id
        }))
        .OrderBy(e => e.Date).ThenBy(e => e.SourceType).ToList();

        decimal running = 0;
        foreach (var e in entries) { running += e.Credit - e.Debit; e.Balance = running; }
        return entries.OrderByDescending(e => int.TryParse(e.Reference, out var n) ? n : -1).ThenByDescending(e => e.Reference).ToList();
    }

    // ── Equipment Company Payment Vouchers ────────────────────────────────────

    private const int EqCompanyPaymentPageSize = 20;

    // Redirect to unified VendorPayments page
    public IActionResult EquipmentCompanyPayments(Guid? companyId) =>
        RedirectToAction(nameof(VendorPayments), new { ecCompanyId = companyId });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEquipmentCompanyPayment(CreateEquipmentCompanyPaymentDto dto)
    {
        if (!User.HasPermission(Permissions.Vouchers.Add)) return Forbid();
        if (dto.Date.Date > DateTime.Today)
            ModelState.AddModelError("Date", "Date cannot be in the future.");
        if (dto.Amount <= 0)
            ModelState.AddModelError("Amount", "Amount must be greater than zero.");

        if (!ModelState.IsValid)
        {
            var errors = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = errors;
            return RedirectToAction(nameof(VendorPayments), new { ecCompanyId = dto.EquipmentCompanyId });
        }

        var pmt = await _eqCompanyPaymentService.CreateAsync(dto);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Created", "EquipmentCompanyPayment", pmt.Id.ToString(),
            $"{pmt.ReferenceNumber} — {pmt.EquipmentCompanyName} — {pmt.Amount:N2} SAR");
        TempData["Success"] = "Payment voucher saved.";
        return RedirectToAction(nameof(VendorPayments), new { ecCompanyId = dto.EquipmentCompanyId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEquipmentCompanyPayment(Guid id, Guid companyId)
    {
        if (!User.HasPermission(Permissions.Vouchers.Delete)) return Forbid();
        await _eqCompanyPaymentService.DeleteAsync(id);
        await _audit.LogAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "",
            User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity?.Name ?? "",
            "Deleted", "EquipmentCompanyPayment", id.ToString(), id.ToString());
        TempData["Success"] = "Payment deleted.";
        return RedirectToAction(nameof(VendorPayments), new { ecCompanyId = companyId });
    }

    public async Task<IActionResult> PrintEquipmentCompanyPayment(Guid id)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        var payment = await _eqCompanyPaymentService.GetByIdAsync(id);
        if (payment == null) return NotFound();
        return View(payment);
    }

    // ── Equipment Company Account Statement ────────────────────────────────────

    public async Task<IActionResult> EquipmentCompanyAccount(Guid? companyId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        SetCompanyViewBag();
        var companies = await _eqCompanyService.GetAllAsync();
        ViewBag.Companies          = companies;
        ViewBag.Vendors            = await _vendorService.GetAllAsync();
        ViewBag.SelectedCompanyId  = companyId;
        ViewBag.DateFrom           = dateFrom;
        ViewBag.DateTo             = dateTo;

        if (!companyId.HasValue)
            return View(new List<AccountEntryVm>());

        var selCompany = companies.FirstOrDefault(c => c.Id == companyId);
        ViewBag.SelectedCompany = selCompany;

        // PreviousBalance = amount we owe the company (positive = our liability, same sign as Credits)
        decimal storedOb = selCompany?.PreviousBalance ?? 0m;

        var allCompanyCards = await _eqCardService.GetAllWithDaysForCompanyAsync(companyId.Value);

        bool useAfterTax = selCompany?.UseAfterTax ?? true;

        decimal autoOb = 0m;
        if (dateFrom.HasValue)
        {
            // Sum only the days that fall before dateFrom for each card.
            // A card spanning multiple months must only contribute its pre-period days
            // to the opening balance, not the whole card total.
            foreach (var card in allCompanyCards)
            {
                var preDays = card.Days.Where(d => d.Date.Date < dateFrom.Value.Date).ToList();
                if (!preDays.Any()) continue;
                var preNet = Math.Round(preDays.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
                var preTax = Math.Round(preNet * 0.15m, 2);
                autoOb += useAfterTax ? preNet + preTax : preNet;
            }
            var allPayments = await _eqCompanyPaymentService.GetByCompanyAsync(companyId.Value);
            var prePayments = allPayments.Where(p => p.Date.Date < dateFrom.Value.Date);
            autoOb -= prePayments.Sum(p => p.Amount);
        }

        decimal effectiveOb = storedOb + autoOb;
        ViewBag.StoredOpeningBalance    = storedOb;
        ViewBag.EffectiveOpeningBalance = effectiveOb;

        // Build one entry per card with the partial hours/amount for days within the period only.
        // A card with days in Sep and Oct correctly appears in both monthly filters.
        var cardEntries = new List<AccountEntryVm>();
        foreach (var card in allCompanyCards)
        {
            var periodDays = card.Days.AsEnumerable();
            if (dateFrom.HasValue) periodDays = periodDays.Where(d => d.Date.Date >= dateFrom.Value.Date);
            if (dateTo.HasValue)   periodDays = periodDays.Where(d => d.Date.Date <= dateTo.Value.Date);
            var daysList = periodDays.OrderBy(d => d.Date).ToList();

            if (!daysList.Any()) continue;
            decimal periodHours  = daysList.Sum(d => d.WorkingHours);
            decimal periodNet    = Math.Round(daysList.Sum(d => d.WorkingHours * (d.HourPrice ?? card.HourPrice)), 2);
            decimal periodTax    = Math.Round(periodNet * 0.15m, 2);
            decimal periodCredit = useAfterTax ? periodNet + periodTax : periodNet;

            cardEntries.Add(new AccountEntryVm
            {
                Date         = daysList.Any() ? daysList.First().Date : card.CreatedDate,
                Description  = $"كرت معدة — {card.CardNumber}",
                Reference    = card.CardNumber,
                Debit        = 0,
                Credit       = periodCredit,
                SourceType   = "EquipmentCard",
                SourceId     = card.Id,
                CarrierName  = card.EquipmentName,
                VehiclePlate = card.PlateNumber,
                Weight       = periodHours,
                UnitPrice    = card.HourPrice,
                BeforeTax    = periodNet,
                Vat          = periodTax
            });
        }

        // Period payments
        var payments = await _eqCompanyPaymentService.GetByCompanyAsync(companyId.Value);
        if (dateFrom.HasValue) payments = payments.Where(p => p.Date.Date >= dateFrom.Value.Date).ToList();
        if (dateTo.HasValue)   payments = payments.Where(p => p.Date.Date <= dateTo.Value.Date).ToList();

        var entries = cardEntries
        .Concat(payments.Select(p => new AccountEntryVm
        {
            Date        = p.Date,
            Description = $"سند صرف — {p.ReferenceNumber} ({p.PaymentMethodDisplay})",
            Reference   = p.ReferenceNumber,
            Debit       = p.Amount,
            Credit      = 0,
            SourceType  = "EquipmentCompanyPayment",
            SourceId    = p.Id
        }))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.SourceType)
        .ToList();

        decimal running = effectiveOb;
        foreach (var e in entries)
        {
            running += e.Credit - e.Debit;
            e.Balance = running;
        }

        entries = entries
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.SourceType)
            .ToList();

        ViewBag.TotalCredit = entries.Sum(e => e.Credit);
        ViewBag.TotalDebit  = entries.Sum(e => e.Debit);
        ViewBag.NetBalance  = effectiveOb + (decimal)ViewBag.TotalCredit - (decimal)ViewBag.TotalDebit;
        ViewBag.TotalHours      = entries.Where(e => e.SourceType == "EquipmentCard").Sum(e => e.Weight ?? 0m);
        ViewBag.TotalBeforeTax  = entries.Where(e => e.SourceType == "EquipmentCard").Sum(e => e.BeforeTax ?? 0m);

        const int eqPageSize = 20;
        int eqTotal  = entries.Count;
        int eqPages  = Math.Max(1, (int)Math.Ceiling(eqTotal / (double)eqPageSize));
        page = Math.Max(1, Math.Min(page, eqPages));

        decimal eqPageOb = effectiveOb;
        if (page > 1)
            eqPageOb = entries[(page - 1) * eqPageSize - 1].Balance;

        ViewBag.Page               = page;
        ViewBag.TotalPages         = eqPages;
        ViewBag.TotalCount         = eqTotal;
        ViewBag.FirstRowNum        = (page - 1) * eqPageSize + 1;
        ViewBag.PageOpeningBalance = eqPageOb;

        return View(entries.Skip((page - 1) * eqPageSize).Take(eqPageSize).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEquipmentCompanyOpeningBalance(Guid companyId, decimal openingBalance,
        string? balanceType, string? dateFrom, string? dateTo)
    {
        if (!User.HasPermission(Permissions.Vouchers.Edit)) return Forbid();
        // Credit = we owe them (stored positive); Debit = they owe us (stored negative)
        var signed = balanceType == "Credit" ? Math.Abs(openingBalance) : -Math.Abs(openingBalance);
        await _eqCompanyService.SetOpeningBalanceAsync(companyId, signed);
        return RedirectToAction("EquipmentCompanyAccount", new { companyId, dateFrom, dateTo });
    }

    // ── Equipment Company Balances ─────────────────────────────────────────────

    public async Task<IActionResult> EquipmentCompanyBalances()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        var companies     = await _eqCompanyService.GetAllAsync();
        var allPayments   = await _eqCompanyPaymentService.GetAllAsync();

        var paymentsByCompany = allPayments.GroupBy(p => p.EquipmentCompanyId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var companyCardTotals = new Dictionary<Guid, (decimal BeforeTax, decimal AfterTax)>();
        foreach (var company in companies)
        {
            var (netAmount, totalDue) = await _eqCardService.GetTotalsByCompanyAsync(company.Id);
            companyCardTotals[company.Id] = (netAmount, totalDue);
        }

        var rows = companies.Select(c =>
        {
            var ob         = c.PreviousBalance;
            var (beforeTax, afterTax) = companyCardTotals.GetValueOrDefault(c.Id, (0m, 0m));
            var totalCards = c.UseAfterTax ? afterTax : beforeTax;
            var totalPaid  = paymentsByCompany.GetValueOrDefault(c.Id, 0m);
            return new EquipmentCompanyBalanceVm
            {
                CompanyId      = c.Id,
                CompanyName    = c.Name,
                OpeningBalance = ob,
                TotalCards     = totalCards,
                TotalPaid      = totalPaid,
                Balance        = -ob + totalCards - totalPaid,
                UseAfterTax    = c.UseAfterTax
            };
        })
        .OrderByDescending(r => r.Balance)
        .ToList();

        return View(rows);
    }

    // ── Liabilities & Receivables ────────────────────────────────────────────

    public async Task<IActionResult> LiabilitiesAndReceivables()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();

        // ── Receivables: customers with positive balance ─────────────────
        var customers        = await _customerService.GetAllAsync();
        var custInvoices     = (await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Customer }))
            .Where(i => i.InvoiceType == InvoiceType.Customer).ToList();
        var sandCustInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.SandCustomer });
        var custReceipts     = await _receiptService.GetAllAsync();

        var custInvMap     = custInvoices.GroupBy(i => i.CustomerId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax));
        var sandCustInvMap = sandCustInvoices.GroupBy(i => i.CustomerId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax));
        var custRecMap     = custReceipts.GroupBy(r => r.CustomerId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));

        var receivables = customers
            .Select(c => new LiabilityReceivableRow
            {
                Id       = c.Id,
                Name     = c.Name,
                Category = "Customer",
                Balance  = c.OpeningBalance
                           + custInvMap.GetValueOrDefault(c.Id, 0m)
                           + sandCustInvMap.GetValueOrDefault(c.Id, 0m)
                           - custRecMap.GetValueOrDefault(c.Id, 0m)
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        // ── Liabilities: vendors with positive balance ────────────────────
        var vendors      = await _vendorService.GetAllAsync();
        var vendInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Vendor });
        var vendPayments = await _vendorPaymentService.GetAllAsync();

        var vendInvMap = vendInvoices.GroupBy(i => i.VendorId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0)));
        var vendPayMap = vendPayments.GroupBy(p => p.VendorId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var vendorBalanceRows = vendors
            .Select(v => new LiabilityReceivableRow
            {
                Id       = v.Id,
                Name     = v.Name,
                Category = "Vendor",
                Balance  = -v.OpeningBalance
                           + vendInvMap.GetValueOrDefault(v.Id, 0m)
                           - vendPayMap.GetValueOrDefault(v.Id, 0m)
            })
            .ToList();

        var vendorLiabilities  = vendorBalanceRows.Where(r => r.Balance > 0).OrderByDescending(r => r.Balance).ToList();
        var vendorReceivables  = vendorBalanceRows
            .Where(r => r.Balance < 0)
            .Select(r => new LiabilityReceivableRow { Id = r.Id, Name = r.Name, Category = "Vendor", Balance = -r.Balance })
            .OrderByDescending(r => r.Balance)
            .ToList();

        // ── Liabilities: carriers with positive balance ───────────────────
        var carriers      = await _carrierService.GetAllAsync();
        var carrInvoices  = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Carrier });
        var sandCarrInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.SandCarrier });
        var carrPayments  = await _carrierPaymentService.GetAllAsync();

        var carrTaxMap = carriers.ToDictionary(c => c.Id, c => c.UseAfterTax);
        var carrInvMap = carrInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => carrTaxMap.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var sandCarrInvMap = sandCarrInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => carrTaxMap.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var carrPayMap = carrPayments.GroupBy(p => p.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var carrierLiabilities = carriers
            .Select(c => new LiabilityReceivableRow
            {
                Id       = c.Id,
                Name     = c.Name,
                Category = "Carrier",
                Balance  = -c.OpeningBalance
                           + carrInvMap.GetValueOrDefault(c.Id, 0m)
                           + sandCarrInvMap.GetValueOrDefault(c.Id, 0m)
                           - carrPayMap.GetValueOrDefault(c.Id, 0m)
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        // ── Liabilities: equipment companies with positive balance ─────────
        var eqCompanies  = await _eqCompanyService.GetAllAsync();
        var eqPaymentAll = await _eqCompanyPaymentService.GetAllAsync();

        var eqPayMap = eqPaymentAll.GroupBy(p => p.EquipmentCompanyId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var eqCardTotals = new Dictionary<Guid, (decimal Net, decimal Due)>();
        foreach (var co in eqCompanies)
        {
            var (net, due) = await _eqCardService.GetTotalsByCompanyAsync(co.Id);
            eqCardTotals[co.Id] = (net, due);
        }

        var eqLiabilities = eqCompanies
            .Select(c =>
            {
                var (net, due) = eqCardTotals.GetValueOrDefault(c.Id, (0m, 0m));
                var totalCards = c.UseAfterTax ? due : net;
                return new LiabilityReceivableRow
                {
                    Id       = c.Id,
                    Name     = c.Name,
                    Category = "Equipment",
                    Balance  = c.PreviousBalance + totalCards - eqPayMap.GetValueOrDefault(c.Id, 0m)
                };
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        var employees = await _employeeService.GetAllAsync();
        var employeeLiabilities = employees
            .Select(e => new LiabilityReceivableRow
            {
                Id       = e.Id,
                Name     = e.Name,
                Category = "Employee",
                Balance  = e.Balance
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        var liabilities = vendorLiabilities
            .Concat(carrierLiabilities)
            .Concat(eqLiabilities)
            .Concat(employeeLiabilities)
            .ToList();

        receivables = receivables
            .Concat(vendorReceivables)
            .OrderByDescending(r => r.Balance)
            .ToList();

        ViewBag.Receivables      = receivables;
        ViewBag.Liabilities      = liabilities;
        ViewBag.TotalReceivables = receivables.Sum(r => r.Balance);
        ViewBag.TotalLiabilities = liabilities.Sum(r => r.Balance);

        return View();
    }

    private async Task<(List<LiabilityReceivableRow> Receivables, List<LiabilityReceivableRow> Liabilities)> GetLRDataAsync()
    {
        var customers        = await _customerService.GetAllAsync();
        var custInvoices     = (await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Customer }))
            .Where(i => i.InvoiceType == InvoiceType.Customer).ToList();
        var sandCustInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.SandCustomer });
        var custReceipts     = await _receiptService.GetAllAsync();

        var custInvMap     = custInvoices.GroupBy(i => i.CustomerId).ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax));
        var sandCustInvMap = sandCustInvoices.GroupBy(i => i.CustomerId).ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax));
        var custRecMap     = custReceipts.GroupBy(r => r.CustomerId).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));

        var receivables = customers
            .Select(c => new LiabilityReceivableRow
            {
                Id       = c.Id,
                Name     = c.Name,
                Category = "Customer",
                Balance  = c.OpeningBalance
                           + custInvMap.GetValueOrDefault(c.Id, 0m)
                           + sandCustInvMap.GetValueOrDefault(c.Id, 0m)
                           - custRecMap.GetValueOrDefault(c.Id, 0m)
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        var vendors      = await _vendorService.GetAllAsync();
        var vendInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Vendor });
        var vendPayments = await _vendorPaymentService.GetAllAsync();

        var vendInvMap = vendInvoices.GroupBy(i => i.VendorId).ToDictionary(g => g.Key, g => g.Sum(i => i.TotalAfterTax + (i.MaterialType == MaterialType.Diesel ? i.TransportPrice : 0)));
        var vendPayMap = vendPayments.GroupBy(p => p.VendorId).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var vendorBalanceRowsLR = vendors
            .Select(v => new LiabilityReceivableRow
            {
                Id       = v.Id,
                Name     = v.Name,
                Category = "Vendor",
                Balance  = -v.OpeningBalance
                           + vendInvMap.GetValueOrDefault(v.Id, 0m)
                           - vendPayMap.GetValueOrDefault(v.Id, 0m)
            })
            .ToList();

        var vendorLiabilities = vendorBalanceRowsLR.Where(r => r.Balance > 0).OrderByDescending(r => r.Balance).ToList();
        var vendorReceivablesLR = vendorBalanceRowsLR
            .Where(r => r.Balance < 0)
            .Select(r => new LiabilityReceivableRow { Id = r.Id, Name = r.Name, Category = "Vendor", Balance = -r.Balance })
            .OrderByDescending(r => r.Balance)
            .ToList();

        receivables = receivables.Concat(vendorReceivablesLR).OrderByDescending(r => r.Balance).ToList();

        var carriers         = await _carrierService.GetAllAsync();
        var carrInvoices     = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.Carrier });
        var sandCarrInvoices = await _invoiceService.GetAllAsync(new InvoiceFilterDto { InvoiceType = InvoiceType.SandCarrier });
        var carrPayments     = await _carrierPaymentService.GetAllAsync();

        var carrTaxMap     = carriers.ToDictionary(c => c.Id, c => c.UseAfterTax);
        var carrInvMap     = carrInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => carrTaxMap.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var sandCarrInvMap = sandCarrInvoices.GroupBy(i => i.CarrierId)
            .ToDictionary(g => g.Key, g => g.Sum(i => carrTaxMap.GetValueOrDefault(g.Key, true) ? i.TotalAfterTax : i.Total));
        var carrPayMap     = carrPayments.GroupBy(p => p.CarrierId).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var carrierLiabilities = carriers
            .Select(c => new LiabilityReceivableRow
            {
                Id       = c.Id,
                Name     = c.Name,
                Category = "Carrier",
                Balance  = -c.OpeningBalance
                           + carrInvMap.GetValueOrDefault(c.Id, 0m)
                           + sandCarrInvMap.GetValueOrDefault(c.Id, 0m)
                           - carrPayMap.GetValueOrDefault(c.Id, 0m)
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        var eqCompanies  = await _eqCompanyService.GetAllAsync();
        var eqPaymentAll = await _eqCompanyPaymentService.GetAllAsync();

        var eqPayMap = eqPaymentAll.GroupBy(p => p.EquipmentCompanyId).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var eqCardTotals = new Dictionary<Guid, (decimal Net, decimal Due)>();
        foreach (var co in eqCompanies)
        {
            var (net, due) = await _eqCardService.GetTotalsByCompanyAsync(co.Id);
            eqCardTotals[co.Id] = (net, due);
        }

        var eqLiabilities = eqCompanies
            .Select(c =>
            {
                var (net, due) = eqCardTotals.GetValueOrDefault(c.Id, (0m, 0m));
                var totalCards = c.UseAfterTax ? due : net;
                return new LiabilityReceivableRow
                {
                    Id       = c.Id,
                    Name     = c.Name,
                    Category = "Equipment",
                    Balance  = c.PreviousBalance + totalCards - eqPayMap.GetValueOrDefault(c.Id, 0m)
                };
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        var employeesLR = await _employeeService.GetAllAsync();
        var employeeLiabilitiesLR = employeesLR
            .Select(e => new LiabilityReceivableRow
            {
                Id       = e.Id,
                Name     = e.Name,
                Category = "Employee",
                Balance  = e.Balance
            })
            .Where(r => r.Balance > 0)
            .OrderByDescending(r => r.Balance)
            .ToList();

        var liabilities = vendorLiabilities
            .Concat(carrierLiabilities)
            .Concat(eqLiabilities)
            .Concat(employeeLiabilitiesLR)
            .ToList();

        return (receivables, liabilities);
    }

    public async Task<IActionResult> ExportReceivablesPdf()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        bool isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var (receivables, _) = await GetLRDataAsync();
        var bytes = BuildLRPdf(isAr, "Receivables", "الذمم المدينة", showType: true,
            receivables.Select(r => (r.Name, r.Category, r.Balance)).ToList());
        return File(bytes, "application/pdf", $"Receivables_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportLiabilitiesPdf()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        bool isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var (_, liabilities) = await GetLRDataAsync();
        var bytes = BuildLRPdf(isAr, "Liabilities", "الذمم الدائنة", showType: true,
            liabilities.Select(r => (r.Name, r.Category, r.Balance)).ToList());
        return File(bytes, "application/pdf", $"Liabilities_{DateTime.Today:yyyy-MM-dd}.pdf");
    }

    public async Task<IActionResult> ExportReceivablesExcel()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        bool isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var (receivables, _) = await GetLRDataAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(isAr ? "الذمم المدينة" : "Receivables");
        ws.RightToLeft = isAr;

        string companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        ws.Cell(1, 1).Value = companyName;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = $"{(isAr ? "تاريخ الطباعة" : "Printed")}: {DateTime.Now:yyyy-MM-dd HH:mm}";

        var recHeaders = isAr ? new[] { "#", "الاسم", "الرصيد" } : new[] { "#", "Name", "Balance" };
        for (int i = 0; i < recHeaders.Length; i++)
        {
            ws.Cell(4, i + 1).Value = recHeaders[i];
            ws.Cell(4, i + 1).Style.Font.Bold = true;
            ws.Cell(4, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#0a2947");
            ws.Cell(4, i + 1).Style.Font.FontColor = XLColor.White;
        }

        int recRow = 5, recNum = 0;
        foreach (var r in receivables)
        {
            recNum++;
            ws.Cell(recRow, 1).Value = recNum;
            ws.Cell(recRow, 2).Value = r.Name;
            ws.Cell(recRow, 3).Value = r.Balance;
            if (recRow % 2 == 0) ws.Row(recRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8fafc");
            recRow++;
        }

        ws.Cell(recRow, 1).Value = isAr ? "الإجمالي" : "Total";
        ws.Cell(recRow, 3).Value = receivables.Sum(r => r.Balance);
        ws.Row(recRow).Style.Font.Bold = true;
        ws.Row(recRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();

        using var recStream = new MemoryStream();
        workbook.SaveAs(recStream);
        return File(recStream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Receivables_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    public async Task<IActionResult> ExportLiabilitiesExcel()
    {
        if (!User.HasPermission(Permissions.Vouchers.View)) return Forbid();
        bool isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
        var (_, liabilities) = await GetLRDataAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(isAr ? "الذمم الدائنة" : "Liabilities");
        ws.RightToLeft = isAr;

        string companyName = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        ws.Cell(1, 1).Value = companyName;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = $"{(isAr ? "تاريخ الطباعة" : "Printed")}: {DateTime.Now:yyyy-MM-dd HH:mm}";

        var liabHeaders = isAr
            ? new[] { "#", "الاسم", "النوع", "الرصيد" }
            : new[] { "#", "Name", "Type", "Balance" };
        for (int i = 0; i < liabHeaders.Length; i++)
        {
            ws.Cell(4, i + 1).Value = liabHeaders[i];
            ws.Cell(4, i + 1).Style.Font.Bold = true;
            ws.Cell(4, i + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#0a2947");
            ws.Cell(4, i + 1).Style.Font.FontColor = XLColor.White;
        }

        int liabRow = 5, liabNum = 0;
        foreach (var r in liabilities)
        {
            liabNum++;
            string typeLabel = isAr
                ? r.Category switch { "Vendor" => "مورد", "Carrier" => "ناقل", "Equipment" => "معدات", "Employee" => "موظف", _ => r.Category }
                : r.Category;
            ws.Cell(liabRow, 1).Value = liabNum;
            ws.Cell(liabRow, 2).Value = r.Name;
            ws.Cell(liabRow, 3).Value = typeLabel;
            ws.Cell(liabRow, 4).Value = r.Balance;
            if (liabRow % 2 == 0) ws.Row(liabRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8fafc");
            liabRow++;
        }

        ws.Cell(liabRow, 1).Value = isAr ? "الإجمالي" : "Total";
        ws.Cell(liabRow, 4).Value = liabilities.Sum(r => r.Balance);
        ws.Row(liabRow).Style.Font.Bold = true;
        ws.Row(liabRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#fef9c3");
        ws.Columns().AdjustToContents();

        using var liabStream = new MemoryStream();
        workbook.SaveAs(liabStream);
        return File(liabStream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Liabilities_{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    private byte[] BuildLRPdf(bool isAr, string titleEn, string titleAr, bool showType,
        List<(string Name, string Type, decimal Balance)> rows)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        string L(string en, string ar) => isAr ? ar : en;
        const string navy  = "#0A2947";
        const string totBg = "#fef9c3";
        const float  fz    = 8f;
        string logoPath = System.IO.Path.Combine(_env.WebRootPath, "uploads", "mihwar.png");
        string coName   = isAr ? (_config["CompanyInfo:NameAr"] ?? "") : (_config["CompanyInfo:NameEn"] ?? "");
        string coTax    = _config["CompanyInfo:TaxNumber"] ?? "";
        string printed  = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        return Document.Create(dc => dc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(20);
            page.DefaultTextStyle(s => s.FontSize(fz).FontFamily("Amiri"));

            page.Header().Column(hc =>
            {
                hc.Item().Row(hr =>
                {
                    if (System.IO.File.Exists(logoPath)) hr.ConstantItem(60).Image(logoPath).FitWidth();
                    else hr.ConstantItem(60);
                    hr.RelativeItem().PaddingLeft(8).Column(cc =>
                    {
                        cc.Item().Text(coName).Bold().FontSize(13).FontColor(navy).FontFamily("Amiri");
                        if (!string.IsNullOrEmpty(coTax))
                            cc.Item().Text(L("Tax #: ", "الرقم الضريبي: ") + coTax).FontSize(7.5f);
                    });
                    hr.RelativeItem().AlignRight().Column(cc =>
                    {
                        cc.Item().AlignRight().Text(L(titleEn, titleAr)).Bold().FontSize(13).FontColor(navy).FontFamily("Amiri");
                        cc.Item().AlignRight().Text(L("Printed: ", "طباعة: ") + printed).FontSize(7).FontColor("#888");
                    });
                });
                hc.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(navy);
            });

            page.Content().PaddingTop(10).Table(t =>
            {
                if (isAr)
                {
                    if (showType)
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(2); c.RelativeColumn(4); });
                        t.Header(h =>
                        {
                            foreach (var hdr in new[] { "الرصيد", "النوع", "الاسم" })
                                h.Cell().Background(navy).Padding(5).AlignCenter()
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                        });
                        int n = 0;
                        foreach (var (name, type, balance) in rows)
                        {
                            n++;
                            string bg = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            string typeAr = type switch { "Vendor" => "مورد", "Carrier" => "ناقل", "Equipment" => "معدات", "Employee" => "موظف", _ => type };
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(balance.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(typeAr).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(4).AlignRight().Text(name).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(4).AlignCenter().Text(rows.Sum(r => r.Balance).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(4);
                        t.Cell().Background(totBg).Padding(4).AlignRight().Text("الإجمالي").Bold().FontSize(fz).FontFamily("Amiri");
                    }
                    else
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(4); });
                        t.Header(h =>
                        {
                            foreach (var hdr in new[] { "الرصيد", "الاسم" })
                                h.Cell().Background(navy).Padding(5).AlignCenter()
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                        });
                        int n = 0;
                        foreach (var (name, _, balance) in rows)
                        {
                            n++;
                            string bg = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(balance.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(4).AlignRight().Text(name).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(4).AlignCenter().Text(rows.Sum(r => r.Balance).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(4).AlignRight().Text("الإجمالي").Bold().FontSize(fz).FontFamily("Amiri");
                    }
                }
                else
                {
                    if (showType)
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(4); c.RelativeColumn(2); c.RelativeColumn(2); });
                        t.Header(h =>
                        {
                            foreach (var hdr in new[] { "Name", "Type", "Balance" })
                                h.Cell().Background(navy).Padding(5).AlignCenter()
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                        });
                        int n = 0;
                        foreach (var (name, type, balance) in rows)
                        {
                            n++;
                            string bg = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            t.Cell().Background(bg).Padding(4).AlignLeft().Text(name).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(type).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(balance.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(4).AlignLeft().Text("Total").Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(4);
                        t.Cell().Background(totBg).Padding(4).AlignCenter().Text(rows.Sum(r => r.Balance).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    }
                    else
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(4); c.RelativeColumn(2); });
                        t.Header(h =>
                        {
                            foreach (var hdr in new[] { "Name", "Balance" })
                                h.Cell().Background(navy).Padding(5).AlignCenter()
                                    .Text(hdr).FontColor(Colors.White).Bold().FontSize(fz).FontFamily("Amiri");
                        });
                        int n = 0;
                        foreach (var (name, _, balance) in rows)
                        {
                            n++;
                            string bg = n % 2 == 0 ? "#f4f6f9" : Colors.White.ToString();
                            t.Cell().Background(bg).Padding(4).AlignLeft().Text(name).FontSize(fz).FontFamily("Amiri");
                            t.Cell().Background(bg).Padding(4).AlignCenter().Text(balance.ToString("N2")).FontSize(fz).FontFamily("Amiri");
                        }
                        t.Cell().Background(totBg).Padding(4).AlignLeft().Text("Total").Bold().FontSize(fz).FontFamily("Amiri");
                        t.Cell().Background(totBg).Padding(4).AlignCenter().Text(rows.Sum(r => r.Balance).ToString("N2")).Bold().FontSize(fz).FontFamily("Amiri");
                    }
                }
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span(L("Page ", "صفحة ")); x.CurrentPageNumber();
                x.Span(L(" of ", " من ")); x.TotalPages();
            });
        })).GeneratePdf();
    }
}

public class BankLedgerEntryVm
{
    public DateTime Date      { get; set; }
    public string Reference   { get; set; } = string.Empty;
    public string Entity      { get; set; } = string.Empty;
    public string EntryType   { get; set; } = string.Empty;
    public BankName? Bank     { get; set; }
    public decimal Debit      { get; set; }
    public decimal Credit     { get; set; }
    public decimal Balance    { get; set; }
    public string Notes       { get; set; } = string.Empty;
}

public class BankSummaryVm
{
    public BankName Bank       { get; set; }
    public decimal TotalDebit  { get; set; }
    public decimal TotalCredit { get; set; }
    public decimal NetBalance  => TotalDebit - TotalCredit;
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
    public string? CarrierName      { get; set; }
    public string? VehiclePlate     { get; set; }
    public string? MaterialType     { get; set; }
    public string? DestinationName  { get; set; }
    public decimal? Weight          { get; set; }
    public decimal? UnitPrice       { get; set; }
    public decimal? BeforeTax       { get; set; }
    public decimal? Vat             { get; set; }
    public bool IsMatched           { get; set; }
}

public class VendorBalanceVm
{
    public Guid    VendorId        { get; set; }
    public string  VendorName      { get; set; } = string.Empty;
    public decimal OpeningBalance  { get; set; }
    public decimal TotalInvoices   { get; set; }
    public decimal TotalPaid       { get; set; }
    public decimal Balance         { get; set; }
}

public class CustomerBalanceVm
{
    public Guid    CustomerId      { get; set; }
    public string  CustomerName    { get; set; } = string.Empty;
    public decimal OpeningBalance  { get; set; }
    public decimal TotalInvoices   { get; set; }
    public decimal TotalPaid       { get; set; }
    public decimal Balance         { get; set; }
}

public class CarrierBalanceVm
{
    public Guid    CarrierId       { get; set; }
    public string  CarrierName     { get; set; } = string.Empty;
    public decimal OpeningBalance  { get; set; }
    public decimal TotalInvoices   { get; set; }
    public decimal TotalPaid       { get; set; }
    public decimal Balance         { get; set; }
}

public class EquipmentCompanyBalanceVm
{
    public Guid    CompanyId       { get; set; }
    public string  CompanyName     { get; set; } = string.Empty;
    public decimal OpeningBalance  { get; set; }
    public decimal TotalCards      { get; set; }
    public decimal TotalPaid       { get; set; }
    public decimal Balance         { get; set; }
    public bool    UseAfterTax     { get; set; }
}

public class PaymentRowVm
{
    public Guid          Id              { get; set; }
    public string        ReferenceNumber { get; set; } = string.Empty;
    public DateTime      Date            { get; set; }
    public string        EntityName      { get; set; } = string.Empty;
    public Guid          EntityId        { get; set; }
    public string        RowType         { get; set; } = string.Empty; // "Vendor" | "Equipment"
    public PaymentMethod PaymentMethod   { get; set; }
    public BankName?     BankName        { get; set; }
    public decimal       Amount          { get; set; }
    public string        Notes           { get; set; } = string.Empty;
}

public class LiabilityReceivableRow
{
    public Guid    Id       { get; set; }
    public string  Name     { get; set; } = string.Empty;
    public string  Category { get; set; } = string.Empty;
    public decimal Balance  { get; set; }
}
