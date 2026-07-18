using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class CashReceipt
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public BankName? BankName { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
}
