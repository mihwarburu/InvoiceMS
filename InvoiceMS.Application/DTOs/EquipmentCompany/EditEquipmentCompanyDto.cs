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

    [Range(0.01, double.MaxValue, ErrorMessage = "Monthly contract value must be greater than 0")]
    public decimal MonthlyContractValue { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Monthly hours must be at least 1")]
    public int MonthlyHours { get; set; }

    public DateTime ContractStartDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PreviousBalance { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;
}
