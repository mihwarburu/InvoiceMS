using InvoiceMS.Domain.Enums;

namespace InvoiceMS.Web.Models;

public class BreakEvenAutoSuggestViewModel
{
    public List<SuggestedClientRow> TopClients { get; set; } = new();
    public decimal GrandTotalTons => TopClients.Sum(c => c.TotalTons);
    public bool HasData => TopClients.Any();
    public int NewRowCount => TopClients.SelectMany(c => c.Materials).Count(m => !m.AlreadyConfigured);
}

public class SuggestedClientRow
{
    public Guid    CustomerId   { get; set; }
    public string  CustomerName { get; set; } = "";
    public decimal TotalTons   { get; set; }
    public decimal Pct         { get; set; }
    public List<SuggestedMaterialRow> Materials { get; set; } = new();
}

public class SuggestedMaterialRow
{
    public MaterialType MaterialType      { get; set; }
    public string       Label             { get; set; } = "";
    public decimal      Tons              { get; set; }
    public decimal      SharePct          { get; set; } // share of grand total → used for fixed cost split
    public bool         AlreadyConfigured { get; set; }
}

public class BreakEvenRowViewModel
{
    public Guid    ConfigId       { get; set; }
    public Guid    CustomerId     { get; set; }
    public string  CustomerName   { get; set; } = "";
    public string  MaterialLabel  { get; set; } = "";
    public decimal FixedCost      { get; set; }

    public decimal AvgSalePrice     { get; set; }
    public decimal AvgPurchasePrice { get; set; }
    public decimal AvgTransportTon  { get; set; }

    public int     WorkingDays    { get; set; }
    public decimal TruckCapacity  { get; set; }

    public decimal AcquisitionCost => AvgPurchasePrice + AvgTransportTon;
    public decimal Margin          => AvgSalePrice - AcquisitionCost;
    public decimal MonthlyBEP  => Margin > 0 ? FixedCost / Margin : 0;
    public decimal DailyBEP    => WorkingDays > 0 ? MonthlyBEP / WorkingDays : 0;
    public decimal DailyTrucks => TruckCapacity > 0 ? DailyBEP / TruckCapacity : 0;

    public bool HasPriceData => AvgSalePrice > 0;

    // Analysis page
    public Dictionary<int, decimal> DailyTons { get; set; } = new();

    public decimal TotalTons      => DailyTons.Values.Sum();
    public decimal AchievePct     => MonthlyBEP > 0 ? TotalTons / MonthlyBEP * 100 : 0;
    public decimal ExpectedTrucks => TruckCapacity > 0 && MonthlyBEP > 0 ? MonthlyBEP / TruckCapacity : 0;
    public decimal TotalTrucks    => TruckCapacity > 0 && TotalTons > 0 ? TotalTons / TruckCapacity : 0;
}
