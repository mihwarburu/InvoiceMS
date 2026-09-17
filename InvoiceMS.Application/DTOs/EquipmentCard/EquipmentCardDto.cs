namespace InvoiceMS.Application.DTOs.EquipmentCard;

public class EquipmentCardDto
{
    public Guid Id { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public Guid EquipmentId { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public Guid? LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public decimal HourPrice { get; set; }
    public decimal TotalHours { get; set; }
    public decimal NetAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalDue { get; set; }
    public DateTime CreatedDate { get; set; }
    public List<EquipmentCardDayDto> Days { get; set; } = new();
}
