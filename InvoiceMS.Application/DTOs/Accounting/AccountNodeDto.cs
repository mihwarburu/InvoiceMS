using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Accounting;

public class AccountNodeDto
{
    public Guid        Id              { get; set; }
    public string      Code            { get; set; } = string.Empty;
    public string      NameAr          { get; set; } = string.Empty;
    public string      NameEn          { get; set; } = string.Empty;
    public AccountType AccountType     { get; set; }
    public Guid?       ParentId        { get; set; }
    public string?     ParentName      { get; set; }
    public bool        IsLeaf          { get; set; }
    public decimal     OpeningBalance  { get; set; }
    public decimal     Balance         { get; set; }

    public List<AccountNodeDto> Children { get; set; } = new();
}
