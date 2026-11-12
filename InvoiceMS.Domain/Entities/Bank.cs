namespace InvoiceMS.Domain.Entities;

public class Bank
{
    public Guid   Id            { get; set; }
    public string NameAr        { get; set; } = string.Empty;
    public string NameEn        { get; set; } = string.Empty;
    public string  AccountNumber { get; set; } = string.Empty;
    public string? BranchName   { get; set; }
    public Guid?   AccountNodeId { get; set; }
}
