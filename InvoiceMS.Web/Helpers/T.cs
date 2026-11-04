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
        ["New Vendor Invoice"] = new() { ["ar"] = " فاتورة مورد", ["en"] = "+ Vendor Invoice" },
        ["New Customer Invoice"] = new() { ["ar"] = " فاتورة عميل", ["en"] = "+ Customer Invoice" },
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
        ["Total Excl Tax"] = new() { ["ar"] = "الإجمالي (بدون ضريبة)", ["en"] = "Total (Excl. Tax)" },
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
        ["View All"] = new() { ["ar"] = "عرض الكل", ["en"] = "View All" },
        ["View Reports"] = new() { ["ar"] = "عرض التقارير", ["en"] = "View Reports" },
        ["Invoices Sales Report"] = new() { ["ar"] = "تقرير مبيعات الفواتير", ["en"] = "Invoices Sales Report" },
        ["Invoices Weight Report"] = new() { ["ar"] = "تقرير أوزان الفواتير", ["en"] = "Invoices Weight Report" },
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

        // Entity detail page titles
        ["Vendor Details"] = new() { ["ar"] = "تفاصيل المورد", ["en"] = "Vendor Details" },
        ["Carrier Details"] = new() { ["ar"] = "تفاصيل الناقل", ["en"] = "Carrier Details" },
        ["Customer Details"] = new() { ["ar"] = "تفاصيل العميل", ["en"] = "Customer Details" },

        // Common UI labels
        ["View"] = new() { ["ar"] = "عرض", ["en"] = "View" },
        ["City"] = new() { ["ar"] = "المدينة", ["en"] = "City" },
        ["Opening Balance"] = new() { ["ar"] = "الرصيد الافتتاحي", ["en"] = "Opening Balance" },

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

        // Dashboard summary cards
        ["Total Sales"] = new() { ["ar"] = "إجمالي المبيعات", ["en"] = "Total Sales" },
        ["Total Buys"] = new() { ["ar"] = "إجمالي المشتريات", ["en"] = "Total Buys" },
        ["Total Transport"] = new() { ["ar"] = "إجمالي النقل", ["en"] = "Total Transport" },
        ["Currency SAR"] = new() { ["ar"] = "ريال", ["en"] = "SAR" },
        ["Invoice Unit"] = new() { ["ar"] = "فاتورة", ["en"] = "invoices" },

        ["Net Profit"] = new() { ["ar"] = "مجمل الربح", ["en"] = "Net Profit" },
        ["Profit Margin"] = new() { ["ar"] = "هامش الربح", ["en"] = "Profit Margin" },
        ["Revenue Breakdown"] = new() { ["ar"] = "توزيع الإيرادات", ["en"] = "Revenue Breakdown" },
        ["Monthly Trend"] = new() { ["ar"] = "الاتجاه الشهري", ["en"] = "Monthly Trend" },

        // Reports
        ["Total Invoices"] = new() { ["ar"] = "إجمالي الفواتير", ["en"] = "Total Invoices" },
        ["No pending invoices"] = new() { ["ar"] = "لا توجد فواتير معلقة.", ["en"] = "No pending invoices." },
        ["No matched invoices"] = new() { ["ar"] = "لا توجد فواتير مطابقة.", ["en"] = "No matched invoices." },
        ["Matched Invoices Header"] = new() { ["ar"] = "فواتير مطابقة", ["en"] = "Matched Invoices" },

        // Login / Register
        ["Email"] = new() { ["ar"] = "البريد الإلكتروني", ["en"] = "Email" },
        ["Password"] = new() { ["ar"] = "كلمة المرور", ["en"] = "Password" },
        ["Remember Me"] = new() { ["ar"] = "تذكرني", ["en"] = "Remember Me" },
        ["Login"] = new() { ["ar"] = "تسجيل الدخول", ["en"] = "Login" },
        ["Register"] = new() { ["ar"] = "إنشاء حساب", ["en"] = "Register" },
        ["Full Name"] = new() { ["ar"] = "الاسم الكامل", ["en"] = "Full Name" },
        ["Confirm Password"] = new() { ["ar"] = "تأكيد كلمة المرور", ["en"] = "Confirm Password" },
        ["Already have an account"] = new() { ["ar"] = "لديك حساب بالفعل؟", ["en"] = "Already have an account?" },
        ["Don't have an account"] = new() { ["ar"] = "ليس لديك حساب؟", ["en"] = "Don't have an account?" },
        ["Create Account"] = new() { ["ar"] = "إنشاء الحساب", ["en"] = "Create Account" },
        ["Optional"] = new() { ["ar"] = "اختياري", ["en"] = "Optional" },

        // Units
        ["Tons"] = new() { ["ar"] = "طن", ["en"] = "Tons" },

        // Material Report
        ["Material Report"] = new() { ["ar"] = "تقرير المواد", ["en"] = "Material Report" },
        ["Month"] = new() { ["ar"] = "الشهر", ["en"] = "Month" },
        ["Year"] = new() { ["ar"] = "السنة", ["en"] = "Year" },
        ["This Month"] = new() { ["ar"] = "هذا الشهر", ["en"] = "This Month" },
        ["Last Month"] = new() { ["ar"] = "الشهر الماضي", ["en"] = "Last Month" },
        ["Custom Range"] = new() { ["ar"] = "نطاق مخصص", ["en"] = "Custom Range" },
        ["Period"] = new() { ["ar"] = "الفترة", ["en"] = "Period" },
        ["3/4 Weight"] = new() { ["ar"] = "وزن 3/4", ["en"] = "3/4 Weight" },
        ["3/4 Total"] = new() { ["ar"] = "إجمالي 3/4", ["en"] = "3/4 Total" },
        ["3/8 Weight"] = new() { ["ar"] = "وزن 3/8", ["en"] = "3/8 Weight" },
        ["3/8 Total"] = new() { ["ar"] = "إجمالي 3/8", ["en"] = "3/8 Total" },
        ["3/16 Weight"] = new() { ["ar"] = "وزن 3/16", ["en"] = "3/16 Weight" },
        ["3/16 Total"] = new() { ["ar"] = "إجمالي 3/16", ["en"] = "3/16 Total" },
        ["Total Weight"] = new() { ["ar"] = "إجمالي الوزن", ["en"] = "Total Weight" },
        ["Total Amount"] = new() { ["ar"] = "إجمالي المبلغ", ["en"] = "Total Amount" },
        ["No customer data"] = new() { ["ar"] = "لا توجد بيانات عملاء", ["en"] = "No customer data" },
        ["No vendor data"] = new() { ["ar"] = "لا توجد بيانات موردين", ["en"] = "No vendor data" },
        ["No carrier data"] = new() { ["ar"] = "لا توجد بيانات ناقلين", ["en"] = "No carrier data" },
        // Material report summary card
        ["Summary"] = new() { ["ar"] = "ملخص", ["en"] = "Summary" },
        ["Amount"] = new() { ["ar"] = "المبلغ", ["en"] = "Amount" },
        ["Net Amount"] = new() { ["ar"] = "صافي المبلغ", ["en"] = "Net Amount" },
        ["Net"] = new() { ["ar"] = "الصافي", ["en"] = "Net" },
        ["Cust"] = new() { ["ar"] = "عملاء", ["en"] = "Cust" },
        ["Vend"] = new() { ["ar"] = "موردون", ["en"] = "Vend" },
        ["Carr"] = new() { ["ar"] = "ناقلون", ["en"] = "Carr" },
        ["Total Weight & Amount by material type"] = new() { ["ar"] = "إجمالي الوزن والمبلغ حسب نوع المادة", ["en"] = "Total weight & amount by material type" },
        ["Export Excel"] = new() { ["ar"] = "تصدير Excel", ["en"] = "Export Excel" },
        ["Jan"] = new() { ["ar"] = "يناير", ["en"] = "January" },
        ["Feb"] = new() { ["ar"] = "فبراير", ["en"] = "February" },
        ["Mar"] = new() { ["ar"] = "مارس", ["en"] = "March" },
        ["Apr"] = new() { ["ar"] = "أبريل", ["en"] = "April" },
        ["May"] = new() { ["ar"] = "مايو", ["en"] = "May" },
        ["Jun"] = new() { ["ar"] = "يونيو", ["en"] = "June" },
        ["Jul"] = new() { ["ar"] = "يوليو", ["en"] = "July" },
        ["Aug"] = new() { ["ar"] = "أغسطس", ["en"] = "August" },
        ["Sep"] = new() { ["ar"] = "سبتمبر", ["en"] = "September" },
        ["Oct"] = new() { ["ar"] = "أكتوبر", ["en"] = "October" },
        ["Nov"] = new() { ["ar"] = "نوفمبر", ["en"] = "November" },
        ["Dec"] = new() { ["ar"] = "ديسمبر", ["en"] = "December" },
        ["or"] = new() { ["ar"] = "أو", ["en"] = "or" },
        ["Entity Report"] = new() { ["ar"] = "تقرير الجهة", ["en"] = "Entity Report" },
        ["Select Entity Type"] = new() { ["ar"] = "-- اختر نوع الجهة --", ["en"] = "-- Select Entity Type --" },
        ["Select Entity"] = new() { ["ar"] = "-- اختر الجهة --", ["en"] = "-- Select Entity --" },
        ["Entity Type"] = new() { ["ar"] = "نوع الجهة", ["en"] = "Entity Type" },
        ["Entity"] = new() { ["ar"] = "الجهة", ["en"] = "Entity" },
        ["Invoice Count"] = new() { ["ar"] = "عدد الفواتير", ["en"] = "Invoice Count" },
        ["Total Before Tax"] = new() { ["ar"] = "الإجمالي قبل الضريبة", ["en"] = "Total Before Tax" },
        ["Grand Total"] = new() { ["ar"] = "الإجمالي الكلي", ["en"] = "Grand Total" },
        ["Select entity type and entity to view report"] = new() { ["ar"] = "اختر نوع الجهة والجهة لعرض التقرير", ["en"] = "Select entity type and entity to view the report" },
        ["All"] = new() { ["ar"] = "الكل", ["en"] = "All" },

        // Profile
        ["My Profile"] = new() { ["ar"] = "ملفي الشخصي", ["en"] = "My Profile" },
        ["View Profile"] = new() { ["ar"] = "عرض الملف الشخصي", ["en"] = "View Profile" },
        ["Change Photo"] = new() { ["ar"] = "تغيير الصورة", ["en"] = "Change Photo" },
        ["Avatar File Hint"] = new() { ["ar"] = "JPG أو PNG أو WebP · الحجم الأقصى 5 ميغابايت", ["en"] = "JPG, PNG or WebP · max 5 MB" },
        ["Basic Info"] = new() { ["ar"] = "المعلومات الأساسية", ["en"] = "Basic Info" },
        ["Email cannot be changed here"] = new() { ["ar"] = "لا يمكن تغيير البريد الإلكتروني من هنا", ["en"] = "Email cannot be changed here" },
        ["Change Password"] = new() { ["ar"] = "تغيير كلمة المرور", ["en"] = "Change Password" },
        ["Change Email"] = new() { ["ar"] = "تغيير البريد الإلكتروني", ["en"] = "Change Email" },
        ["Change"] = new() { ["ar"] = "تغيير", ["en"] = "Change" },
        ["Current Password"] = new() { ["ar"] = "كلمة المرور الحالية", ["en"] = "Current Password" },
        ["Confirm New Password"] = new() { ["ar"] = "تأكيد كلمة المرور الجديدة", ["en"] = "Confirm New Password" },
        ["Leave blank to keep current password"] = new() { ["ar"] = "اتركها فارغة للإبقاء على كلمة المرور الحالية", ["en"] = "Leave blank to keep current password" },

        // Admin / User Management
        ["User Management"] = new() { ["ar"] = "إدارة المستخدمين", ["en"] = "User Management" },
        ["Edit User"] = new() { ["ar"] = "تعديل المستخدم", ["en"] = "Edit User" },
        ["Delete User"] = new() { ["ar"] = "حذف المستخدم", ["en"] = "Delete User" },
        ["Delete User Confirm"] = new() { ["ar"] = "هل أنت متأكد من حذف هذا المستخدم؟", ["en"] = "Are you sure you want to delete this user?" },
        ["Role"] = new() { ["ar"] = "الصلاحية", ["en"] = "Role" },
        ["Admin"] = new() { ["ar"] = "مدير", ["en"] = "Admin" },
        ["User"] = new() { ["ar"] = "مستخدم", ["en"] = "User" },
        ["Users"] = new() { ["ar"] = "مستخدمين", ["en"] = "Users" },
        ["You"] = new() { ["ar"] = "أنت", ["en"] = "You" },
        ["New Password"] = new() { ["ar"] = "كلمة مرور جديدة", ["en"] = "New Password" },
        ["Leave blank to keep current"] = new() { ["ar"] = "اتركه فارغاً للإبقاء على الحالي", ["en"] = "Leave blank to keep current" },
        ["Cannot change own role"] = new() { ["ar"] = "لا يمكن تغيير صلاحيتك الخاصة", ["en"] = "Cannot change your own role" },
        ["Cannot deactivate own account"] = new() { ["ar"] = "لا يمكن تعطيل حسابك الخاص", ["en"] = "Cannot deactivate your own account" },
        ["Password Hint"] = new() { ["ar"] = "٦ أحرف على الأقل، تشمل حرفاً كبيراً ورقماً ورمزاً.", ["en"] = "Min 6 characters, include uppercase, number & symbol." },
        ["Phone Number"] = new() { ["ar"] = "رقم الجوال", ["en"] = "Phone Number" },
        ["Phone OTP Hint"] = new() { ["ar"] = "مطلوب للتحقق بخطوتين عند تسجيل الدخول", ["en"] = "Required for OTP verification on login" },
        ["Permissions"] = new() { ["ar"] = "الصلاحيات", ["en"] = "Permissions" },
        ["Select All"] = new() { ["ar"] = "تحديد الكل", ["en"] = "Select All" },
        ["Clear All"] = new() { ["ar"] = "إلغاء الكل", ["en"] = "Clear All" },
        ["Module"] = new() { ["ar"] = "الوحدة", ["en"] = "Module" },

        // Permissions — operations (View/Edit/Delete already defined above)
        ["Add"] = new() { ["ar"] = "إضافة", ["en"] = "Add" },

        // Permissions — modules
        ["Vouchers"]           = new() { ["ar"] = "السندات",             ["en"] = "Vouchers" },
        ["Matching"]           = new() { ["ar"] = "المطابقة",            ["en"] = "Matching" },
        ["LoadingOrders"]      = new() { ["ar"] = "أوامر التحميل",       ["en"] = "Loading Orders" },
        ["BreakEven"]          = new() { ["ar"] = "نقطة التعادل",        ["en"] = "Break Even" },
        ["EquipmentCompanies"] = new() { ["ar"] = "شركات المعدات",       ["en"] = "Equipment Companies" },
        ["Equipments"]         = new() { ["ar"] = "المعدات",             ["en"] = "Equipments" },
        ["EquipmentCards"]     = new() { ["ar"] = "بطاقات المعدات",      ["en"] = "Equipment Cards" },
        ["Locations"]          = new() { ["ar"] = "المواقع",             ["en"] = "Locations" },
        ["Employees"]          = new() { ["ar"] = "الموظفون",            ["en"] = "Employees" },
        ["DailyReports"]       = new() { ["ar"] = "التقارير اليومية",    ["en"] = "Daily Reports" },
        ["WeeklyReports"]      = new() { ["ar"] = "التقارير الأسبوعية", ["en"] = "Weekly Reports" },
        ["Dashboard Disabled"] = new() { ["ar"] = "لوحة التحكم غير متاحة حالياً.", ["en"] = "The dashboard is currently unavailable." },
        ["Go to Dashboard"] = new() { ["ar"] = "الذهاب إلى لوحة التحكم", ["en"] = "Go to Dashboard" },
        ["Error"] = new() { ["ar"] = "خطأ", ["en"] = "Error" },
        ["Something went wrong"] = new() { ["ar"] = "حدث خطأ ما", ["en"] = "Something went wrong" },
        ["Delete Invoice"] = new() { ["ar"] = "حذف الفاتورة", ["en"] = "Delete Invoice" },
        ["Are you sure you want to delete invoice"] = new() { ["ar"] = "هل أنت متأكد من حذف الفاتورة", ["en"] = "Are you sure you want to delete invoice" },
        ["The linked carrier invoice will also be deleted."] = new() { ["ar"] = "سيتم حذف فاتورة الناقل المرتبطة أيضاً.", ["en"] = "The linked carrier invoice will also be deleted." },

        // Activity Log
        ["Activity Log"] = new() { ["ar"] = "سجل النشاط", ["en"] = "Activity Log" },
        ["Log Entries"] = new() { ["ar"] = "إجراء", ["en"] = "entries" },
        ["All Users"] = new() { ["ar"] = "— الكل —", ["en"] = "— All users —" },
        ["All Entity Types"] = new() { ["ar"] = "— الكل —", ["en"] = "— All types —" },
        ["Time"] = new() { ["ar"] = "الوقت", ["en"] = "Time" },
        ["Action"] = new() { ["ar"] = "الإجراء", ["en"] = "Action" },
        ["Name / Number"] = new() { ["ar"] = "الاسم / الرقم", ["en"] = "Name / Number" },
        ["No activity records"] = new() { ["ar"] = "لا توجد سجلات", ["en"] = "No activity records found" },
        ["Limit"] = new() { ["ar"] = "الحد الأقصى", ["en"] = "Limit" },
        ["From"] = new() { ["ar"] = "من تاريخ", ["en"] = "From" },
        ["To"] = new() { ["ar"] = "إلى تاريخ", ["en"] = "To" },
        ["Created"] = new() { ["ar"] = "أُنشئ", ["en"] = "Created" },
        ["Updated"] = new() { ["ar"] = "حُدِّث", ["en"] = "Updated" },
        ["Deleted"] = new() { ["ar"] = "حُذف", ["en"] = "Deleted" },
        ["Vehicle"] = new() { ["ar"] = "مركبة", ["en"] = "Vehicle" },
        ["Invoice"] = new() { ["ar"] = "فاتورة", ["en"] = "Invoice" },
        ["CashReceipt"] = new() { ["ar"] = "سند قبض", ["en"] = "Cash Receipt" },
        ["VendorPayment"] = new() { ["ar"] = "سند دفع مورد", ["en"] = "Vendor Payment" },
        ["CarrierPayment"] = new() { ["ar"] = "سند دفع ناقل", ["en"] = "Carrier Payment" },
    };

    private static readonly System.Globalization.CultureInfo _inv = System.Globalization.CultureInfo.InvariantCulture;

    private const string _sarImg = "<img src=\"/assets/systemaerp/images/saudi/symbol.svg\" alt=\"SAR\" style=\"height:1em;vertical-align:middle;margin-inline-end:3px\">";

    public static Microsoft.AspNetCore.Html.HtmlString Sar(decimal value, string format = "N2")
        => new($"{_sarImg}{value.ToString(format, _inv)}");

    public static string Num(decimal value, string format = "N2") => value.ToString(format, _inv);

    public static string ShortName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return name ?? "";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length <= 2 ? name : string.Join(" ", parts.Skip(1).Take(2));
    }

    public static string Get(string key, string culture)
    {
        var lang = culture.StartsWith("ar") ? "ar" : "en";
        if (_translations.TryGetValue(key, out var dict) &&
            dict.TryGetValue(lang, out var val))
            return val;
        return key; // fallback to key
    }
}
