namespace InvoiceMS.Domain.Entities;

public class Carrier
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
