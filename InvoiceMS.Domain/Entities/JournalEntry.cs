namespace InvoiceMS.Domain.Entities;

public class JournalEntry
{
    public Guid     Id              { get; set; }
    public string   EntryNumber     { get; set; } = string.Empty;
    public DateTime Date            { get; set; }
    public string   DescriptionAr   { get; set; } = string.Empty;
    public string   DescriptionEn   { get; set; } = string.Empty;
    public string   Source          { get; set; } = "Manual";
    public string   CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAt       { get; set; } = DateTime.UtcNow;

    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}
