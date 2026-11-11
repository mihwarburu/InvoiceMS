using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Accounting;

public class SaveAccountNodeDto
{
    public Guid?       Id             { get; set; }
    public string      Code           { get; set; } = string.Empty;
    public string      NameAr         { get; set; } = string.Empty;
    public string      NameEn         { get; set; } = string.Empty;
    public AccountType AccountType    { get; set; }
    public Guid?       ParentId       { get; set; }
    public bool        IsLeaf         { get; set; } = true;
    public decimal     OpeningBalance { get; set; }
}
