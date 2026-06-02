using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Invoice;

public class CreateInvoiceDto
{
    [Required(ErrorMessage = "Invoice number is required")]
    [MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Invoice date is required")]
    public DateTime InvoiceDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Total amount is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal TotalAmount { get; set; }

    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vendor is required")]
    public Guid VendorId { get; set; }

    [Required(ErrorMessage = "Carrier is required")]
    public Guid CarrierId { get; set; }

    [Required(ErrorMessage = "Customer is required")]
    public Guid CustomerId { get; set; }

    // Image handled separately via IFormFile in controller
    public string ImagePath { get; set; } = string.Empty;
}