namespace InvoiceMS.Application.Constants;

public static class Permissions
{
    public const string ClaimType = "Permission";

    public static class Customers
    {
        public const string View   = "Customers.View";
        public const string Add    = "Customers.Add";
        public const string Edit   = "Customers.Edit";
        public const string Delete = "Customers.Delete";
    }

    public static class Vendors
    {
        public const string View   = "Vendors.View";
        public const string Add    = "Vendors.Add";
        public const string Edit   = "Vendors.Edit";
        public const string Delete = "Vendors.Delete";
    }

    public static class Carriers
    {
        public const string View   = "Carriers.View";
        public const string Add    = "Carriers.Add";
        public const string Edit   = "Carriers.Edit";
        public const string Delete = "Carriers.Delete";
    }

    public static class Invoices
    {
        public const string View   = "Invoices.View";
        public const string Add    = "Invoices.Add";
        public const string Edit   = "Invoices.Edit";
        public const string Delete = "Invoices.Delete";
    }

    public static class Vehicles
    {
        public const string View   = "Vehicles.View";
        public const string Add    = "Vehicles.Add";
        public const string Edit   = "Vehicles.Edit";
        public const string Delete = "Vehicles.Delete";
    }

    public static class Vouchers
    {
        public const string View   = "Vouchers.View";
        public const string Add    = "Vouchers.Add";
        public const string Edit   = "Vouchers.Edit";
        public const string Delete = "Vouchers.Delete";
    }

    public static class Reports
    {
        public const string View   = "Reports.View";
        public const string Add    = "Reports.Add";
        public const string Edit   = "Reports.Edit";
        public const string Delete = "Reports.Delete";
    }

    public static class Matching
    {
        public const string View   = "Matching.View";
        public const string Add    = "Matching.Add";
        public const string Edit   = "Matching.Edit";
        public const string Delete = "Matching.Delete";
    }

    public static class LoadingOrders
    {
        public const string View   = "LoadingOrders.View";
        public const string Add    = "LoadingOrders.Add";
        public const string Edit   = "LoadingOrders.Edit";
        public const string Delete = "LoadingOrders.Delete";
    }

    public static class BreakEven
    {
        public const string View   = "BreakEven.View";
        public const string Add    = "BreakEven.Add";
        public const string Edit   = "BreakEven.Edit";
        public const string Delete = "BreakEven.Delete";
    }

    public static class EquipmentCompanies
    {
        public const string View   = "EquipmentCompanies.View";
        public const string Add    = "EquipmentCompanies.Add";
        public const string Edit   = "EquipmentCompanies.Edit";
        public const string Delete = "EquipmentCompanies.Delete";
    }

    public static class Equipments
    {
        public const string View   = "Equipments.View";
        public const string Add    = "Equipments.Add";
        public const string Edit   = "Equipments.Edit";
        public const string Delete = "Equipments.Delete";
    }

    public static class EquipmentCards
    {
        public const string View   = "EquipmentCards.View";
        public const string Add    = "EquipmentCards.Add";
        public const string Edit   = "EquipmentCards.Edit";
        public const string Delete = "EquipmentCards.Delete";
    }

    public static class Locations
    {
        public const string View   = "Locations.View";
        public const string Add    = "Locations.Add";
        public const string Edit   = "Locations.Edit";
        public const string Delete = "Locations.Delete";
    }

    public static class Employees
    {
        public const string View   = "Employees.View";
        public const string Add    = "Employees.Add";
        public const string Edit   = "Employees.Edit";
        public const string Delete = "Employees.Delete";
    }

    public static class DailyReports
    {
        public const string View   = "DailyReports.View";
        public const string Add    = "DailyReports.Add";
        public const string Edit   = "DailyReports.Edit";
        public const string Delete = "DailyReports.Delete";
    }

    public static class WeeklyReports
    {
        public const string View   = "WeeklyReports.View";
        public const string Add    = "WeeklyReports.Add";
        public const string Edit   = "WeeklyReports.Edit";
        public const string Delete = "WeeklyReports.Delete";
    }

    public static class Accounting
    {
        public const string View   = "Accounting.View";
        public const string Add    = "Accounting.Add";
        public const string Edit   = "Accounting.Edit";
        public const string Delete = "Accounting.Delete";
    }

    public static class FixedAssets
    {
        public const string View   = "FixedAssets.View";
        public const string Add    = "FixedAssets.Add";
        public const string Edit   = "FixedAssets.Edit";
        public const string Delete = "FixedAssets.Delete";
    }

    public static class CostCenters
    {
        public const string View   = "CostCenters.View";
        public const string Add    = "CostCenters.Add";
        public const string Edit   = "CostCenters.Edit";
        public const string Delete = "CostCenters.Delete";
    }

    public static readonly string[] Modules    = ["Customers", "Vendors", "Carriers", "Invoices", "Vehicles", "Vouchers", "Reports", "Matching", "LoadingOrders", "BreakEven", "EquipmentCompanies", "Equipments", "EquipmentCards", "Locations", "Employees", "DailyReports", "WeeklyReports", "Accounting", "FixedAssets", "CostCenters"];
    public static readonly string[] Operations = ["View", "Add", "Edit", "Delete"];

    public static string Build(string module, string operation) => $"{module}.{operation}";

    public static IEnumerable<string> All()
    {
        foreach (var m in Modules)
            foreach (var op in Operations)
                yield return Build(m, op);
    }
}
