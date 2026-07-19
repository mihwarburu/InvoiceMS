using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.CarrierPayment;

public class CreateCarrierPaymentDto
{
    public Guid CarrierId { get; set; }
    [NotFutureDate]
    public DateTime Date { get; set; } = DateTime.Today;
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;
}
