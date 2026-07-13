using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceMS.Web.Controllers;

[Authorize]
public class VouchersController : Controller
{
    private readonly IInvoiceService  _invoiceService;
    private readonly ICustomerService _customerService;

    public VouchersController(IInvoiceService invoiceService, ICustomerService customerService)
    {
        _invoiceService  = invoiceService;
        _customerService = customerService;
    }

    public async Task<IActionResult> Index(Guid? customerId, DateTime? dateFrom, DateTime? dateTo)
    {
        var customers = await _customerService.GetAllAsync();
        ViewBag.Customers        = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.DateFrom         = dateFrom;
        ViewBag.DateTo           = dateTo;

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
}
