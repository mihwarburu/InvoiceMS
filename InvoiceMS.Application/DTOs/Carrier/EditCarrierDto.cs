using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Carrier;

public class EditCarrierDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string NationalId { get; set; } = string.Empty;

    public string ContactInfo { get; set; } = string.Empty;

    public string VehicleNumber { get; set; } = string.Empty;
}