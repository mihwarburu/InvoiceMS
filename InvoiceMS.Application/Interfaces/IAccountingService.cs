using InvoiceMS.Application.DTOs.Accounting;

namespace InvoiceMS.Application.Interfaces;

public interface IAccountingService
{
    // Chart of Accounts
    Task<List<AccountNodeDto>> GetChartOfAccountsAsync();
    Task<List<AccountNodeDto>> GetFlatAccountsAsync();
    Task<AccountNodeDto?>      GetAccountAsync(Guid id);
    Task<Guid>                 SaveAccountAsync(SaveAccountNodeDto dto);
    Task                       DeleteAccountAsync(Guid id);
    Task                       SeedDefaultChartAsync();

    // Journal Entries
    Task<List<JournalEntryDto>> GetJournalEntriesAsync(DateTime? from, DateTime? to);
    Task<int>                   CountJournalEntriesAsync(DateTime? from, DateTime? to);
    Task<List<JournalEntryDto>> GetJournalEntriesPagedAsync(DateTime? from, DateTime? to, int page, int pageSize);
    Task<JournalEntryDto?>      GetJournalEntryAsync(Guid id);
    Task<Guid>                  CreateJournalEntryAsync(SaveJournalEntryDto dto, string userId);
    Task                        DeleteJournalEntryAsync(Guid id);

    Task<List<string>> GetDistinctPartiesForAccountAsync(Guid accountId);

    // Reports
    Task<List<TrialBalanceRowDto>> GetTrialBalanceAsync(DateTime from, DateTime to);

    // Backfill
    Task<int>  BackfillAsync(string userId);
    Task<bool> HasJournalEntriesAsync();
}
