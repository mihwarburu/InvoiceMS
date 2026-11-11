namespace InvoiceMS.Application.DTOs.Bank;

public class BankDto
{
    public Guid   Id            { get; set; }
    public string NameAr        { get; set; } = string.Empty;
    public string NameEn        { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
}

public class SaveBankDto
{
    public Guid?  Id            { get; set; }
    public string NameAr        { get; set; } = string.Empty;
    public string NameEn        { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
}
