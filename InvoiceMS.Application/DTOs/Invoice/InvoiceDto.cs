using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Invoice;

public class InvoiceDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Description { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; }

    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;

    public Guid CarrierId { get; set; }
    public string CarrierName { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
}