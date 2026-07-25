using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Invoice;

public class InvoiceFilterDto
{
    public string? InvoiceNumber { get; set; }
    public Guid? VendorId { get; set; }
    public Guid? CarrierId { get; set; }
    public Guid? CustomerId { get; set; }
    public InvoiceStatus? Status { get; set; }
    public InvoiceType? InvoiceType { get; set; }
    public MaterialType? MaterialType { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public int Page { get; set; } = 0; // 0 = no pagination (returns all)
}