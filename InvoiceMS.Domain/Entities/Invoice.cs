using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class Invoice
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public InvoiceType InvoiceType { get; set; }
    public MaterialType MaterialType { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.AwaitingOriginal;
    public string Description { get; set; } = string.Empty;

    // Weight
    public decimal Weight { get; set; }

    // Pricing
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }          // Price x Weight
    public decimal Tax { get; set; }            // Total x 15%
    public decimal TotalAfterTax { get; set; }  // Total + Tax

    // Carrier invoice only
    public decimal TransportPrice { get; set; }

    // Sand invoice only
    public string PlateNumber { get; set; } = string.Empty;

    public Guid? VendorId { get; set; }
    public Vendor? Vendor { get; set; }

    public Guid? CarrierId { get; set; }
    public Carrier? Carrier { get; set; }

    public Guid? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    // Food invoice only
    public decimal FoodAdditionsPrice { get; set; }

    // Block material only
    public Guid? BuyFromCustomerId { get; set; }
    public Customer? BuyFromCustomer { get; set; }
    public decimal BuyPrice { get; set; }

    public Guid? SellToCustomerId { get; set; }
    public Customer? SellToCustomer { get; set; }
    public decimal SalePrice { get; set; }

    public Guid? DestinationId { get; set; }
    public SandDestination? Destination { get; set; }

    public Guid? ParentInvoiceId { get; set; }
    public Invoice? ParentInvoice { get; set; }
    public Invoice? CarrierInvoice { get; set; }

    public MatchingLog? MatchingLog { get; set; }

    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public string? UpdatedByEmail { get; set; }
}
