using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.DataContract.DTOs.Records;

public class RecordFilterRequest
{
    public RecordType? Type { get; set; }
    public string? Category { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
