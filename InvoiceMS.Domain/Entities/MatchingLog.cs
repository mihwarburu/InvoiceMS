namespace InvoiceMS.Domain.Entities;

public class MatchingLog
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public DateTime MatchedAt { get; set; }
    public bool OriginalReceived { get; set; }
    public string Discrepancies { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}