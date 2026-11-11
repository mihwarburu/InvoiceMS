using System.ComponentModel.DataAnnotations;
using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Invoice;

public class EditInvoiceDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Invoice number is required")]
    [MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Invoice date is required")]
    [NotFutureDate]
    public DateTime InvoiceDate { get; set; }

    public InvoiceType InvoiceType { get; set; }
    public MaterialType MaterialType { get; set; }

    [Required(ErrorMessage = "Weight is required")]
    [Range(0, double.MaxValue, ErrorMessage = "الوزن / الكمية لا يمكن أن تكون سالبة")]
    public decimal Weight { get; set; }

    [Required(ErrorMessage = "Price is required")]
    [Range(0, double.MaxValue, ErrorMessage = "Price must be 0 or greater")]
    public decimal UnitPrice { get; set; }

    public decimal Total { get; set; }
    public decimal Tax { get; set; }
    public decimal TotalAfterTax { get; set; }
    public decimal TotalAmount { get => TotalAfterTax; set => TotalAfterTax = value; }
    public decimal TransportPrice { get; set; }

    public string? Description { get; set; }
    public string? ImagePath { get; set; }

    public Guid VendorId { get; set; }

    [Required(ErrorMessage = "Vehicle is required")]
    public Guid VehicleId { get; set; }

    public Guid CarrierId { get; set; }
    public Guid? CustomerId { get; set; }

    public Guid? DestinationId { get; set; }

    public string VehiclePlateNumber { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;

    // Block material
    public Guid? BuyFromCustomerId { get; set; }
    public decimal BuyPrice { get; set; }
    public Guid? SellToCustomerId { get; set; }
    public decimal SalePrice { get; set; }
}
