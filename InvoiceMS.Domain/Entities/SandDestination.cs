namespace InvoiceMS.Domain.Entities;

public class SandDestination
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
