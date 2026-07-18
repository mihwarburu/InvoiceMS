namespace InvoiceMS.Domain.Entities;

public class Customer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public decimal OpeningBalance { get; set; } = 0m;

    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}