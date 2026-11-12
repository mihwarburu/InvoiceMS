using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.FixedAssets;

public class FixedAssetDto
{
    public Guid               Id                     { get; set; }
    public string             Name                   { get; set; } = string.Empty;
    public decimal            PurchasePrice          { get; set; }
    public DateTime           PurchaseDate           { get; set; }
    public FixedAssetCategory Category               { get; set; }
    public decimal            MonthlyDepreciation    { get; set; }
    public decimal            AccumulatedDepreciation { get; set; }
    public decimal            BookValue              { get; set; }
    public int                MonthsElapsed          { get; set; }
    public bool               IsFullyDepreciated     { get; set; }
}

public class DepreciationScheduleRow
{
    public int      MonthNumber    { get; set; }
    public DateTime PeriodDate     { get; set; }
    public decimal  Depreciation   { get; set; }
    public decimal  Accumulated    { get; set; }
    public decimal  BookValue      { get; set; }
    public bool     IsPosted       { get; set; }
    public Guid?    JournalEntryId { get; set; }
}
