using Zorvyn2.DAL.Entities;
using Zorvyn2.DataContract.DTOs.Records;

namespace Zorvyn2.DAL.Repositories.Interfaces;

public interface IFinancialRecordRepository
{
    Task<FinancialRecord?> GetByIdAsync(Guid id);
    Task<(List<FinancialRecord> Records, int TotalCount)> GetFilteredAsync(RecordFilterRequest filter);
    Task<FinancialRecord> CreateAsync(FinancialRecord record);
    Task UpdateAsync(FinancialRecord record);
    Task<decimal> GetTotalByTypeAsync(string type);
    Task<int> GetTotalCountAsync();
    Task<List<FinancialRecord>> GetRecentAsync(int count);
}
