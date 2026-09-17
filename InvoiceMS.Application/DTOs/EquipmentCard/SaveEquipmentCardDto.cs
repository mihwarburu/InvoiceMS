using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.EquipmentCard;

public class SaveEquipmentCardDto
{
    public Guid Id { get; set; }

    [Required]
    public Guid EquipmentId { get; set; }

    public Guid? LocationId { get; set; }

    [MaxLength(1000)]
    public string Note { get; set; } = string.Empty;

    public List<SaveEquipmentCardDayDto> Days { get; set; } = new();
}
