using InvoiceMS.Application.DTOs.Accounting;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Domain.Enums;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class AccountingService : IAccountingService
{
    private readonly AppDbContext _db;
    private static volatile bool _seeded = false;

    public AccountingService(AppDbContext db) => _db = db;

    // ── Chart of Accounts ─────────────────────────────────────────────────

    public async Task<List<AccountNodeDto>> GetChartOfAccountsAsync()
    {
        var all = await _db.AccountNodes
            .OrderBy(a => a.Code)
            .ToListAsync();

        var balances = await GetBalancesAsync();

        var dict = all.ToDictionary(a => a.Id, a => MapDto(a, balances));
        var roots = new List<AccountNodeDto>();

        foreach (var dto in dict.Values)
        {
            var entity = all.First(a => a.Id == dto.Id);
            if (entity.ParentId.HasValue && dict.TryGetValue(entity.ParentId.Value, out var parent))
                parent.Children.Add(dto);
            else
                roots.Add(dto);
        }

        // Roll up children balances into parent nodes (bottom-up)
        static void RollUp(AccountNodeDto node)
        {
            foreach (var child in node.Children)
            {
                RollUp(child);
                node.Balance += child.Balance;
            }
        }
        foreach (var root in roots)
            RollUp(root);

        return roots;
    }

    public async Task<List<AccountNodeDto>> GetFlatAccountsAsync()
    {
        var all      = await _db.AccountNodes.OrderBy(a => a.Code).ToListAsync();
        var balances = await GetBalancesAsync();
        return all.Select(a => MapDto(a, balances)).ToList();
    }

    public async Task<AccountNodeDto?> GetAccountAsync(Guid id)
    {
        var a = await _db.AccountNodes.FindAsync(id);
        if (a == null) return null;
        var balances = await GetBalancesAsync();
        return MapDto(a, balances);
    }

    public async Task<Guid> SaveAccountAsync(SaveAccountNodeDto dto)
    {
        if (dto.Id.HasValue)
        {
            var a = await _db.AccountNodes.FindAsync(dto.Id.Value);
            if (a != null)
            {
                a.Code           = dto.Code;
                a.NameAr         = dto.NameAr;
                a.NameEn         = dto.NameEn;
                a.AccountType    = dto.AccountType;
                a.ParentId       = dto.ParentId;
                a.IsLeaf         = dto.IsLeaf;
                a.OpeningBalance = dto.OpeningBalance;
                await _db.SaveChangesAsync();
                return a.Id;
            }
        }

        var node = new AccountNode
        {
            Id             = Guid.NewGuid(),
            Code           = dto.Code,
            NameAr         = dto.NameAr,
            NameEn         = dto.NameEn,
            AccountType    = dto.AccountType,
            ParentId       = dto.ParentId,
            IsLeaf         = dto.IsLeaf,
            OpeningBalance = dto.OpeningBalance
        };
        _db.AccountNodes.Add(node);
        await _db.SaveChangesAsync();
        return node.Id;
    }

    public async Task DeleteAccountAsync(Guid id)
    {
        var node = await _db.AccountNodes.FindAsync(id);
        if (node == null) return;
        _db.AccountNodes.Remove(node);
        await _db.SaveChangesAsync();
    }

    public async Task SeedDefaultChartAsync()
    {
        if (_seeded) return;

        var allNodes = await _db.AccountNodes.ToListAsync();
        var existing = new Dictionary<string, AccountNode>(StringComparer.Ordinal);
        foreach (var n in allNodes)
            existing.TryAdd(n.Code, n);

        var toAdd = new List<AccountNode>();

        Guid Ensure(string code, string nameAr, string nameEn, AccountType type, Guid? parentId, bool isLeaf)
        {
            if (existing.TryGetValue(code, out var node))
            {
                if (node.NameAr     != nameAr)    node.NameAr     = nameAr;
                if (node.NameEn     != nameEn)    node.NameEn     = nameEn;
                if (node.AccountType != type)     node.AccountType = type;
                if (node.IsLeaf     != isLeaf)    node.IsLeaf     = isLeaf;
                if (node.ParentId   != parentId)  node.ParentId   = parentId;
                return node.Id;
            }
            var id = Guid.NewGuid();
            var n = new AccountNode { Id = id, Code = code, NameAr = nameAr, NameEn = nameEn, AccountType = type, ParentId = parentId, IsLeaf = isLeaf };
            toAdd.Add(n);
            existing[code] = n;
            return id;
        }
        Guid P(string code, string ar, string en, AccountType t, Guid? parent = null) => Ensure(code, ar, en, t, parent, false);
        void  L(string code, string ar, string en, AccountType t, Guid parent)         => Ensure(code, ar, en, t, parent, true);

        // 1 - Assets
        var assets      = P("1",    "الأصول",               "Assets",             AccountType.Asset);
        var curAssets   = P("11",   "الأصول المتداولة",     "Current Assets",     AccountType.Asset, assets);
        L("1101", "الصندوق",                  "Cash",                   AccountType.Asset, curAssets);
        L("1102", "البنوك",                   "Banks",                  AccountType.Asset, curAssets);
        L("1103", "ذمم مدينة - عملاء",        "Accounts Receivable",    AccountType.Asset, curAssets);
        L("1104", "مصروفات مدفوعة مقدماً",    "Prepaid Expenses",       AccountType.Asset, curAssets);
        L("1105", "عهد وسلف العاملين",        "Employee Advances",      AccountType.Asset, curAssets);
        L("1107", "اطراف ذات علاقة",          "Related Parties",        AccountType.Asset, curAssets);
        L("1108", "إيرادات مستحقة",           "Accrued Revenue",        AccountType.Asset, curAssets);
        var fixedAssets = P("12",   "الأصول الثابتة",       "Fixed Assets",       AccountType.Asset, assets);
        L("1201", "أثاث ومفروشات",            "Furniture & Fixtures",   AccountType.Asset, fixedAssets);
        L("1202", "سيارات",                   "Vehicles",               AccountType.Asset, fixedAssets);
        L("1203", "مكيفات",                   "Air Conditioners",       AccountType.Asset, fixedAssets);
        L("1204", "أجهزة كهربائية",           "Electrical Equipment",   AccountType.Asset, fixedAssets);
        L("1205", "أجهزة حاسب ألي",           "Computers",              AccountType.Asset, fixedAssets);
        L("1206", "أدوات و معدات",            "Tools & Equipment",      AccountType.Asset, fixedAssets);
        L("1207", "مباني",                    "Buildings",              AccountType.Asset, fixedAssets);
        L("1208", "أراضي",                    "Land",                   AccountType.Asset, fixedAssets);
        L("1290", "مجمع الاستهلاك",           "Accumulated Depreciation", AccountType.Asset, fixedAssets);

        // 2 - Liabilities
        var liab       = P("2",  "الخصوم",                   "Liabilities",              AccountType.Liability);
        var curLiab    = P("21", "الخصوم المتداولة",          "Current Liabilities",      AccountType.Liability, liab);
        L("2101", "ذمم دائنة - موردون",               "Accounts Payable - Vendors",         AccountType.Liability, curLiab);
        L("2102", "ذمم دائنة - ناقلون",               "Accounts Payable - Carriers",        AccountType.Liability, curLiab);
        L("2103", "ضريبة القيمة المضافة (مستحقة)",    "VAT Payable",                        AccountType.Liability, curLiab);
        L("2104", "مصروفات مستحقة",                   "Accrued Expenses",                   AccountType.Liability, curLiab);
        var prov    = P("2105", "المخصصات",                   "Provisions",                         AccountType.Liability, curLiab);
        L("21051", "مخصص مكافأة نهاية الخدمة",        "End of Service Provision",           AccountType.Liability, prov);
        L("21052", "مخصص ديون مشكوك في تحصيلها",      "Doubtful Debts Provision",           AccountType.Liability, prov);
        L("21053", "مخصص إدارة سنوية",                "Annual Management Provision",         AccountType.Liability, prov);
        L("21054", "مخصص تذاكر سنوية",                "Annual Ticket Provision",             AccountType.Liability, prov);
        var stLoans = P("2106", "الفروض قصيرة الأجل",        "Short-Term Loans",                   AccountType.Liability, curLiab);
        L("21061", "فروض بضمانات",                    "Secured Loans",                      AccountType.Liability, stLoans);
        L("21062", "فروض بدون ضمانات",                "Unsecured Loans",                    AccountType.Liability, stLoans);
        L("21063", "بنوك دائنة - سحب على المكشوف",    "Bank Overdraft",                     AccountType.Liability, stLoans);
        L("21064", "الجزء المتداول من القروض طويلة الأجل", "Current Portion of LT Loans",   AccountType.Liability, stLoans);
        var taxes   = P("2107", "الرسوم والضرائب والتأمينات", "Taxes & Social Insurance",           AccountType.Liability, curLiab);
        L("21071", "زكاة وضريبة مستحقة",              "Zakat & Tax Payable",                AccountType.Liability, taxes);
        L("21072", "التأمينات الاجتماعية المستحقة",   "Accrued GOSI",                       AccountType.Liability, taxes);
        L("2108", "دفعات مقدمة من العملاء",           "Advances from Customers",            AccountType.Liability, curLiab);
        var ncLiab     = P("22", "الخصوم غير المتداولة",     "Non-Current Liabilities",  AccountType.Liability, liab);
        L("2201", "مكافأة نهاية الخدمة",              "End of Service Benefits",            AccountType.Liability, ncLiab);
        L("2202", "قروض طويلة الأجل",                 "Long-Term Loans",                    AccountType.Liability, ncLiab);
        L("2203", "التزامات ضريبية مؤجلة",            "Deferred Tax Liabilities",           AccountType.Liability, ncLiab);

        // 3 - Equity
        var equity = P("3", "حقوق الملكية", "Equity", AccountType.Equity);
        L("3001", "رأس المال",         "Capital",           AccountType.Equity, equity);
        L("3002", "الأرباح المحتجزة",  "Retained Earnings", AccountType.Equity, equity);

        // 4 - Revenue
        var rev = P("4", "الإيرادات", "Revenue", AccountType.Revenue);
        L("4001", "إيرادات المبيعات (قديم)", "Sales Revenue (Legacy)",     AccountType.Revenue, rev);
        L("4002", "إيرادات النقل (قديم)",    "Transport Revenue (Legacy)", AccountType.Revenue, rev);
        L("4003", "إيرادات أخرى (قديم)",     "Other Revenue (Legacy)",     AccountType.Revenue, rev);

        var rev41 = P("41", "إيرادات النشاط الرئيسي", "Main Activity Revenue",   AccountType.Revenue, rev);
        L("411", "إيرادات المبيعات", "Sales Revenue",    AccountType.Revenue, rev41);
        L("412", "إيرادات الخدمات",  "Services Revenue", AccountType.Revenue, rev41);

        var rev42 = P("42", "إيرادات أخرى",  "Other Revenue",   AccountType.Revenue, rev);
        L("421", "أرباح بيع أصول", "Asset Sale Gains", AccountType.Revenue, rev42);
        L("422", "إيرادات إيجار",   "Rental Revenue",   AccountType.Revenue, rev42);

        var rev43 = P("43", "مردودات وخصومات المبيعات", "Sales Returns & Discounts", AccountType.Revenue, rev);
        L("431", "مردودات المبيعات",      "Sales Returns",    AccountType.Revenue, rev43);
        L("432", "خصومات المبيعات الممنوحة", "Sales Discounts", AccountType.Revenue, rev43);

        // 5 - Expenses
        var exp = P("5", "المصروفات", "Expenses", AccountType.Expense);

        // Legacy flat accounts — kept for backward-compatibility with existing journal entries
        L("5001", "تكلفة المشتريات (قديم)", "Purchases Cost (Legacy)",         AccountType.Expense, exp);
        L("5002", "تكلفة النقل (قديم)",     "Transport Cost (Legacy)",         AccountType.Expense, exp);
        L("5003", "الرواتب والأجور (قديم)", "Salaries & Wages (Legacy)",       AccountType.Expense, exp);
        L("5004", "الإيجار (قديم)",         "Rent (Legacy)",                   AccountType.Expense, exp);
        L("5005", "مصروفات متنوعة (قديم)",  "Miscellaneous Expenses (Legacy)", AccountType.Expense, exp);
        L("5006", "مصروف الاستهلاك (قديم)", "Depreciation Expense (Legacy)",   AccountType.Expense, exp);

        // 51 - Direct Activity Expenses (مصروفات وتكاليف النشاط المباشرة)
        var exp51 = P("51", "مصروفات وتكاليف النشاط المباشرة", "Direct Activity Expenses", AccountType.Expense, exp);
        L("5101", "تكلفة المواد الخام",      "Raw Material Cost",         AccountType.Expense, exp51);
        L("5102", "تكلفة الوقود والديزل",    "Fuel & Diesel Cost",        AccountType.Expense, exp51);
        L("5103", "إيجار مكب",               "Dump Site Rental",          AccountType.Expense, exp51);
        L("5104", "إيجار سيارات",            "Vehicle Rental",            AccountType.Expense, exp51);
        L("5105", "إيجار مستلزمات",          "Supplies Rental",           AccountType.Expense, exp51);
        L("5106", "إيجار سكن عمال",          "Workers Housing Rental",    AccountType.Expense, exp51);
        L("5107", "إيجار معدات",             "Equipment Rental",          AccountType.Expense, exp51);

        // 5108 - Operational Depreciation (الإهلاك التشغيلي)
        var exp5108 = P("5108", "الإهلاك التشغيلي", "Operational Depreciation", AccountType.Expense, exp51);
        L("51081", "إهلاك مباني",              "Buildings Depreciation",           AccountType.Expense, exp5108);
        L("51082", "إهلاك سيارات",             "Vehicles Depreciation",            AccountType.Expense, exp5108);
        L("51083", "إهلاك أجهزة كهربائية",     "Electrical Equipment Depreciation", AccountType.Expense, exp5108);
        L("51084", "إهلاك أجهزة حاسب آلي",    "Computers Depreciation",           AccountType.Expense, exp5108);
        L("51085", "إهلاك مكيفات",             "Air Conditioners Depreciation",    AccountType.Expense, exp5108);
        L("51086", "إهلاك أدوات ومعدات",       "Tools & Equipment Depreciation",   AccountType.Expense, exp5108);

        // 52 - Workforce Costs (تكاليف القوى العاملة)
        var exp52 = P("52", "تكاليف القوى العاملة", "Workforce Costs", AccountType.Expense, exp);
        L("5201", "الرواتب والأجور",           "Salaries & Wages",          AccountType.Expense, exp52);
        L("5202", "رواتب مؤقتة",               "Temporary Salaries",        AccountType.Expense, exp52);
        L("5203", "بدل السكن",                 "Housing Allowance",         AccountType.Expense, exp52);
        L("5204", "بدل الانتقال",              "Transportation Allowance",  AccountType.Expense, exp52);
        L("5205", "مكافأة نهاية الخدمة",       "End of Service Benefits",   AccountType.Expense, exp52);
        L("5206", "التأمينات الاجتماعية",      "Social Insurance (GOSI)",   AccountType.Expense, exp52);

        // 53 - General & Admin Expenses (المصروفات الإدارية والعمومية)
        var exp53 = P("53", "المصروفات الإدارية والعمومية", "General & Administrative Expenses", AccountType.Expense, exp);
        L("5301", "مصروفات الاتصالات",         "Communications Expenses",   AccountType.Expense, exp53);
        L("5302", "مصروفات الكهرباء والماء",   "Utilities Expenses",        AccountType.Expense, exp53);
        L("5303", "مصروفات الصيانة",           "Maintenance Expenses",      AccountType.Expense, exp53);
        L("5304", "مصروفات القرطاسية والمطبوعات", "Stationery & Printing",  AccountType.Expense, exp53);
        L("5305", "مصروفات التأمين",           "Insurance Expenses",        AccountType.Expense, exp53);
        L("5306", "مصروفات قانونية ومهنية",    "Legal & Professional Fees", AccountType.Expense, exp53);
        L("5307", "مصروفات متنوعة",            "Miscellaneous Expenses",    AccountType.Expense, exp53);

        if (toAdd.Count > 0) _db.AccountNodes.AddRange(toAdd);
        await _db.SaveChangesAsync();
        _seeded = true;
    }

    // ── Journal Entries ───────────────────────────────────────────────────

    public async Task<List<JournalEntryDto>> GetJournalEntriesAsync(DateTime? from, DateTime? to)
    {
        var query = _db.JournalEntries
            .Include(e => e.Lines).ThenInclude(l => l.AccountNode)
            .Include(e => e.Lines).ThenInclude(l => l.CostCenter)
            .AsQueryable();

        if (from.HasValue) query = query.Where(e => e.Date >= from.Value);
        if (to.HasValue)   query = query.Where(e => e.Date <= to.Value);

        var list = await query.OrderByDescending(e => e.Date).ThenByDescending(e => e.EntryNumber).ToListAsync();
        return list.Select(MapEntryDto).ToList();
    }

    public async Task<int> CountJournalEntriesAsync(DateTime? from, DateTime? to)
    {
        var query = _db.JournalEntries.AsQueryable();
        if (from.HasValue) query = query.Where(e => e.Date >= from.Value);
        if (to.HasValue)   query = query.Where(e => e.Date <= to.Value);
        return await query.CountAsync();
    }

    public async Task<List<JournalEntryDto>> GetJournalEntriesPagedAsync(DateTime? from, DateTime? to, int page, int pageSize)
    {
        var query = _db.JournalEntries
            .Include(e => e.Lines).ThenInclude(l => l.AccountNode)
            .AsQueryable();

        if (from.HasValue) query = query.Where(e => e.Date >= from.Value);
        if (to.HasValue)   query = query.Where(e => e.Date <= to.Value);

        var list = await query
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.EntryNumber)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        return list.Select(MapEntryDto).ToList();
    }

    public async Task<JournalEntryDto?> GetJournalEntryAsync(Guid id)
    {
        var entry = await _db.JournalEntries
            .Include(e => e.Lines).ThenInclude(l => l.AccountNode)
            .Include(e => e.Lines).ThenInclude(l => l.CostCenter)
            .FirstOrDefaultAsync(e => e.Id == id);
        return entry == null ? null : MapEntryDto(entry);
    }

    public async Task<Guid> CreateJournalEntryAsync(SaveJournalEntryDto dto, string userId)
    {
        var number = await NextEntryNumberAsync();
        var entry = new JournalEntry
        {
            Id             = Guid.NewGuid(),
            EntryNumber    = number,
            Date           = dto.Date,
            DescriptionAr  = dto.DescriptionAr  ?? string.Empty,
            DescriptionEn  = dto.DescriptionEn  ?? string.Empty,
            Source         = "Manual",
            CreatedByUserId = userId,
            CreatedAt      = DateTime.UtcNow,
            Lines          = dto.Lines.Select(l => new JournalEntryLine
            {
                Id            = Guid.NewGuid(),
                AccountNodeId = l.AccountNodeId,
                Debit         = l.Debit,
                Credit        = l.Credit,
                Notes         = l.Notes,
                PartyType     = (InvoiceMS.Domain.Enums.PartyType)l.PartyType,
                PartyId       = l.PartyId,
                PartyName     = l.PartyName,
                CostCenterId  = l.CostCenterId
            }).ToList()
        };

        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync();
        return entry.Id;
    }

    public async Task DeleteJournalEntryAsync(Guid id)
    {
        var entry = await _db.JournalEntries.Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == id);
        if (entry == null) return;
        if (entry.Source != "Manual") return; // only manual entries can be deleted
        _db.JournalEntries.Remove(entry);
        await _db.SaveChangesAsync();
    }

    // ── Trial Balance ─────────────────────────────────────────────────────

    public async Task<List<TrialBalanceRowDto>> GetTrialBalanceAsync(DateTime from, DateTime to)
    {
        // All movements before period = opening
        var openingTotals = await _db.JournalEntryLines
            .Where(l => l.JournalEntry.Date < from)
            .GroupBy(l => l.AccountNodeId)
            .Select(g => new { AccountNodeId = g.Key, Debit = g.Sum(l => l.Debit), Credit = g.Sum(l => l.Credit) })
            .ToListAsync();

        // Movements within period
        var periodTotals = await _db.JournalEntryLines
            .Where(l => l.JournalEntry.Date >= from && l.JournalEntry.Date <= to)
            .GroupBy(l => l.AccountNodeId)
            .Select(g => new { AccountNodeId = g.Key, Debit = g.Sum(l => l.Debit), Credit = g.Sum(l => l.Credit) })
            .ToListAsync();

        var openingMap = openingTotals.ToDictionary(x => x.AccountNodeId);
        var periodMap  = periodTotals.ToDictionary(x => x.AccountNodeId);

        var allAccounts = await _db.AccountNodes.ToListAsync();

        // Build flat list in tree order with depth
        var result = new List<TrialBalanceRowDto>();
        void Walk(Guid? parentId, int depth)
        {
            foreach (var a in allAccounts.Where(x => x.ParentId == parentId).OrderBy(x => x.Code))
            {
                openingMap.TryGetValue(a.Id, out var ob);
                periodMap.TryGetValue(a.Id, out var pb);

                decimal openingBalance = a.OpeningBalance + (ob?.Debit ?? 0) - (ob?.Credit ?? 0);
                decimal periodDebit    = pb?.Debit  ?? 0;
                decimal periodCredit   = pb?.Credit ?? 0;

                // For parent accounts, aggregate children below
                result.Add(new TrialBalanceRowDto
                {
                    Code           = a.Code,
                    NameAr         = a.NameAr,
                    NameEn         = a.NameEn,
                    AccountType    = a.AccountType,
                    IsLeaf         = a.IsLeaf,
                    Depth          = depth,
                    OpeningBalance = openingBalance,
                    PeriodDebit    = periodDebit,
                    PeriodCredit   = periodCredit
                });

                Walk(a.Id, depth + 1);
            }
        }
        Walk(null, 0);

        // Roll up parent totals from children
        for (int i = result.Count - 1; i >= 0; i--)
        {
            if (!result[i].IsLeaf)
            {
                var prefix = result[i].Code;
                var children = result.Where(r => r.Code != prefix && r.Code.StartsWith(prefix) && r.IsLeaf);
                result[i].OpeningBalance = children.Sum(c => c.OpeningBalance);
                result[i].PeriodDebit   = children.Sum(c => c.PeriodDebit);
                result[i].PeriodCredit  = children.Sum(c => c.PeriodCredit);
            }
        }

        return result.Where(r => r.OpeningBalance != 0 || r.PeriodDebit != 0 || r.PeriodCredit != 0).ToList();
    }

    // ── Backfill ──────────────────────────────────────────────────────────

    public async Task<bool> HasJournalEntriesAsync()
        => await _db.JournalEntries.AnyAsync();

    public async Task<List<string>> GetDistinctPartiesForAccountAsync(Guid accountId)
        => await _db.JournalEntryLines
            .Where(l => l.AccountNodeId == accountId && l.PartyName != null && l.PartyName != "")
            .Select(l => l.PartyName!)
            .Distinct()
            .OrderBy(p => p)
            .ToListAsync();

    public async Task<int> BackfillAsync(string userId)
    {
        await SeedDefaultChartAsync();

        var accounts        = await _db.AccountNodes.ToListAsync();
        var existingSources = (await _db.JournalEntries.Select(e => e.Source).ToListAsync()).ToHashSet();
        var seq             = await _db.JournalEntries.CountAsync();

        Guid?  FindAccount(string code) => accounts.FirstOrDefault(a => a.Code == code)?.Id;
        string NextNum() => $"JE-{(++seq):D5}";

        var batch   = new List<JournalEntry>();
        var created = 0;

        async Task FlushAsync()
        {
            if (batch.Count == 0) return;
            _db.JournalEntries.AddRange(batch);
            await _db.SaveChangesAsync();
            _db.ChangeTracker.Clear();
            batch.Clear();
        }

        void Enqueue(JournalEntry e, string src)
        {
            batch.Add(e);
            existingSources.Add(src);
            created++;
        }

        // Customer invoices → Dr Accounts Receivable / Cr Sales Revenue + VAT
        var custInvoices = await _db.Invoices
            .Include(i => i.Customer)
            .Where(i => i.InvoiceType == InvoiceType.Customer && !i.IsDeleted)
            .ToListAsync();
        foreach (var inv in custInvoices)
        {
            var src = $"CustomerInvoice:{inv.Id}";
            if (existingSources.Contains(src)) continue;
            var ar  = FindAccount("1103");
            var rev = FindAccount("411");
            var vat = FindAccount("2103");
            if (ar == null || rev == null || vat == null) continue;
            var cName = inv.Customer?.Name;
            Enqueue(BuildEntry(NextNum(), inv.InvoiceDate, userId, src,
                $"فاتورة عميل {inv.InvoiceNumber}", $"Customer Invoice {inv.InvoiceNumber}",
                new[] { (ar.Value, inv.TotalAfterTax, 0m, cName), (rev.Value, 0m, inv.Total, cName), (vat.Value, 0m, inv.Tax, (string?)null) }), src);
            if (batch.Count >= 200) await FlushAsync();
        }

        // Vendor invoices → Dr Purchases Cost / Cr Accounts Payable - Vendors
        var vendInvoices = await _db.Invoices
            .Include(i => i.Vendor)
            .Where(i => i.InvoiceType == InvoiceType.Vendor && !i.IsDeleted)
            .ToListAsync();
        foreach (var inv in vendInvoices)
        {
            var src = $"VendorInvoice:{inv.Id}";
            if (existingSources.Contains(src)) continue;
            var ap  = FindAccount("2101");
            var cst = FindAccount("5001");
            if (ap == null || cst == null) continue;
            var vName = inv.Vendor?.Name;
            Enqueue(BuildEntry(NextNum(), inv.InvoiceDate, userId, src,
                $"فاتورة مورد {inv.InvoiceNumber}", $"Vendor Invoice {inv.InvoiceNumber}",
                new[] { (cst.Value, inv.Total, 0m, vName), (ap.Value, 0m, inv.Total, vName) }), src);
            if (batch.Count >= 200) await FlushAsync();
        }

        // Cash receipts → Dr Bank / Cr Accounts Receivable
        var receipts = await _db.CashReceipts.Include(r => r.Customer).ToListAsync();
        foreach (var r in receipts)
        {
            var src = $"CashReceipt:{r.Id}";
            if (existingSources.Contains(src)) continue;
            var bank = FindAccount("1102");
            var ar   = FindAccount("1103");
            if (bank == null || ar == null) continue;
            var cName    = r.Customer?.Name;
            var bankName = BankDisplayName(r.BankName);
            Enqueue(BuildEntry(NextNum(), r.Date, userId, src,
                $"سند قبض {r.ReferenceNumber}", $"Cash Receipt {r.ReferenceNumber}",
                new[] { (bank.Value, r.Amount, 0m, bankName), (ar.Value, 0m, r.Amount, cName) }), src);
            if (batch.Count >= 200) await FlushAsync();
        }

        // Vendor payments → Dr Accounts Payable - Vendors / Cr Bank
        var vendPayments = await _db.VendorPayments.Include(p => p.Vendor).ToListAsync();
        foreach (var p in vendPayments)
        {
            var src = $"VendorPayment:{p.Id}";
            if (existingSources.Contains(src)) continue;
            var ap   = FindAccount("2101");
            var bank = FindAccount("1102");
            if (ap == null || bank == null) continue;
            var vName    = p.Vendor?.Name;
            var bankName = BankDisplayName(p.BankName);
            Enqueue(BuildEntry(NextNum(), p.Date, userId, src,
                $"سند دفع مورد {p.ReferenceNumber}", $"Vendor Payment {p.ReferenceNumber}",
                new[] { (ap.Value, p.Amount, 0m, vName), (bank.Value, 0m, p.Amount, bankName) }), src);
            if (batch.Count >= 200) await FlushAsync();
        }

        // Carrier payments → Dr Accounts Payable - Carriers / Cr Bank
        var carrierPayments = await _db.CarrierPayments.Include(p => p.Carrier).ToListAsync();
        foreach (var p in carrierPayments)
        {
            var src = $"CarrierPayment:{p.Id}";
            if (existingSources.Contains(src)) continue;
            var ap   = FindAccount("2102");
            var bank = FindAccount("1102");
            if (ap == null || bank == null) continue;
            var caName   = p.Carrier?.Name;
            var bankName = BankDisplayName(p.BankName);
            Enqueue(BuildEntry(NextNum(), p.Date, userId, src,
                $"سند دفع ناقل {p.ReferenceNumber}", $"Carrier Payment {p.ReferenceNumber}",
                new[] { (ap.Value, p.Amount, 0m, caName), (bank.Value, 0m, p.Amount, bankName) }), src);
            if (batch.Count >= 200) await FlushAsync();
        }

        await FlushAsync();
        return created;
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private async Task<string> NextEntryNumberAsync()
    {
        var count = await _db.JournalEntries.CountAsync();
        return $"JE-{(count + 1):D5}";
    }

    private static string? BankDisplayName(BankName? bank) => bank switch
    {
        BankName.AlRajhi => "بنك الراجحي",
        BankName.Inma    => "بنك إنما",
        _                => null
    };

    private static JournalEntry BuildEntry(string number, DateTime date, string userId, string source,
        string descAr, string descEn, IEnumerable<(Guid accountId, decimal debit, decimal credit, string? partyName)> lines)
        => new()
        {
            Id              = Guid.NewGuid(),
            EntryNumber     = number,
            Date            = date,
            DescriptionAr   = descAr,
            DescriptionEn   = descEn,
            Source          = source,
            CreatedByUserId = userId,
            CreatedAt       = DateTime.UtcNow,
            Lines           = lines.Select(l => new JournalEntryLine
            {
                Id            = Guid.NewGuid(),
                AccountNodeId = l.accountId,
                Debit         = l.debit,
                Credit        = l.credit,
                PartyName     = l.partyName
            }).ToList()
        };

    private async Task<Dictionary<Guid, decimal>> GetBalancesAsync()
    {
        return await _db.JournalEntryLines
            .GroupBy(l => l.AccountNodeId)
            .Select(g => new { Id = g.Key, Balance = g.Sum(l => l.Debit) - g.Sum(l => l.Credit) })
            .ToDictionaryAsync(x => x.Id, x => x.Balance);
    }

    private static AccountNodeDto MapDto(AccountNode a, Dictionary<Guid, decimal> balances)
        => new()
        {
            Id             = a.Id,
            Code           = a.Code,
            NameAr         = a.NameAr,
            NameEn         = a.NameEn,
            AccountType    = a.AccountType,
            ParentId       = a.ParentId,
            IsLeaf         = a.IsLeaf,
            OpeningBalance = a.OpeningBalance,
            Balance        = a.OpeningBalance + (balances.TryGetValue(a.Id, out var b) ? b : 0m)
        };

    private static JournalEntryDto MapEntryDto(JournalEntry e)
        => new()
        {
            Id            = e.Id,
            EntryNumber   = e.EntryNumber,
            Date          = e.Date,
            DescriptionAr = e.DescriptionAr,
            DescriptionEn = e.DescriptionEn,
            Source        = e.Source,
            TotalDebit    = e.Lines.Sum(l => l.Debit),
            TotalCredit   = e.Lines.Sum(l => l.Credit),
            CreatedAt     = e.CreatedAt,
            Lines         = e.Lines.Select(l => new JournalEntryLineDto
            {
                Id            = l.Id,
                AccountNodeId = l.AccountNodeId,
                AccountCode   = l.AccountNode?.Code   ?? "",
                AccountNameAr = l.AccountNode?.NameAr ?? "",
                AccountNameEn = l.AccountNode?.NameEn ?? "",
                Debit         = l.Debit,
                Credit        = l.Credit,
                Notes           = l.Notes,
                PartyName       = l.PartyName,
                CostCenterCode   = l.CostCenter?.Code,
                CostCenterNameAr = l.CostCenter?.NameAr,
                CostCenterNameEn = l.CostCenter?.NameEn
            }).ToList()
        };
}
