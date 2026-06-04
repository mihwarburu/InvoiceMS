namespace InvoiceMS.Web.Helpers;

public static class T
{
    private static readonly Dictionary<string, Dictionary<string, string>> _translations = new()
    {
        // Navigation
        ["Dashboard"] = new() { ["ar"] = "لوحة التحكم", ["en"] = "Dashboard" },
        ["Invoices"] = new() { ["ar"] = "الفواتير", ["en"] = "Invoices" },
        ["Reports"] = new() { ["ar"] = "التقارير", ["en"] = "Reports" },
        ["Vendors"] = new() { ["ar"] = "الموردون", ["en"] = "Vendors" },
        ["Carriers"] = new() { ["ar"] = "الناقلون", ["en"] = "Carriers" },
        ["Customers"] = new() { ["ar"] = "العملاء", ["en"] = "Customers" },
        ["Vehicles"] = new() { ["ar"] = "المركبات", ["en"] = "Vehicles" },
        ["Master Data"] = new() { ["ar"] = "البيانات الأساسية", ["en"] = "Master Data" },
        ["Main"] = new() { ["ar"] = "الرئيسية", ["en"] = "Main" },

        // Actions
        ["Save"] = new() { ["ar"] = "حفظ", ["en"] = "Save" },
        ["Update"] = new() { ["ar"] = "تحديث", ["en"] = "Update" },
        ["Cancel"] = new() { ["ar"] = "إلغاء", ["en"] = "Cancel" },
        ["Edit"] = new() { ["ar"] = "تعديل", ["en"] = "Edit" },
        ["Delete"] = new() { ["ar"] = "حذف", ["en"] = "Delete" },
        ["Search"] = new() { ["ar"] = "بحث", ["en"] = "Search" },
        ["Clear"] = new() { ["ar"] = "مسح", ["en"] = "Clear" },
        ["Filter"] = new() { ["ar"] = "تصفية", ["en"] = "Filter" },
        ["Details"] = new() { ["ar"] = "تفاصيل", ["en"] = "Details" },
        ["Print"] = new() { ["ar"] = "طباعة", ["en"] = "Print" },
        ["Back"] = new() { ["ar"] = "رجوع", ["en"] = "Back" },
        ["Activate"] = new() { ["ar"] = "تفعيل", ["en"] = "Activate" },
        ["Deactivate"] = new() { ["ar"] = "تعطيل", ["en"] = "Deactivate" },
        ["Logout"] = new() { ["ar"] = "تسجيل الخروج", ["en"] = "Logout" },
        ["Match"] = new() { ["ar"] = "مطابقة", ["en"] = "Match" },
        ["Match Original"] = new() { ["ar"] = "مطابقة الأصل", ["en"] = "Match Original" },
        ["Confirm Match"] = new() { ["ar"] = "تأكيد المطابقة", ["en"] = "Confirm Match" },
        ["Export Excel"] = new() { ["ar"] = "تصدير Excel", ["en"] = "Export Excel" },
        ["Export PDF"] = new() { ["ar"] = "تصدير PDF", ["en"] = "Export PDF" },

        // Status
        ["Active"] = new() { ["ar"] = "نشط", ["en"] = "Active" },
        ["Inactive"] = new() { ["ar"] = "غير نشط", ["en"] = "Inactive" },
        ["Awaiting Original"] = new() { ["ar"] = "في انتظار الأصل", ["en"] = "Awaiting Original" },
        ["Matched"] = new() { ["ar"] = "مطابق", ["en"] = "Matched" },

        // Invoice types
        ["Vendor Invoice"] = new() { ["ar"] = "فاتورة مورد", ["en"] = "Vendor Invoice" },
        ["Customer Invoice"] = new() { ["ar"] = "فاتورة عميل", ["en"] = "Customer Invoice" },
        ["Carrier Invoice"] = new() { ["ar"] = "فاتورة ناقل", ["en"] = "Carrier Invoice" },
        ["New Vendor Invoice"] = new() { ["ar"] = "+ فاتورة مورد", ["en"] = "+ Vendor Invoice" },
        ["New Customer Invoice"] = new() { ["ar"] = "+ فاتورة عميل", ["en"] = "+ Customer Invoice" },
        ["Vendor"] = new() { ["ar"] = "مورد", ["en"] = "Vendor" },
        ["Customer"] = new() { ["ar"] = "عميل", ["en"] = "Customer" },
        ["Carrier"] = new() { ["ar"] = "ناقل", ["en"] = "Carrier" },

        // Fields
        ["Invoice Number"] = new() { ["ar"] = "رقم الفاتورة", ["en"] = "Invoice Number" },
        ["Invoice Date"] = new() { ["ar"] = "تاريخ الفاتورة", ["en"] = "Invoice Date" },
        ["Date"] = new() { ["ar"] = "التاريخ", ["en"] = "Date" },
        ["Material Type"] = new() { ["ar"] = "نوع المادة", ["en"] = "Material Type" },
        ["Weight"] = new() { ["ar"] = "الوزن", ["en"] = "Weight" },
        ["Buying Price"] = new() { ["ar"] = "سعر الشراء", ["en"] = "Buying Price" },
        ["Selling Price"] = new() { ["ar"] = "سعر البيع", ["en"] = "Selling Price" },
        ["Transport Price"] = new() { ["ar"] = "سعر النقل", ["en"] = "Transport Price" },
        ["Total"] = new() { ["ar"] = "الإجمالي", ["en"] = "Total" },
        ["Tax"] = new() { ["ar"] = "الضريبة (15%)", ["en"] = "Tax (15%)" },
        ["Total After Tax"] = new() { ["ar"] = "الإجمالي بعد الضريبة", ["en"] = "Total After Tax" },
        ["Price x Weight"] = new() { ["ar"] = "الإجمالي (السعر × الوزن)", ["en"] = "Total (Price × Weight)" },
        ["Description"] = new() { ["ar"] = "الوصف", ["en"] = "Description" },
        ["Name"] = new() { ["ar"] = "الاسم", ["en"] = "Name" },
        ["Tax ID"] = new() { ["ar"] = "الرقم الضريبي", ["en"] = "Tax ID" },
        ["Contact Info"] = new() { ["ar"] = "معلومات الاتصال", ["en"] = "Contact Info" },
        ["Address"] = new() { ["ar"] = "العنوان", ["en"] = "Address" },
        ["Status"] = new() { ["ar"] = "الحالة", ["en"] = "Status" },
        ["Actions"] = new() { ["ar"] = "الإجراءات", ["en"] = "Actions" },
        ["Type"] = new() { ["ar"] = "النوع", ["en"] = "Type" },
        ["Material"] = new() { ["ar"] = "المادة", ["en"] = "Material" },
        ["Plate"] = new() { ["ar"] = "اللوحة", ["en"] = "Plate" },
        ["Plate Number"] = new() { ["ar"] = "رقم اللوحة", ["en"] = "Plate Number" },
        ["National ID"] = new() { ["ar"] = "رقم الهوية", ["en"] = "National ID" },
        ["Notes"] = new() { ["ar"] = "ملاحظات", ["en"] = "Notes" },
        ["Carrier Company"] = new() { ["ar"] = "شركة الناقل", ["en"] = "Carrier Company" },
        ["Discrepancies"] = new() { ["ar"] = "الاختلافات", ["en"] = "Discrepancies" },
        ["Original Received"] = new() { ["ar"] = "تم استلام الأصل", ["en"] = "Original Received" },
        ["Invoice Image"] = new() { ["ar"] = "صورة الفاتورة", ["en"] = "Invoice Image" },
        ["Image Preview"] = new() { ["ar"] = "معاينة الصورة", ["en"] = "Image Preview" },
        ["No image"] = new() { ["ar"] = "لا توجد صورة", ["en"] = "No image" },
        ["No image selected"] = new() { ["ar"] = "لم يتم اختيار صورة", ["en"] = "No image selected" },
        ["Date From"] = new() { ["ar"] = "من تاريخ", ["en"] = "Date From" },
        ["Date To"] = new() { ["ar"] = "إلى تاريخ", ["en"] = "Date To" },
        ["Invoice Type"] = new() { ["ar"] = "نوع الفاتورة", ["en"] = "Invoice Type" },
        ["All Types"] = new() { ["ar"] = "كل الأنواع", ["en"] = "All Types" },
        ["All Vendors"] = new() { ["ar"] = "كل الموردين", ["en"] = "All Vendors" },
        ["All Carriers"] = new() { ["ar"] = "كل الناقلين", ["en"] = "All Carriers" },
        ["All Customers"] = new() { ["ar"] = "كل العملاء", ["en"] = "All Customers" },
        ["All Statuses"] = new() { ["ar"] = "كل الحالات", ["en"] = "All Statuses" },
        ["Pricing"] = new() { ["ar"] = "التسعير", ["en"] = "Pricing" },
        ["Quick Actions"] = new() { ["ar"] = "إجراءات سريعة", ["en"] = "Quick Actions" },
        ["View Reports"] = new() { ["ar"] = "عرض التقارير", ["en"] = "View Reports" },
        ["By Vendor"] = new() { ["ar"] = "حسب المورد", ["en"] = "By Vendor" },
        ["By Carrier"] = new() { ["ar"] = "حسب الناقل", ["en"] = "By Carrier" },
        ["By Customer"] = new() { ["ar"] = "حسب العميل", ["en"] = "By Customer" },
        ["Count"] = new() { ["ar"] = "العدد", ["en"] = "Count" },
        ["No data"] = new() { ["ar"] = "لا توجد بيانات", ["en"] = "No data" },
        ["No invoices found"] = new() { ["ar"] = "لا توجد فواتير", ["en"] = "No invoices found" },
        ["Auto generated from customer"] = new() { ["ar"] = "تُنشأ تلقائياً من فواتير العملاء", ["en"] = "Auto-generated from customer invoices" },
        ["Scanned Invoice Image"] = new() { ["ar"] = "صورة الفاتورة الممسوحة", ["en"] = "Scanned Invoice Image" },
        ["Invoice Data"] = new() { ["ar"] = "بيانات الفاتورة", ["en"] = "Invoice Data" },
        ["Auto Generated Carrier Invoice"] = new() { ["ar"] = "فاتورة الناقل المُنشأة تلقائياً", ["en"] = "Auto-Generated Carrier Invoice" },

        // Page titles — CRUD
        ["New Vendor"] = new() { ["ar"] = "مورد جديد", ["en"] = "New Vendor" },
        ["Edit Vendor"] = new() { ["ar"] = "تعديل المورد", ["en"] = "Edit Vendor" },
        ["New Carrier"] = new() { ["ar"] = "ناقل جديد", ["en"] = "New Carrier" },
        ["Edit Carrier"] = new() { ["ar"] = "تعديل الناقل", ["en"] = "Edit Carrier" },
        ["New Customer"] = new() { ["ar"] = "عميل جديد", ["en"] = "New Customer" },
        ["Edit Customer"] = new() { ["ar"] = "تعديل العميل", ["en"] = "Edit Customer" },
        ["New Vehicle"] = new() { ["ar"] = "مركبة جديدة", ["en"] = "New Vehicle" },
        ["Edit Vehicle"] = new() { ["ar"] = "تعديل المركبة", ["en"] = "Edit Vehicle" },
        ["Invoice Details"] = new() { ["ar"] = "تفاصيل الفاتورة", ["en"] = "Invoice Details" },
        ["Edit Invoice"] = new() { ["ar"] = "تعديل الفاتورة", ["en"] = "Edit Invoice" },
        ["Match Invoice"] = new() { ["ar"] = "مطابقة الفاتورة", ["en"] = "Match Invoice" },
        ["New Vendor Invoice Title"] = new() { ["ar"] = "فاتورة مورد جديدة", ["en"] = "New Vendor Invoice" },
        ["New Customer Invoice Title"] = new() { ["ar"] = "فاتورة عميل جديدة", ["en"] = "New Customer Invoice" },

        // Form elements
        ["Current Image"] = new() { ["ar"] = "الصورة الحالية", ["en"] = "Current Image" },
        ["Replace Image"] = new() { ["ar"] = "استبدال الصورة (اختياري)", ["en"] = "Replace Image (optional)" },
        ["View PDF"] = new() { ["ar"] = "عرض PDF", ["en"] = "View PDF" },
        ["Open PDF"] = new() { ["ar"] = "فتح PDF", ["en"] = "Open PDF" },
        ["Select Material Type"] = new() { ["ar"] = "-- اختر نوع المادة --", ["en"] = "-- Select Material Type --" },
        ["Select Vendor"] = new() { ["ar"] = "-- اختر المورد --", ["en"] = "-- Select Vendor --" },
        ["Select Customer"] = new() { ["ar"] = "-- اختر العميل --", ["en"] = "-- Select Customer --" },
        ["Select Carrier"] = new() { ["ar"] = "-- اختر الناقل --", ["en"] = "-- Select Carrier --" },
        ["Auto Calculated"] = new() { ["ar"] = "يحسب تلقائياً", ["en"] = "Auto calculated" },
        ["Save Invoice"] = new() { ["ar"] = "حفظ الفاتورة", ["en"] = "Save Invoice" },
        ["Type Plate Number"] = new() { ["ar"] = "اكتب رقم اللوحة...", ["en"] = "Type plate number..." },
        ["No vehicle with this plate"] = new() { ["ar"] = "لا توجد مركبة بهذا الرقم.", ["en"] = "No vehicle with this plate." },
        ["Describe Discrepancies"] = new() { ["ar"] = "اذكر أي اختلافات وجدتها...", ["en"] = "Describe any discrepancies found..." },
        ["Original Received Paper"] = new() { ["ar"] = "تم استلام الأصل الورقي", ["en"] = "Paper original received" },
        ["View Carrier Invoice"] = new() { ["ar"] = "عرض فاتورة الناقل", ["en"] = "View Carrier Invoice" },
        ["Invoice Image Label"] = new() { ["ar"] = "صورة الفاتورة (JPG, PNG, PDF)", ["en"] = "Invoice Image (JPG, PNG, PDF)" },

        // Alerts / info messages
        ["Customer Invoice Alert"] = new() { ["ar"] = "عند حفظ فاتورة العميل سيتم إنشاء فاتورة ناقل تلقائياً.", ["en"] = "When saving the customer invoice, a carrier invoice will be automatically created." },
        ["Match Instructions"] = new() { ["ar"] = "راجع الصورة الممسوحة مع بيانات الفاتورة. صحح أي اختلافات ثم اضغط على تأكيد المطابقة.", ["en"] = "Review the scanned image against the invoice data. Correct any discrepancies then click Confirm Match." },

        // Print page
        ["Invoice Management System"] = new() { ["ar"] = "نظام إدارة الفواتير", ["en"] = "Invoice Management System" },
        ["Prepared By"] = new() { ["ar"] = "أعده", ["en"] = "Prepared By" },
        ["Approved By"] = new() { ["ar"] = "اعتمده", ["en"] = "Approved By" },
        ["Printed"] = new() { ["ar"] = "طُبع", ["en"] = "Printed" },

        // Reports
        ["Total Invoices"] = new() { ["ar"] = "إجمالي الفواتير", ["en"] = "Total Invoices" },
        ["No pending invoices"] = new() { ["ar"] = "لا توجد فواتير معلقة.", ["en"] = "No pending invoices." },
        ["No matched invoices"] = new() { ["ar"] = "لا توجد فواتير مطابقة.", ["en"] = "No matched invoices." },
        ["Matched Invoices Header"] = new() { ["ar"] = "فواتير مطابقة", ["en"] = "Matched Invoices" },

        // Login
        ["Email"] = new() { ["ar"] = "البريد الإلكتروني", ["en"] = "Email" },
        ["Password"] = new() { ["ar"] = "كلمة المرور", ["en"] = "Password" },
        ["Remember Me"] = new() { ["ar"] = "تذكرني", ["en"] = "Remember Me" },
        ["Login"] = new() { ["ar"] = "تسجيل الدخول", ["en"] = "Login" },

        // Units
        ["Tons"] = new() { ["ar"] = "طن", ["en"] = "Tons" },
    };

    public static string Get(string key, string culture)
    {
        var lang = culture.StartsWith("ar") ? "ar" : "en";
        if (_translations.TryGetValue(key, out var dict) &&
            dict.TryGetValue(lang, out var val))
            return val;
        return key; // fallback to key
    }
}
