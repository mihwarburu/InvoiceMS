using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class FixedAsset
{
    public Guid               Id                          { get; set; }
    public string             Name                        { get; set; } = string.Empty;
    public decimal            PurchasePrice               { get; set; }
    public DateTime           PurchaseDate                { get; set; }
    public FixedAssetCategory Category                    { get; set; }
    public Guid?              AssetAccountId              { get; set; }
    public Guid?              CreditAccountId             { get; set; }
    public Guid?              RegistrationJournalEntryId  { get; set; }
    public string             CreatedByUserId             { get; set; } = string.Empty;
    public DateTime           CreatedAt                   { get; set; } = DateTime.UtcNow;

    public ICollection<FixedAssetDepreciation> Depreciations { get; set; } = new List<FixedAssetDepreciation>();
}
