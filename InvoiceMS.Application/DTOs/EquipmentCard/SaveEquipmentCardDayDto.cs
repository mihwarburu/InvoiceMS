using System.ComponentModel.DataAnnotations;

namespace InvoiceMS.Application.DTOs.EquipmentCard;

public class SaveEquipmentCardDayDto
{
    [Required]
    public DateTime Date { get; set; }

    [Range(0.01, 24, ErrorMessage = "Working hours must be between 0.01 and 24")]
    public decimal WorkingHours { get; set; }

    public Guid? LocationId { get; set; }
    public decimal? HourPrice { get; set; }
}
