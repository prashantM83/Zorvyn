using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.DataContract.DTOs.Records;

public class UpdateRecordRequest
{
    public decimal Amount { get; set; }
    public RecordType Type { get; set; }
    public string Category { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string? Description { get; set; }
}
