using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Zorvyn2.BAL.Interfaces;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Auth;
using Zorvyn2.DataContract.DTOs.Users;

namespace Zorvyn2.BAL.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public AuthService(IUserRepository userRepository, IConfiguration configuration)
    {
        _userRepository = userRepository;
        _configuration = configuration;
    }

    public async Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        // Check if email already exists
        if (await _userRepository.EmailExistsAsync(request.Email))
        {
            return ApiResponse<AuthResponse>.FailResponse("Email is already registered.");
        }

        // Create user with Viewer role (default)
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            RoleId = 1, // Viewer
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createdUser = await _userRepository.CreateAsync(user);

        // Generate JWT token
        var token = GenerateJwtToken(createdUser);
        var expiresAt = DateTime.UtcNow.AddHours(
            double.Parse(_configuration["JwtSettings:ExpiryInHours"] ?? "24"));

        return ApiResponse<AuthResponse>.SuccessResponse(new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapToUserResponse(createdUser)
        }, "Registration successful.");
    }

    public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request)
    {
        // Find user by email
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user == null)
        {
            return ApiResponse<AuthResponse>.FailResponse("Invalid email or password.");
        }

        // Check if user is active
        if (!user.IsActive)
        {
            return ApiResponse<AuthResponse>.FailResponse("Your account has been deactivated. Please contact an administrator.");
        }

        // Verify password
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return ApiResponse<AuthResponse>.FailResponse("Invalid email or password.");
        }

        // Generate JWT token
        var token = GenerateJwtToken(user);
        var expiresAt = DateTime.UtcNow.AddHours(
            double.Parse(_configuration["JwtSettings:ExpiryInHours"] ?? "24"));

        return ApiResponse<AuthResponse>.SuccessResponse(new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapToUserResponse(user)
        }, "Login successful.");
    }

    private string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["JwtSettings:SecretKey"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.Name)
        };

        var expiryHours = double.Parse(_configuration["JwtSettings:ExpiryInHours"] ?? "24");

        var token = new JwtSecurityToken(
            issuer: _configuration["JwtSettings:Issuer"],
            audience: _configuration["JwtSettings:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(expiryHours),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static UserResponse MapToUserResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.Name,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
