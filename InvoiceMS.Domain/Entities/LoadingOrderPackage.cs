using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class LoadingOrderPackage
{
    public Guid   Id            { get; set; }
    public string PackageNumber { get; set; } = string.Empty;
    public int    TotalOrders   { get; set; }
    public PackageStatus Status { get; set; } = PackageStatus.Draft;
    public string? Notes        { get; set; }

    public string CreatedByUserId   { get; set; } = string.Empty;
    public string CreatedByUserName { get; set; } = string.Empty;

    public DateTime  CreatedAt   { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt  { get; set; }
    public string?   ReviewNote  { get; set; }

    public ICollection<LoadingOrder> LoadingOrders { get; set; } = new List<LoadingOrder>();
}
