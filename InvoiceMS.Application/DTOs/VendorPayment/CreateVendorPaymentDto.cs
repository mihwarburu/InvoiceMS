using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.VendorPayment;

public class CreateVendorPaymentDto
{
    public Guid VendorId { get; set; }
    [NotFutureDate]
    public DateTime Date { get; set; } = DateTime.Today;
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;
}
