namespace InvoiceMS.Domain.Entities;

public class FixedAssetDepreciation
{
    public Guid       Id             { get; set; }
    public Guid       FixedAssetId   { get; set; }
    public int        PeriodYear     { get; set; }
    public int        PeriodMonth    { get; set; }
    public decimal    Amount         { get; set; }
    public Guid       JournalEntryId { get; set; }

    public FixedAsset FixedAsset { get; set; } = null!;
}
