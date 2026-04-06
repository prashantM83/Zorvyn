using Microsoft.EntityFrameworkCore;
using Moq;
using Zorvyn2.BAL.Services;
using Zorvyn2.DAL.Data;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;

namespace Zorvyn2.Tests.Services;

public class DashboardServiceTests
{
    private readonly Mock<IFinancialRecordRepository> _recordRepositoryMock;

    public DashboardServiceTests()
    {
        _recordRepositoryMock = new Mock<IFinancialRecordRepository>();
    }

    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);

        // Seed roles
        context.Roles.AddRange(
            new Role { Id = 1, Name = "Viewer", Description = "View only" },
            new Role { Id = 2, Name = "Analyst", Description = "View + analytics" },
            new Role { Id = 3, Name = "Admin", Description = "Full access" }
        );

        // Seed a user
        var user = new User
        {
            Id = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890"),
            FullName = "Test Admin",
            Email = "admin@test.com",
            PasswordHash = "hash",
            RoleId = 3,
            IsActive = true
        };
        context.Users.Add(user);

        // Seed financial records
        context.FinancialRecords.AddRange(
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 5000, Type = "Income", Category = "Salary", Date = new DateTime(2026, 1, 15), CreatedByUserId = user.Id },
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 2000, Type = "Income", Category = "Freelance", Date = new DateTime(2026, 1, 20), CreatedByUserId = user.Id },
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 1500, Type = "Expense", Category = "Rent", Date = new DateTime(2026, 1, 5), CreatedByUserId = user.Id },
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 300, Type = "Expense", Category = "Food", Date = new DateTime(2026, 2, 10), CreatedByUserId = user.Id },
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 3000, Type = "Income", Category = "Salary", Date = new DateTime(2026, 2, 15), CreatedByUserId = user.Id }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task GetSummary_ReturnsCorrectTotals()
    {
        // Arrange
        _recordRepositoryMock.Setup(r => r.GetTotalByTypeAsync("Income")).ReturnsAsync(10000m);
        _recordRepositoryMock.Setup(r => r.GetTotalByTypeAsync("Expense")).ReturnsAsync(1800m);
        _recordRepositoryMock.Setup(r => r.GetTotalCountAsync()).ReturnsAsync(5);

        using var context = CreateInMemoryContext();
        var service = new DashboardService(_recordRepositoryMock.Object, context);

        // Act
        var result = await service.GetSummaryAsync();

        // Assert
        Assert.True(result.Success);
        Assert.Equal(10000m, result.Data!.TotalIncome);
        Assert.Equal(1800m, result.Data.TotalExpenses);
        Assert.Equal(8200m, result.Data.NetBalance);
        Assert.Equal(5, result.Data.TotalRecords);
    }

    [Fact]
    public async Task GetCategoryBreakdown_GroupsCorrectly()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = new DashboardService(_recordRepositoryMock.Object, context);

        // Act
        var result = await service.GetCategoryBreakdownAsync();

        // Assert
        Assert.True(result.Success);
        Assert.NotEmpty(result.Data!);

        var data = result.Data!;

        var salaryCategory = data.FirstOrDefault(c => c.Category == "Salary");
        Assert.NotNull(salaryCategory);
        Assert.Equal(8000m, salaryCategory!.TotalIncome); // 5000 + 3000
        Assert.Equal(0m, salaryCategory.TotalExpenses);
    }

    [Fact]
    public async Task GetMonthlyTrends_ReturnsChronologicalData()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var service = new DashboardService(_recordRepositoryMock.Object, context);

        // Act
        var result = await service.GetMonthlyTrendsAsync();

        // Assert
        Assert.True(result.Success);
        Assert.NotEmpty(result.Data!);

        var data = result.Data!;

        // Should be sorted chronologically
        for (int i = 1; i < data.Count; i++)
        {
            var prev = data[i - 1];
            var curr = data[i];
            Assert.True(
                prev.Year < curr.Year || (prev.Year == curr.Year && prev.Month <= curr.Month),
                "Monthly trends should be in chronological order");
        }

        // Month names should be populated
        Assert.All(data, trend => Assert.NotEmpty(trend.MonthName));
    }

    [Fact]
    public async Task GetRecentActivity_ReturnsLatestRecords()
    {
        // Arrange
        var recentRecords = new List<FinancialRecord>
        {
            new FinancialRecord
            {
                Id = Guid.NewGuid(), Amount = 500, Type = "Expense", Category = "Food",
                Date = DateTime.UtcNow, CreatedAt = DateTime.UtcNow,
                CreatedBy = new User { FullName = "Admin" }
            },
            new FinancialRecord
            {
                Id = Guid.NewGuid(), Amount = 3000, Type = "Income", Category = "Salary",
                Date = DateTime.UtcNow.AddDays(-1), CreatedAt = DateTime.UtcNow.AddDays(-1),
                CreatedBy = new User { FullName = "Admin" }
            }
        };

        _recordRepositoryMock.Setup(r => r.GetRecentAsync(5)).ReturnsAsync(recentRecords);

        using var context = CreateInMemoryContext();
        var service = new DashboardService(_recordRepositoryMock.Object, context);

        // Act
        var result = await service.GetRecentActivityAsync(5);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.Count);
        Assert.Equal(500m, result.Data[0].Amount);
    }
}
