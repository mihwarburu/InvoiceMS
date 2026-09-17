namespace InvoiceMS.Domain.Entities;

public class EquipmentCard
{
    public Guid Id { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public Guid EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    public Guid? LocationId { get; set; }
    public Location? Location { get; set; }
    public string Note { get; set; } = string.Empty;
    public decimal HourPrice { get; set; }
    public decimal TotalHours { get; set; }
    public decimal NetAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalDue { get; set; }
    public DateTime CreatedDate { get; set; }
    public ICollection<EquipmentCardDay> Days { get; set; } = new List<EquipmentCardDay>();
}
