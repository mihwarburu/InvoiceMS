namespace InvoiceMS.Domain.Entities;

public class EquipmentCardDay
{
    public Guid Id { get; set; }
    public Guid EquipmentCardId { get; set; }
    public EquipmentCard Card { get; set; } = null!;
    public Guid? LocationId { get; set; }
    public Location? Location { get; set; }
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public decimal WorkingHours { get; set; }
    public decimal? HourPrice { get; set; }
}
