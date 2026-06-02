using InvoiceMS.Application.DTOs.Invoice;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InvoiceMS.Web.Controllers;

public class InvoicesController : Controller
{
    private readonly IInvoiceService _invoiceService;
    private readonly IVendorService _vendorService;
    private readonly ICarrierService _carrierService;
    private readonly ICustomerService _customerService;
    private readonly IWebHostEnvironment _env;

    public InvoicesController(
        IInvoiceService invoiceService,
        IVendorService vendorService,
        ICarrierService carrierService,
        ICustomerService customerService,
        IWebHostEnvironment env)
    {
        _invoiceService = invoiceService;
        _vendorService = vendorService;
        _carrierService = carrierService;
        _customerService = customerService;
        _env = env;
    }

    // GET: /Invoices
    public async Task<IActionResult> Index(InvoiceFilterDto filter)
    {
        var invoices = await _invoiceService.GetAllAsync(filter);

        ViewBag.Vendors = new SelectList(await _vendorService.GetAllAsync(), "Id", "Name", filter.VendorId);
        ViewBag.Carriers = new SelectList(await _carrierService.GetAllAsync(), "Id", "Name", filter.CarrierId);
        ViewBag.Customers = new SelectList(await _customerService.GetAllAsync(), "Id", "Name", filter.CustomerId);
        ViewBag.Filter = filter;

        return View(invoices);
    }

    // GET: /Invoices/Create
    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new CreateInvoiceDto { InvoiceDate = DateTime.Today });
    }

    // POST: /Invoices/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateInvoiceDto dto, IFormFile? imageFile)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(dto);
        }

        // Handle image upload
        if (imageFile != null && imageFile.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var ext = Path.GetExtension(imageFile.FileName).ToLower();

            if (!allowedExtensions.Contains(ext))
            {
                ModelState.AddModelError("imageFile", "Only JPG, PNG, or PDF files are allowed.");
                await PopulateDropdownsAsync();
                return View(dto);
            }

            var fileName = $"{Guid.NewGuid()}{ext}";
            var uploadPath = Path.Combine(_env.WebRootPath, "uploads", fileName);
            using var stream = new FileStream(uploadPath, FileMode.Create);
            await imageFile.CopyToAsync(stream);
            dto.ImagePath = "/uploads/" + fileName;
        }

        var id = await _invoiceService.CreateAsync(dto);
        TempData["Success"] = "Invoice created successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Invoices/Details/id
    public async Task<IActionResult> Details(Guid id)
    {
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();
        return View(invoice);
    }

    // GET: /Invoices/Edit/id
    public async Task<IActionResult> Edit(Guid id)
    {
        var invoice = await _invoiceService.GetByIdAsync(id);
        if (invoice == null) return NotFound();

        var dto = new EditInvoiceDto
        {
            Id = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            InvoiceDate = invoice.InvoiceDate,
            TotalAmount = invoice.TotalAmount,
            Description = invoice.Description,
            ImagePath = invoice.ImagePath,
            VendorId = invoice.VendorId,
            CarrierId = invoice.CarrierId,
            CustomerId = invoice.CustomerId
        };

        await PopulateDropdownsAsync();
        return View(dto);
    }

    // POST: /Invoices/Edit/id
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditInvoiceDto dto, IFormFile? imageFile)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(dto);
        }

        if (imageFile != null && imageFile.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var ext = Path.GetExtension(imageFile.FileName).ToLower();

            if (!allowedExtensions.Contains(ext))
            {
                ModelState.AddModelError("imageFile", "Only JPG, PNG, or PDF files are allowed.");
                await PopulateDropdownsAsync();
                return View(dto);
            }

            var fileName = $"{Guid.NewGuid()}{ext}";
            var uploadPath = Path.Combine(_env.WebRootPath, "uploads", fileName);
            using var stream = new FileStream(uploadPath, FileMode.Create);
            await imageFile.CopyToAsync(stream);
            dto.ImagePath = "/uploads/" + fileName;
        }

        await _invoiceService.UpdateAsync(dto);
        TempData["Success"] = "Invoice updated successfully.";
        return RedirectToAction(nameof(Details), new { dto.Id });
    }

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Vendors = new SelectList(
            await _vendorService.GetAllAsync(), "Id", "Name");
        ViewBag.Carriers = new SelectList(
            await _carrierService.GetAllAsync(), "Id", "Name");
        ViewBag.Customers = new SelectList(
            await _customerService.GetAllAsync(), "Id", "Name");
    }
}