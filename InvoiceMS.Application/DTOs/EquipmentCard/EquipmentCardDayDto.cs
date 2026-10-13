namespace InvoiceMS.Application.DTOs.EquipmentCard;

public class EquipmentCardDayDto
{
    public Guid Id { get; set; }
    public Guid? LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public decimal WorkingHours { get; set; }
    public decimal? HourPrice { get; set; }
}
