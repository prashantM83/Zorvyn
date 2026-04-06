using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zorvyn2.BAL.Interfaces;

namespace Zorvyn2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>
    /// Get dashboard summary (total income, expenses, net balance) — All authenticated users
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Roles = "Viewer,Analyst,Admin")]
    public async Task<IActionResult> GetSummary()
    {
        var result = await _dashboardService.GetSummaryAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get income/expense breakdown by category — Analyst and Admin only
    /// </summary>
    [HttpGet("category-breakdown")]
    [Authorize(Roles = "Analyst,Admin")]
    public async Task<IActionResult> GetCategoryBreakdown()
    {
        var result = await _dashboardService.GetCategoryBreakdownAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get monthly income/expense trends — Analyst and Admin only
    /// </summary>
    [HttpGet("monthly-trends")]
    [Authorize(Roles = "Analyst,Admin")]
    public async Task<IActionResult> GetMonthlyTrends()
    {
        var result = await _dashboardService.GetMonthlyTrendsAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get recent financial activity — All authenticated users
    /// </summary>
    [HttpGet("recent-activity")]
    [Authorize(Roles = "Viewer,Analyst,Admin")]
    public async Task<IActionResult> GetRecentActivity([FromQuery, Range(1, 100)] int count = 10)
    {
        var result = await _dashboardService.GetRecentActivityAsync(count);
        return Ok(result);
    }
}
