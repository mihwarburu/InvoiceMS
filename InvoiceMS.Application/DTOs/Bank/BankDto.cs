namespace InvoiceMS.Application.DTOs.Bank;

public class BankDto
{
    public Guid    Id            { get; set; }
    public string  NameAr        { get; set; } = string.Empty;
    public string  NameEn        { get; set; } = string.Empty;
    public string  AccountNumber { get; set; } = string.Empty;
    public string? BranchName    { get; set; }
    public Guid?   AccountNodeId { get; set; }
}

public class SaveBankDto
{
    public Guid?   Id            { get; set; }
    public string  NameAr        { get; set; } = string.Empty;
    public string  NameEn        { get; set; } = string.Empty;
    public string  AccountNumber { get; set; } = string.Empty;
    public string? BranchName    { get; set; }
    public Guid?   AccountNodeId { get; set; }
}
