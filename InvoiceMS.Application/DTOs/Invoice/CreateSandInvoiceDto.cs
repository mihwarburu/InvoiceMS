using System.ComponentModel.DataAnnotations;
using InvoiceMS.Application.Constants;

namespace InvoiceMS.Application.DTOs.Invoice;

public class CreateSandInvoiceDto
{
    [Required(ErrorMessage = "Invoice number is required")]
    [MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Invoice date is required")]
    [NotFutureDate]
    public DateTime InvoiceDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Customer is required")]
    public Guid CustomerId { get; set; }

    [Required(ErrorMessage = "Plate number is required")]
    [MaxLength(100)]
    public string PlateNumber { get; set; } = string.Empty;

    public Guid? VehicleId     { get; set; }
    public Guid? CarrierId     { get; set; }
    public Guid? DestinationId { get; set; }

    [Required(ErrorMessage = "Quantity is required")]
    [Range(0.001, double.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
    public decimal Quantity { get; set; }

    [Required(ErrorMessage = "Sale price is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Sale price must be greater than 0")]
    public decimal SalePrice { get; set; }

    [Required(ErrorMessage = "Carry price is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Carry price must be greater than 0")]
    public decimal CarryPrice { get; set; }

    public string? Description { get; set; }

    public bool CarrierTaxIncluded { get; set; } = true;
}
