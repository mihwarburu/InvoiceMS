using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.CostCenter;

public class SaveCostCenterDto
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string NameAr { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string NameEn { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
