using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Equipment;

public class EditEquipmentDto
{
    public Guid Id { get; set; }

    [Required]
    public Guid EquipmentCompanyId { get; set; }

    [Required(ErrorMessage = "Equipment name is required")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string DriverName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? PlateNumber { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, double.MaxValue)]
    public decimal MonthlyContractValue { get; set; }

    [Range(0, int.MaxValue)]
    public int MonthlyHours { get; set; }
}
