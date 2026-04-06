using Microsoft.EntityFrameworkCore;
using Zorvyn2.DAL.Data;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.DTOs.Records;
using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.DAL.Repositories;

public class FinancialRecordRepository : IFinancialRecordRepository
{
    private readonly AppDbContext _context;

    public FinancialRecordRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<FinancialRecord?> GetByIdAsync(Guid id)
    {
        return await _context.FinancialRecords
            .Include(f => f.CreatedBy)
            .FirstOrDefaultAsync(f => f.Id == id);
    }

    public async Task<(List<FinancialRecord> Records, int TotalCount)> GetFilteredAsync(RecordFilterRequest filter)
    {
        var query = _context.FinancialRecords
            .Include(f => f.CreatedBy)
            .AsQueryable();

        // Apply filters dynamically
        if (filter.Type.HasValue)
        {
            var typeString = filter.Type.Value.ToString();
            query = query.Where(f => f.Type == typeString);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            query = query.Where(f => f.Category.ToLower().Contains(filter.Category.ToLower()));
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(f => f.Date >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(f => f.Date <= filter.EndDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.ToLower();
            query = query.Where(f =>
                (f.Description != null && f.Description.ToLower().Contains(search)) ||
                f.Category.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync();

        var records = await query
            .OrderByDescending(f => f.Date)
            .ThenByDescending(f => f.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return (records, totalCount);
    }

    public async Task<FinancialRecord> CreateAsync(FinancialRecord record)
    {
        _context.FinancialRecords.Add(record);
        await _context.SaveChangesAsync();

        // Reload with CreatedBy included
        await _context.Entry(record).Reference(f => f.CreatedBy).LoadAsync();
        return record;
    }

    public async Task UpdateAsync(FinancialRecord record)
    {
        record.UpdatedAt = DateTime.UtcNow;
        _context.FinancialRecords.Update(record);
        await _context.SaveChangesAsync();
    }

    public async Task<decimal> GetTotalByTypeAsync(string type)
    {
        return await _context.FinancialRecords
            .Where(f => f.Type == type)
            .SumAsync(f => f.Amount);
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _context.FinancialRecords.CountAsync();
    }

    public async Task<List<FinancialRecord>> GetRecentAsync(int count)
    {
        return await _context.FinancialRecords
            .Include(f => f.CreatedBy)
            .OrderByDescending(f => f.CreatedAt)
            .Take(count)
            .ToListAsync();
    }
}
