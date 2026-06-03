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

    public decimal TotalPrice { get; set; }
    public string Description { get; set; } = string.Empty;

    public decimal? UnitPrice { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? PriceAfterTax { get; set; }
    public decimal? TransportPrice { get; set; }

    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;

    public Guid CarrierId { get; set; }
    public Carrier Carrier { get; set; } = null!;

    public Guid VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public Guid? ParentInvoiceId { get; set; }
    public Invoice? ParentInvoice { get; set; }
    public Invoice? CarrierInvoice { get; set; }

    public MatchingLog? MatchingLog { get; set; }
}
