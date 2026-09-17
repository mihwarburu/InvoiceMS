using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.Location;

public class SaveLocationDto
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
}
