using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.EquipmentCompany;

public class EditEquipmentCompanyDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string TradeName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string TaxId { get; set; } = string.Empty;

    public decimal MonthlyContractValue { get; set; }
    public int MonthlyHours { get; set; }

    public DateTime ContractStartDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PreviousBalance { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;
}
