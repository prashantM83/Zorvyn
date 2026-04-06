using Moq;
using Zorvyn2.BAL.Services;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.DTOs.Records;
using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.Tests.Services;

public class FinancialRecordServiceTests
{
    private readonly Mock<IFinancialRecordRepository> _recordRepositoryMock;
    private readonly FinancialRecordService _service;

    public FinancialRecordServiceTests()
    {
        _recordRepositoryMock = new Mock<IFinancialRecordRepository>();
        _service = new FinancialRecordService(_recordRepositoryMock.Object);
    }

    [Fact]
    public async Task CreateRecord_ValidInput_ReturnsRecord()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new CreateRecordRequest
        {
            Amount = 5000m,
            Type = RecordType.Income,
            Category = "Salary",
            Date = DateTime.UtcNow,
            Description = "Monthly salary"
        };

        _recordRepositoryMock.Setup(r => r.CreateAsync(It.IsAny<FinancialRecord>()))
            .ReturnsAsync((FinancialRecord record) =>
            {
                record.CreatedBy = new User { FullName = "Test User" };
                return record;
            });

        // Act
        var result = await _service.CreateRecordAsync(request, userId);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(5000m, result.Data!.Amount);
        Assert.Equal("Income", result.Data.Type);
        Assert.Equal("Salary", result.Data.Category);
    }

    [Fact]
    public async Task GetRecordById_Exists_ReturnsRecord()
    {
        // Arrange
        var recordId = Guid.NewGuid();
        var record = new FinancialRecord
        {
            Id = recordId,
            Amount = 1500m,
            Type = "Expense",
            Category = "Rent",
            Date = DateTime.UtcNow,
            Description = "Monthly rent",
            CreatedBy = new User { FullName = "Test User" }
        };

        _recordRepositoryMock.Setup(r => r.GetByIdAsync(recordId))
            .ReturnsAsync(record);

        // Act
        var result = await _service.GetRecordByIdAsync(recordId);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(recordId, result.Data!.Id);
        Assert.Equal(1500m, result.Data.Amount);
    }

    [Fact]
    public async Task GetRecordById_NotFound_ReturnsError()
    {
        // Arrange
        var recordId = Guid.NewGuid();
        _recordRepositoryMock.Setup(r => r.GetByIdAsync(recordId))
            .ReturnsAsync((FinancialRecord?)null);

        // Act
        var result = await _service.GetRecordByIdAsync(recordId);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("not found", result.Message);
    }

    [Fact]
    public async Task DeleteRecord_Exists_SoftDeletes()
    {
        // Arrange
        var recordId = Guid.NewGuid();
        var record = new FinancialRecord
        {
            Id = recordId,
            Amount = 500m,
            Type = "Expense",
            Category = "Food",
            IsDeleted = false,
            CreatedBy = new User { FullName = "Test User" }
        };

        _recordRepositoryMock.Setup(r => r.GetByIdAsync(recordId))
            .ReturnsAsync(record);

        _recordRepositoryMock.Setup(r => r.UpdateAsync(It.IsAny<FinancialRecord>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.DeleteRecordAsync(recordId);

        // Assert
        Assert.True(result.Success);
        Assert.True(record.IsDeleted); // Verify soft delete was set
        _recordRepositoryMock.Verify(r => r.UpdateAsync(It.Is<FinancialRecord>(f => f.IsDeleted == true)), Times.Once);
    }

    [Fact]
    public async Task DeleteRecord_NotFound_ReturnsError()
    {
        // Arrange
        var recordId = Guid.NewGuid();
        _recordRepositoryMock.Setup(r => r.GetByIdAsync(recordId))
            .ReturnsAsync((FinancialRecord?)null);

        // Act
        var result = await _service.DeleteRecordAsync(recordId);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("not found", result.Message);
    }

    [Fact]
    public async Task GetRecords_WithFilters_ReturnsPaginated()
    {
        // Arrange
        var filter = new RecordFilterRequest
        {
            Type = RecordType.Income,
            Page = 1,
            PageSize = 10
        };

        var records = new List<FinancialRecord>
        {
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 3000, Type = "Income", Category = "Salary", Date = DateTime.UtcNow, CreatedBy = new User { FullName = "User1" } },
            new FinancialRecord { Id = Guid.NewGuid(), Amount = 500, Type = "Income", Category = "Freelance", Date = DateTime.UtcNow, CreatedBy = new User { FullName = "User2" } }
        };

        _recordRepositoryMock.Setup(r => r.GetFilteredAsync(filter))
            .ReturnsAsync((records, 2));

        // Act
        var result = await _service.GetRecordsAsync(filter);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.TotalCount);
        Assert.Equal(2, result.Data.Items.Count);
        Assert.All(result.Data.Items, item => Assert.Equal("Income", item.Type));
    }
}
