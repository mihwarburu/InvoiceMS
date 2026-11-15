namespace InvoiceMS.Domain.Entities;

public class PartyImportedBalance
{
    public Guid     Id         { get; set; }
    public string   PartyType  { get; set; } = string.Empty; // "Supplier" | "Client"
    public string   PartyName  { get; set; } = string.Empty;
    public decimal  Amount     { get; set; }
    public DateTime ImportedAt { get; set; }
    public string   FileName   { get; set; } = string.Empty;
}
