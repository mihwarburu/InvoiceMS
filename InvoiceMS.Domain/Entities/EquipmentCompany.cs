namespace InvoiceMS.Domain.Entities;

public class EquipmentCompany
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TradeName { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public decimal MonthlyContractValue { get; set; }
    public int MonthlyHours { get; set; }
    public decimal HourlyRate { get; set; }
    public DateTime ContractStartDate { get; set; }
    public decimal PreviousBalance { get; set; }
    public bool IsActive { get; set; } = true;
    public bool UseAfterTax { get; set; } = true;
    public string Notes { get; set; } = string.Empty;
}
