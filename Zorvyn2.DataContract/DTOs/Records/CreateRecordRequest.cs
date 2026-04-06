using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.DataContract.DTOs.Records;

public class CreateRecordRequest
{
    public decimal Amount { get; set; }
    public RecordType Type { get; set; }
    public string Category { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string? Description { get; set; }
}
