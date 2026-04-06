namespace Zorvyn2.DataContract.DTOs.Dashboard;

public class SummaryResponse
{
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetBalance { get; set; }
    public int TotalRecords { get; set; }
}
