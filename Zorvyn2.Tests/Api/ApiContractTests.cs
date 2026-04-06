using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Zorvyn2.Api.Controllers;
using Zorvyn2.Api.Validators;
using Zorvyn2.DataContract.DTOs.Users;

namespace Zorvyn2.Tests.Api;

public class ApiContractTests
{
    [Fact]
    public void UsersController_ShouldRequireAdminRole()
    {
        // Arrange
        var authorizeAttribute = typeof(UsersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        // Assert
        Assert.NotNull(authorizeAttribute);
        Assert.Equal("Admin", authorizeAttribute!.Roles);
    }

    [Fact]
    public void DashboardController_RecentActivity_ShouldEnforceCountRange()
    {
        // Arrange
        var method = typeof(DashboardController).GetMethod(nameof(DashboardController.GetRecentActivity));
        Assert.NotNull(method);

        var countParameter = method!.GetParameters().FirstOrDefault(p => p.Name == "count");
        Assert.NotNull(countParameter);

        // Act
        var rangeAttribute = countParameter!
            .GetCustomAttributes(typeof(RangeAttribute), inherit: true)
            .Cast<RangeAttribute>()
            .FirstOrDefault();

        // Assert
        Assert.NotNull(rangeAttribute);
        Assert.Equal(1, rangeAttribute!.Minimum);
        Assert.Equal(100, rangeAttribute.Maximum);
    }

    [Fact]
    public void UpdateStatusRequest_IsActive_ShouldBeNullableBoolean()
    {
        // Arrange
        var property = typeof(UpdateStatusRequest).GetProperty(nameof(UpdateStatusRequest.IsActive));

        // Assert
        Assert.NotNull(property);
        Assert.Equal(typeof(bool), Nullable.GetUnderlyingType(property!.PropertyType));
    }

    [Fact]
    public void UpdateStatusRequestValidator_ShouldFail_WhenIsActiveMissing()
    {
        // Arrange
        var validator = new UpdateStatusRequestValidator();
        var request = new UpdateStatusRequest();

        // Act
        var result = validator.Validate(request);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateStatusRequest.IsActive));
    }
}
