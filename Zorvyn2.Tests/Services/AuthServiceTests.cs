using Microsoft.Extensions.Configuration;
using Moq;
using Zorvyn2.BAL.Services;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.DTOs.Auth;

namespace Zorvyn2.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly IConfiguration _configuration;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();

        var inMemorySettings = new Dictionary<string, string?>
        {
            { "JwtSettings:SecretKey", "TestSecretKeyThatIsAtLeast32CharactersLong!" },
            { "JwtSettings:Issuer", "TestIssuer" },
            { "JwtSettings:Audience", "TestAudience" },
            { "JwtSettings:ExpiryInHours", "24" }
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        _authService = new AuthService(_userRepositoryMock.Object, _configuration);
    }

    [Fact]
    public async Task Register_ValidInput_ReturnsTokenAndUser()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1"
        };

        _userRepositoryMock.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null))
            .ReturnsAsync(false);

        _userRepositoryMock.Setup(r => r.CreateAsync(It.IsAny<User>()))
            .ReturnsAsync((User u) =>
            {
                u.Role = new Role { Id = 1, Name = "Viewer", Description = "Viewer role" };
                return u;
            });

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotEmpty(result.Data!.Token);
        Assert.Equal("john@example.com", result.Data.User.Email);
        Assert.Equal("Viewer", result.Data.User.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsError()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "existing@example.com",
            Password = "Password1",
            ConfirmPassword = "Password1"
        };

        _userRepositoryMock.Setup(r => r.EmailExistsAsync("existing@example.com", null))
            .ReturnsAsync(true);

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("already registered", result.Message);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken()
    {
        // Arrange
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Password1");
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "John Doe",
            Email = "john@example.com",
            PasswordHash = hashedPassword,
            IsActive = true,
            RoleId = 1,
            Role = new Role { Id = 1, Name = "Viewer", Description = "Viewer role" }
        };

        _userRepositoryMock.Setup(r => r.GetByEmailAsync("john@example.com"))
            .ReturnsAsync(user);

        var request = new LoginRequest
        {
            Email = "john@example.com",
            Password = "Password1"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotEmpty(result.Data!.Token);
        Assert.Equal("John Doe", result.Data.User.FullName);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsError()
    {
        // Arrange
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("CorrectPassword1");
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "John Doe",
            Email = "john@example.com",
            PasswordHash = hashedPassword,
            IsActive = true,
            RoleId = 1,
            Role = new Role { Id = 1, Name = "Viewer", Description = "Viewer role" }
        };

        _userRepositoryMock.Setup(r => r.GetByEmailAsync("john@example.com"))
            .ReturnsAsync(user);

        var request = new LoginRequest
        {
            Email = "john@example.com",
            Password = "WrongPassword1"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("Invalid", result.Message);
    }

    [Fact]
    public async Task Login_InactiveUser_ReturnsError()
    {
        // Arrange
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Password1");
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Inactive User",
            Email = "inactive@example.com",
            PasswordHash = hashedPassword,
            IsActive = false,
            RoleId = 1,
            Role = new Role { Id = 1, Name = "Viewer", Description = "Viewer role" }
        };

        _userRepositoryMock.Setup(r => r.GetByEmailAsync("inactive@example.com"))
            .ReturnsAsync(user);

        var request = new LoginRequest
        {
            Email = "inactive@example.com",
            Password = "Password1"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("deactivated", result.Message);
    }

    [Fact]
    public async Task Login_NonExistentUser_ReturnsError()
    {
        // Arrange
        _userRepositoryMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com"))
            .ReturnsAsync((User?)null);

        var request = new LoginRequest
        {
            Email = "nonexistent@example.com",
            Password = "Password1"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("Invalid", result.Message);
    }
}
