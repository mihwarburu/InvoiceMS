namespace InvoiceMS.Domain.Entities;

public class AuditLog
{
    public Guid     Id         { get; set; }
    public string   UserId     { get; set; } = string.Empty;
    public string   UserEmail  { get; set; } = string.Empty;
    public string   UserName   { get; set; } = string.Empty;
    public string   Action     { get; set; } = string.Empty;   // Created / Updated / Deleted
    public string   EntityType { get; set; } = string.Empty;   // Invoice / Vendor / …
    public string   EntityId   { get; set; } = string.Empty;
    public string   EntityName { get; set; } = string.Empty;   // human-readable label
    public DateTime Timestamp  { get; set; } = DateTime.UtcNow;
}
