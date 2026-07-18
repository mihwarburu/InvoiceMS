using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class VendorPayment
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;

    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
}
