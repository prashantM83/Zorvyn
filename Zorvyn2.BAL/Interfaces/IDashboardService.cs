using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Dashboard;

namespace Zorvyn2.BAL.Interfaces;

public interface IDashboardService
{
    Task<ApiResponse<SummaryResponse>> GetSummaryAsync();
    Task<ApiResponse<List<CategoryBreakdownResponse>>> GetCategoryBreakdownAsync();
    Task<ApiResponse<List<TrendResponse>>> GetMonthlyTrendsAsync();
    Task<ApiResponse<List<RecentActivityResponse>>> GetRecentActivityAsync(int count = 10);
}
