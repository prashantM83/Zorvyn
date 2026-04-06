using Zorvyn2.BAL.Interfaces;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Records;
using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.BAL.Services;

public class FinancialRecordService : IFinancialRecordService
{
    private readonly IFinancialRecordRepository _recordRepository;

    public FinancialRecordService(IFinancialRecordRepository recordRepository)
    {
        _recordRepository = recordRepository;
    }

    public async Task<ApiResponse<PaginatedResponse<RecordResponse>>> GetRecordsAsync(RecordFilterRequest filter)
    {
        var (records, totalCount) = await _recordRepository.GetFilteredAsync(filter);

        var response = new PaginatedResponse<RecordResponse>
        {
            Items = records.Select(MapToRecordResponse).ToList(),
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };

        return ApiResponse<PaginatedResponse<RecordResponse>>.SuccessResponse(response);
    }

    public async Task<ApiResponse<RecordResponse>> GetRecordByIdAsync(Guid id)
    {
        var record = await _recordRepository.GetByIdAsync(id);
        if (record == null)
        {
            return ApiResponse<RecordResponse>.FailResponse("Financial record not found.");
        }

        return ApiResponse<RecordResponse>.SuccessResponse(MapToRecordResponse(record));
    }

    public async Task<ApiResponse<RecordResponse>> CreateRecordAsync(CreateRecordRequest request, Guid userId)
    {
        var record = new FinancialRecord
        {
            Id = Guid.NewGuid(),
            Amount = request.Amount,
            Type = request.Type.ToString(),
            Category = request.Category.Trim(),
            Date = request.Date,
            Description = request.Description?.Trim(),
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createdRecord = await _recordRepository.CreateAsync(record);
        return ApiResponse<RecordResponse>.SuccessResponse(
            MapToRecordResponse(createdRecord), "Financial record created successfully.");
    }

    public async Task<ApiResponse<RecordResponse>> UpdateRecordAsync(Guid id, UpdateRecordRequest request)
    {
        var record = await _recordRepository.GetByIdAsync(id);
        if (record == null)
        {
            return ApiResponse<RecordResponse>.FailResponse("Financial record not found.");
        }

        record.Amount = request.Amount;
        record.Type = request.Type.ToString();
        record.Category = request.Category.Trim();
        record.Date = request.Date;
        record.Description = request.Description?.Trim();

        await _recordRepository.UpdateAsync(record);
        return ApiResponse<RecordResponse>.SuccessResponse(
            MapToRecordResponse(record), "Financial record updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteRecordAsync(Guid id)
    {
        var record = await _recordRepository.GetByIdAsync(id);
        if (record == null)
        {
            return ApiResponse<bool>.FailResponse("Financial record not found.");
        }

        // Soft delete
        record.IsDeleted = true;
        await _recordRepository.UpdateAsync(record);

        return ApiResponse<bool>.SuccessResponse(true, "Financial record deleted successfully.");
    }

    private static RecordResponse MapToRecordResponse(FinancialRecord record)
    {
        return new RecordResponse
        {
            Id = record.Id,
            Amount = record.Amount,
            Type = record.Type,
            Category = record.Category,
            Date = record.Date,
            Description = record.Description,
            CreatedBy = record.CreatedBy?.FullName ?? "Unknown",
            CreatedAt = record.CreatedAt,
            UpdatedAt = record.UpdatedAt
        };
    }
}
