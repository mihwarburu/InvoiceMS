using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Domain.Entities;

public class AccountNode
{
    public Guid   Id              { get; set; }
    public string Code            { get; set; } = string.Empty;
    public string NameAr          { get; set; } = string.Empty;
    public string NameEn          { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public Guid?  ParentId        { get; set; }
    public bool   IsLeaf          { get; set; } = true;
    public decimal OpeningBalance { get; set; } = 0m;
    public string Notes           { get; set; } = string.Empty;

    public AccountNode?            Parent   { get; set; }
    public ICollection<AccountNode> Children { get; set; } = new List<AccountNode>();
    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}
