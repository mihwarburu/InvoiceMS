namespace InvoiceMS.Application.DTOs.Accounting;

public class JournalEntryDto
{
    public Guid     Id              { get; set; }
    public string   EntryNumber     { get; set; } = string.Empty;
    public DateTime Date            { get; set; }
    public string   DescriptionAr   { get; set; } = string.Empty;
    public string   DescriptionEn   { get; set; } = string.Empty;
    public string   Source          { get; set; } = string.Empty;
    public decimal  TotalDebit      { get; set; }
    public decimal  TotalCredit     { get; set; }
    public DateTime CreatedAt       { get; set; }

    public List<JournalEntryLineDto> Lines { get; set; } = new();
}

public class JournalEntryLineDto
{
    public Guid    Id            { get; set; }
    public Guid    AccountNodeId { get; set; }
    public string  AccountCode   { get; set; } = string.Empty;
    public string  AccountNameAr { get; set; } = string.Empty;
    public string  AccountNameEn { get; set; } = string.Empty;
    public decimal Debit         { get; set; }
    public decimal Credit        { get; set; }
    public string  Notes         { get; set; } = string.Empty;
    public string? PartyName        { get; set; }
    public string? CostCenterCode   { get; set; }
    public string? CostCenterNameAr { get; set; }
    public string? CostCenterNameEn { get; set; }
}
