using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Invoice;

public class InvoiceDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public InvoiceType InvoiceType { get; set; }
    public MaterialType MaterialType { get; set; }
    public string MaterialTypeDisplay
    {
        get
        {
            var isAr = System.Globalization.CultureInfo.CurrentCulture.Name.StartsWith("ar");
            return MaterialType switch
            {
                MaterialType.ThreeFourths    => "3/4",
                MaterialType.ThreeEighths    => "3/8",
                MaterialType.ThreeSixteenths => "3/16",
                MaterialType.Sand            => isAr ? "رمل" : "Sand",
                MaterialType.Block           => isAr ? "بلوك" : "Block",
                MaterialType.Subbase         => "صب بيز",
                _                            => MaterialType.ToString()
            };
        }
    }
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; }

    public decimal Weight { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public decimal Tax { get; set; }
    public decimal TotalAfterTax { get; set; }
    public decimal TransportPrice { get; set; }

    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;

    public Guid CarrierId { get; set; }
    public string CarrierName { get; set; } = string.Empty;

    public Guid VehicleId { get; set; }
    public string CarrierVehicleNumber { get; set; } = string.Empty;

    public string PlateNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public Guid? DestinationId   { get; set; }
    public string? DestinationName { get; set; }

    public Guid? ParentInvoiceId { get; set; }

    // Block material
    public Guid? BuyFromCustomerId { get; set; }
    public string BuyFromCustomerName { get; set; } = string.Empty;
    public decimal BuyPrice { get; set; }
    public Guid? SellToCustomerId { get; set; }
    public string SellToCustomerName { get; set; } = string.Empty;
    public decimal SalePrice { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime? UpdatedAt      { get; set; }
    public string?   UpdatedByName  { get; set; }
    public string?   UpdatedByEmail { get; set; }
}
