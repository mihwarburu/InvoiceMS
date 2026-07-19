using InvoiceMS.Application.Constants;
using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.CashReceipt;

public class CreateCashReceiptDto
{
    public Guid CustomerId { get; set; }
    [NotFutureDate]
    public DateTime Date { get; set; } = DateTime.Today;
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;
}
