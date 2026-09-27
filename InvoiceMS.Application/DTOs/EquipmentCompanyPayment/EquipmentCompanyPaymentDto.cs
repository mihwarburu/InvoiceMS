using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.EquipmentCompanyPayment;

public class EquipmentCompanyPaymentDto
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
    public Guid EquipmentCompanyId { get; set; }
    public string EquipmentCompanyName { get; set; } = string.Empty;
}
