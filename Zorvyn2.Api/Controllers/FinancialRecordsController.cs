using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zorvyn2.BAL.Interfaces;
using Zorvyn2.DataContract.DTOs.Records;

namespace Zorvyn2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FinancialRecordsController : ControllerBase
{
    private readonly IFinancialRecordService _recordService;

    public FinancialRecordsController(IFinancialRecordService recordService)
    {
        _recordService = recordService;
    }

    /// <summary>
    /// Get financial records with optional filters and pagination — All authenticated users
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Viewer,Analyst,Admin")]
    public async Task<IActionResult> GetRecords([FromQuery] RecordFilterRequest filter)
    {
        var result = await _recordService.GetRecordsAsync(filter);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific financial record by ID — All authenticated users
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Viewer,Analyst,Admin")]
    public async Task<IActionResult> GetRecordById(Guid id)
    {
        var result = await _recordService.GetRecordByIdAsync(id);
        if (!result.Success)
        {
            return NotFound(result);
        }
        return Ok(result);
    }

    /// <summary>
    /// Create a new financial record — Admin only
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateRecord([FromBody] CreateRecordRequest request)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var result = await _recordService.CreateRecordAsync(request, userId);
        if (!result.Success)
        {
            return BadRequest(result);
        }
        return StatusCode(201, result);
    }

    /// <summary>
    /// Update an existing financial record — Admin only
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRecord(Guid id, [FromBody] UpdateRecordRequest request)
    {
        var result = await _recordService.UpdateRecordAsync(id, request);
        if (!result.Success)
        {
            return NotFound(result);
        }
        return Ok(result);
    }

    /// <summary>
    /// Soft-delete a financial record — Admin only
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteRecord(Guid id)
    {
        var result = await _recordService.DeleteRecordAsync(id);
        if (!result.Success)
        {
            return NotFound(result);
        }
        return NoContent();
    }
}
