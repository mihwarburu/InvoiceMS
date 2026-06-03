using System.ComponentModel.DataAnnotations;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Invoice;

public class CreateInvoiceDto
{
    [Required(ErrorMessage = "Invoice number is required")]
    [MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Invoice date is required")]
    public DateTime InvoiceDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Invoice type is required")]
    public InvoiceType InvoiceType { get; set; }

    [Required(ErrorMessage = "Material type is required")]
    public MaterialType MaterialType { get; set; }

    public decimal? UnitPrice { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? PriceAfterTax { get; set; }
    public decimal? TransportPrice { get; set; }

    [Required(ErrorMessage = "Total price is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Total must be greater than 0")]
    public decimal TotalAmount { get; set; }

    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vendor is required")]
    public Guid VendorId { get; set; }

    [Required(ErrorMessage = "Vehicle is required")]
    public Guid VehicleId { get; set; }

    public Guid CarrierId { get; set; }

    public Guid? CustomerId { get; set; }

    public string ImagePath { get; set; } = string.Empty;
}
