namespace InvoiceMS.Web.Models;

public class BreakEvenRowViewModel
{
    public Guid    ConfigId       { get; set; }
    public Guid    VendorId       { get; set; }
    public string  VendorName     { get; set; } = "";
    public string  MaterialLabel  { get; set; } = "";
    public decimal FixedCost      { get; set; }

    public decimal AvgSalePrice     { get; set; }
    public decimal AvgPurchasePrice { get; set; }
    public decimal AvgTransportTon  { get; set; }

    public int     WorkingDays    { get; set; }
    public decimal TruckCapacity  { get; set; }

    public decimal Margin      => AvgSalePrice - AvgPurchasePrice - AvgTransportTon;
    public decimal MonthlyBEP  => Margin > 0 ? FixedCost / Margin : 0;
    public decimal DailyBEP    => WorkingDays > 0 ? MonthlyBEP / WorkingDays : 0;
    public decimal DailyTrucks => TruckCapacity > 0 ? DailyBEP / TruckCapacity : 0;

    public bool HasPriceData => AvgSalePrice > 0;

    // Analysis page
    public Dictionary<int, decimal> DailyTons    { get; set; } = new();
    public List<ClientShareViewModel> ClientShares { get; set; } = new();

    public decimal TotalTons   => DailyTons.Values.Sum();
    public decimal AchievePct  => MonthlyBEP > 0 ? TotalTons / MonthlyBEP * 100 : 0;
    public decimal TotalTrucks => TruckCapacity > 0 && TotalTons > 0 ? TotalTons / TruckCapacity : 0;
}

public class ClientShareViewModel
{
    public string  ClientName { get; set; } = "";
    public decimal Tons       { get; set; }
    public decimal Revenue    { get; set; }
    public decimal Pct        { get; set; }
}
