using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Vehicle;

public class EditVehicleDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Plate number is required")]
    [MaxLength(50)]
    public string PlateNumber { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    [Required(ErrorMessage = "Carrier is required")]
    public Guid CarrierId { get; set; }
}
