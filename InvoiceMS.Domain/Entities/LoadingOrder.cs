using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class LoadingOrder
{
    public Guid Id { get; set; }
    public string OrderNumber  { get; set; } = string.Empty;
    public DateTime Date       { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string SupplierRef  { get; set; } = string.Empty;
    public string ReceiptNumber{ get; set; } = string.Empty;
    public string CrusherName  { get; set; } = string.Empty;
    public string ScreenNumber { get; set; } = string.Empty;
    public string Notes           { get; set; } = string.Empty;
    public Guid?  CustomerId      { get; set; }
    public string? DestinationName { get; set; }
    public bool IsMatched         { get; set; } = false;
    public DateTime? MatchedAt { get; set; }
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;

    public Guid?               PackageId { get; set; }
    public LoadingOrderPackage? Package  { get; set; }

    public ICollection<LoadingOrderItem> Items { get; set; } = new List<LoadingOrderItem>();
}

public class LoadingOrderItem
{
    public Guid Id             { get; set; }
    public Guid LoadingOrderId { get; set; }
    public LoadingOrder LoadingOrder { get; set; } = null!;

    public MaterialType MaterialType { get; set; }
    public string  Unit     { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price    { get; set; }
    public decimal Total    { get; set; }
}
