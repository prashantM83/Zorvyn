using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Records;

namespace Zorvyn2.BAL.Interfaces;

public interface IFinancialRecordService
{
    Task<ApiResponse<PaginatedResponse<RecordResponse>>> GetRecordsAsync(RecordFilterRequest filter);
    Task<ApiResponse<RecordResponse>> GetRecordByIdAsync(Guid id);
    Task<ApiResponse<RecordResponse>> CreateRecordAsync(CreateRecordRequest request, Guid userId);
    Task<ApiResponse<RecordResponse>> UpdateRecordAsync(Guid id, UpdateRecordRequest request);
    Task<ApiResponse<bool>> DeleteRecordAsync(Guid id);
}
