using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Application.DTOs.Accounting;

public class TrialBalanceRowDto
{
    public string      Code            { get; set; } = "";
    public string      NameAr          { get; set; } = "";
    public string      NameEn          { get; set; } = "";
    public AccountType AccountType     { get; set; }
    public bool        IsLeaf          { get; set; }
    public int         Depth           { get; set; }
    public decimal     OpeningBalance  { get; set; }
    public decimal     PeriodDebit     { get; set; }
    public decimal     PeriodCredit    { get; set; }
    public decimal     ClosingBalance  => OpeningBalance + PeriodDebit - PeriodCredit;
}
