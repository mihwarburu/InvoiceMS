using InvoiceMS.Application.DTOs.DailyReport;
using InvoiceMS.Application.Interfaces;
using InvoiceMS.Domain.Entities;
using InvoiceMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceMS.Infrastructure.Services;

public class DailyReportService : IDailyReportService
{
    private readonly AppDbContext _db;

    public DailyReportService(AppDbContext db) => _db = db;

    public async Task<List<DailyReportDto>> GetAllAsync(string? userId = null, DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var query = _db.DailyReports
            .Include(r => r.Employee)
            .Include(r => r.Tasks)
            .AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(r => r.UserId == userId);
        if (dateFrom.HasValue)
            query = query.Where(r => r.Date >= dateFrom.Value.Date);
        if (dateTo.HasValue)
            query = query.Where(r => r.Date <= dateTo.Value.Date);

        var list = await query.OrderByDescending(r => r.Date).ThenBy(r => r.UserDisplayName).ToListAsync();
        return list.Select(Map).ToList();
    }

    public async Task<DailyReportDto?> GetByIdAsync(Guid id)
    {
        var r = await _db.DailyReports
            .Include(x => x.Employee)
            .Include(x => x.Tasks)
            .FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? null : Map(r);
    }

    public async Task<Guid> CreateAsync(CreateDailyReportDto dto)
    {
        var id = Guid.NewGuid();
        var report = new DailyReport
        {
            Id              = id,
            UserId          = dto.UserId,
            UserDisplayName = dto.UserDisplayName,
            EmployeeId      = dto.EmployeeId,
            Date            = dto.Date,
            Notes           = dto.Notes ?? string.Empty,
            ManagementNotes = dto.ManagementNotes ?? string.Empty,
            CreatedAt       = DateTime.UtcNow
        };

        int order = 1;
        foreach (var t in dto.Tasks)
        {
            if (string.IsNullOrWhiteSpace(t.TaskName) && string.IsNullOrWhiteSpace(t.PlannedTask) && string.IsNullOrWhiteSpace(t.PendingReason))
                continue;
            report.Tasks.Add(new DailyReportTask
            {
                Id                   = Guid.NewGuid(),
                TaskName             = t.TaskName ?? string.Empty,
                PlannedTask          = t.PlannedTask ?? string.Empty,
                IsCompleted          = t.IsCompleted,
                CompletionPercentage = t.CompletionPercentage,
                PendingReason        = t.PendingReason ?? string.Empty,
                SortOrder            = t.SortOrder > 0 ? t.SortOrder : order++
            });
        }

        _db.DailyReports.Add(report);
        await _db.SaveChangesAsync();
        return id;
    }

    public async Task UpdateAsync(EditDailyReportDto dto)
    {
        // Load report WITHOUT tasks to avoid change tracker conflict when GetByIdAsync
        // was already called on the same scoped DbContext in the controller.
        var report = await _db.DailyReports.FirstOrDefaultAsync(x => x.Id == dto.Id);
        if (report == null) return;

        report.Date            = dto.Date;
        report.Notes           = dto.Notes ?? string.Empty;
        report.ManagementNotes = dto.ManagementNotes ?? string.Empty;

        // Delete existing tasks via direct SQL to bypass change tracker entirely.
        await _db.DailyReportTasks
            .Where(t => t.DailyReportId == dto.Id)
            .ExecuteDeleteAsync();

        int order = 1;
        foreach (var t in dto.Tasks)
        {
            if (string.IsNullOrWhiteSpace(t.TaskName) && string.IsNullOrWhiteSpace(t.PlannedTask) && string.IsNullOrWhiteSpace(t.PendingReason))
                continue;
            _db.DailyReportTasks.Add(new DailyReportTask
            {
                Id                   = Guid.NewGuid(),
                DailyReportId        = dto.Id,
                TaskName             = t.TaskName ?? string.Empty,
                PlannedTask          = t.PlannedTask ?? string.Empty,
                IsCompleted          = t.IsCompleted,
                CompletionPercentage = t.CompletionPercentage,
                PendingReason        = t.PendingReason ?? string.Empty,
                SortOrder            = t.SortOrder > 0 ? t.SortOrder : order++
            });
        }

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var r = await _db.DailyReports.FindAsync(id);
        if (r == null) return;
        _db.DailyReports.Remove(r);
        await _db.SaveChangesAsync();
    }

    public async Task SaveAdminCommentAsync(Guid id, string comment)
    {
        var r = await _db.DailyReports.FindAsync(id);
        if (r == null) return;
        r.AdminComment     = comment ?? string.Empty;
        r.AdminCommentedAt = string.IsNullOrWhiteSpace(comment) ? null : DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task SaveAttachmentAsync(Guid id, string path, string fileName)
    {
        var r = await _db.DailyReports.FindAsync(id);
        if (r == null) return;
        r.AttachmentPath     = path;
        r.AttachmentFileName = fileName;
        await _db.SaveChangesAsync();
    }

    private static DailyReportDto Map(DailyReport r) => new()
    {
        Id                = r.Id,
        UserId            = r.UserId,
        UserDisplayName   = r.UserDisplayName,
        EmployeeId        = r.EmployeeId,
        EmployeeName      = r.Employee?.Name ?? string.Empty,
        Date              = r.Date,
        Notes             = r.Notes,
        ManagementNotes   = r.ManagementNotes,
        AdminComment      = r.AdminComment,
        AdminCommentedAt  = r.AdminCommentedAt,
        AttachmentPath    = r.AttachmentPath,
        AttachmentFileName= r.AttachmentFileName,
        CreatedAt         = r.CreatedAt,
        Tasks           = r.Tasks.Select(t => new DailyReportTaskDto
        {
            Id                   = t.Id,
            TaskName             = t.TaskName,
            PlannedTask          = t.PlannedTask,
            IsCompleted          = t.IsCompleted,
            CompletionPercentage = t.CompletionPercentage,
            PendingReason        = t.PendingReason,
            SortOrder            = t.SortOrder
        }).OrderBy(t => t.SortOrder).ToList()
    };
}
