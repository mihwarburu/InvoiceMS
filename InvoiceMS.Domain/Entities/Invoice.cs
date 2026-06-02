using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class Invoice
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.AwaitingOriginal;

    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;

    public Guid CarrierId { get; set; }
    public Carrier Carrier { get; set; } = null!;

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public MatchingLog? MatchingLog { get; set; }
}