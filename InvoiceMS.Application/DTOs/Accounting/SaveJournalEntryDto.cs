namespace InvoiceMS.Application.DTOs.Accounting;

public class SaveJournalEntryDto
{
    public DateTime Date           { get; set; }
    public string?  DescriptionAr  { get; set; }
    public string?  DescriptionEn  { get; set; }

    public List<SaveJournalEntryLineDto> Lines { get; set; } = new();
}

public class SaveJournalEntryLineDto
{
    public Guid    AccountNodeId { get; set; }
    public decimal Debit         { get; set; }
    public decimal Credit        { get; set; }
    public string? Notes         { get; set; }
    public int     PartyType     { get; set; } = 0;
    public Guid?   PartyId       { get; set; }
    public string? PartyName     { get; set; }
    public Guid?   CostCenterId  { get; set; }
}
