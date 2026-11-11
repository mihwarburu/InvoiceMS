using System.ComponentModel.DataAnnotations;
using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Invoice;

public class CreateInvoiceDto
{
    [Required(ErrorMessage = "Invoice number is required")]
    [MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Invoice date is required")]
    [NotFutureDate]
    public DateTime InvoiceDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Invoice type is required")]
    public InvoiceType InvoiceType { get; set; }

    [Required(ErrorMessage = "Material type is required")]
    public MaterialType MaterialType { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "الوزن / الكمية لا يمكن أن تكون سالبة")]
    public decimal Weight { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Price must be 0 or greater")]
    public decimal UnitPrice { get; set; }

    public decimal Total { get; set; }
    public decimal Tax { get; set; }
    public decimal TotalAfterTax { get; set; }
    public decimal TotalAmount { get => TotalAfterTax; set => TotalAfterTax = value; }
    public decimal TransportPrice { get; set; }

    public string? Description { get; set; }

    public Guid VendorId { get; set; }

    public Guid VehicleId { get; set; }

    public Guid CarrierId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? DestinationId { get; set; }

    // Food invoice fields
    public decimal FoodAdditionsPrice { get; set; }

    // Block material fields
    public Guid? BuyFromCustomerId { get; set; }
    public decimal BuyPrice { get; set; }
    public Guid? SellToCustomerId { get; set; }
    public decimal SalePrice { get; set; }

    public string ImagePath { get; set; } = string.Empty;
}
