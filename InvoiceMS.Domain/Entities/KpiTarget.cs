namespace InvoiceMS.Domain.Entities;

public class KpiTarget
{
    public string   Key        { get; set; } = "";   // stable snake_case identifier
    public decimal? Value      { get; set; }          // null = no target set
    public DateTime UpdatedAt  { get; set; }
}
