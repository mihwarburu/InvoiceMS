using InvoiceMS.Application.DTOs.Bank;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class BankService : IBankService
{
    private readonly AppDbContext _db;

    public BankService(AppDbContext db) => _db = db;

    public async Task<List<BankDto>> GetAllAsync()
        => await _db.Banks.OrderBy(b => b.NameAr).Select(b => Map(b)).ToListAsync();

    public async Task<BankDto?> GetAsync(Guid id)
    {
        var b = await _db.Banks.FindAsync(id);
        return b == null ? null : Map(b);
    }

    public async Task<Guid> SaveAsync(SaveBankDto dto)
    {
        if (dto.Id.HasValue)
        {
            var b = await _db.Banks.FindAsync(dto.Id.Value);
            if (b != null)
            {
                b.NameAr        = dto.NameAr;
                b.NameEn        = dto.NameEn;
                b.AccountNumber = dto.AccountNumber;
                b.BranchName    = dto.BranchName;
                b.AccountNodeId = dto.AccountNodeId;
                await _db.SaveChangesAsync();
                return b.Id;
            }
        }

        var bank = new Bank
        {
            Id            = Guid.NewGuid(),
            NameAr        = dto.NameAr,
            NameEn        = dto.NameEn,
            AccountNumber = dto.AccountNumber,
            BranchName    = dto.BranchName,
            AccountNodeId = dto.AccountNodeId
        };
        _db.Banks.Add(bank);
        await _db.SaveChangesAsync();
        return bank.Id;
    }

    public async Task DeleteAsync(Guid id)
    {
        var b = await _db.Banks.FindAsync(id);
        if (b == null) return;
        // Never delete the account node — it has balances that belong to the chart of accounts.
        _db.Banks.Remove(b);
        await _db.SaveChangesAsync();
    }

    public Task SyncAccountNodesAsync() => Task.CompletedTask;

    private static BankDto Map(Bank b) => new()
    {
        Id            = b.Id,
        NameAr        = b.NameAr,
        NameEn        = b.NameEn,
        AccountNumber = b.AccountNumber,
        BranchName    = b.BranchName,
        AccountNodeId = b.AccountNodeId
    };

    private static string DisplayName(string name, string? branch)
        => string.IsNullOrWhiteSpace(branch) ? name : $"{name} - {branch}";
}
