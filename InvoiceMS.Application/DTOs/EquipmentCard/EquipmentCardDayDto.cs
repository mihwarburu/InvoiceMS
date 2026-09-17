namespace InvoiceMS.Application.DTOs.EquipmentCard;

public class EquipmentCardDayDto
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public decimal WorkingHours { get; set; }
}
