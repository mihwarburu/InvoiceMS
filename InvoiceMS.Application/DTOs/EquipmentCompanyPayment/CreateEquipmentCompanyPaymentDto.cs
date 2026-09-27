using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.EquipmentCompanyPayment;

public class CreateEquipmentCompanyPaymentDto
{
    public Guid EquipmentCompanyId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;
}
