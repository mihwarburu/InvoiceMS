using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class JournalEntryLine
{
    public Guid       Id             { get; set; }
    public Guid       JournalEntryId { get; set; }
    public Guid       AccountNodeId  { get; set; }
    public decimal    Debit          { get; set; }
    public decimal    Credit         { get; set; }
    public string     Notes          { get; set; } = string.Empty;
    public PartyType  PartyType      { get; set; } = PartyType.None;
    public Guid?      PartyId        { get; set; }
    public string?    PartyName      { get; set; }

    public Guid?         CostCenterId  { get; set; }

    public JournalEntry  JournalEntry  { get; set; } = null!;
    public AccountNode   AccountNode   { get; set; } = null!;
    public CostCenter?   CostCenter    { get; set; }
}
