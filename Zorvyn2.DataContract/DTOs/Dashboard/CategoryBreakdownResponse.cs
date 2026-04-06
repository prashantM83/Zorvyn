namespace Zorvyn2.DataContract.DTOs.Dashboard;

public class CategoryBreakdownResponse
{
    public string Category { get; set; } = string.Empty;
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal Net { get; set; }
}
