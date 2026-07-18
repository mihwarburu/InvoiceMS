using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.CarrierPayment;

public class CarrierPaymentDto
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public string PaymentMethodDisplay => PaymentMethod == PaymentMethod.Cash ? "Cash" : "Bank Transfer";
    public string BankNameDisplay => BankName.HasValue ? (BankName.Value == InvoiceMS.Domain.Enums.BankName.AlRajhi ? "بنك الراجحي" : "بنك الإنماء") : "";
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid CarrierId { get; set; }
    public string CarrierName { get; set; } = string.Empty;
}
