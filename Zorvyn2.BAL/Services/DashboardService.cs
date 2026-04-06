using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Zorvyn2.BAL.Interfaces;
using Zorvyn2.DAL.Data;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Dashboard;

namespace Zorvyn2.BAL.Services;

public class DashboardService : IDashboardService
{
    private readonly IFinancialRecordRepository _recordRepository;
    private readonly AppDbContext _context;

    public DashboardService(IFinancialRecordRepository recordRepository, AppDbContext context)
    {
        _recordRepository = recordRepository;
        _context = context;
    }

    public async Task<ApiResponse<SummaryResponse>> GetSummaryAsync()
    {
        var totalIncome = await _recordRepository.GetTotalByTypeAsync("Income");
        var totalExpenses = await _recordRepository.GetTotalByTypeAsync("Expense");
        var totalRecords = await _recordRepository.GetTotalCountAsync();

        var summary = new SummaryResponse
        {
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            NetBalance = totalIncome - totalExpenses,
            TotalRecords = totalRecords
        };

        return ApiResponse<SummaryResponse>.SuccessResponse(summary);
    }

    public async Task<ApiResponse<List<CategoryBreakdownResponse>>> GetCategoryBreakdownAsync()
    {
        var records = await _context.FinancialRecords
            .GroupBy(f => f.Category)
            .Select(g => new CategoryBreakdownResponse
            {
                Category = g.Key,
                TotalIncome = g.Where(f => f.Type == "Income").Sum(f => f.Amount),
                TotalExpenses = g.Where(f => f.Type == "Expense").Sum(f => f.Amount),
                Net = g.Where(f => f.Type == "Income").Sum(f => f.Amount) -
                      g.Where(f => f.Type == "Expense").Sum(f => f.Amount)
            })
            .OrderByDescending(c => c.TotalIncome + c.TotalExpenses)
            .ToListAsync();

        return ApiResponse<List<CategoryBreakdownResponse>>.SuccessResponse(records);
    }

    public async Task<ApiResponse<List<TrendResponse>>> GetMonthlyTrendsAsync()
    {
        var trends = await _context.FinancialRecords
            .GroupBy(f => new { f.Date.Year, f.Date.Month })
            .Select(g => new TrendResponse
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                MonthName = "", // Will be set after query
                TotalIncome = g.Where(f => f.Type == "Income").Sum(f => f.Amount),
                TotalExpenses = g.Where(f => f.Type == "Expense").Sum(f => f.Amount),
                Net = g.Where(f => f.Type == "Income").Sum(f => f.Amount) -
                      g.Where(f => f.Type == "Expense").Sum(f => f.Amount)
            })
            .OrderBy(t => t.Year)
            .ThenBy(t => t.Month)
            .ToListAsync();

        // Set month names (can't do in SQL)
        foreach (var trend in trends)
        {
            trend.MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(trend.Month);
        }

        return ApiResponse<List<TrendResponse>>.SuccessResponse(trends);
    }

    public async Task<ApiResponse<List<RecentActivityResponse>>> GetRecentActivityAsync(int count = 10)
    {
        var records = await _recordRepository.GetRecentAsync(count);

        var recentActivities = records.Select(r => new RecentActivityResponse
        {
            Id = r.Id,
            Amount = r.Amount,
            Type = r.Type,
            Category = r.Category,
            Date = r.Date,
            Description = r.Description,
            CreatedBy = r.CreatedBy?.FullName ?? "Unknown",
            CreatedAt = r.CreatedAt
        }).ToList();

        return ApiResponse<List<RecentActivityResponse>>.SuccessResponse(recentActivities);
    }
}
