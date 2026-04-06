using Zorvyn2.BAL.Interfaces;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;
using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Users;
using Zorvyn2.DataContract.Enums;

namespace Zorvyn2.BAL.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<ApiResponse<PaginatedResponse<UserResponse>>> GetAllUsersAsync(int page, int pageSize)
    {
        var (users, totalCount) = await _userRepository.GetAllAsync(page, pageSize);

        var response = new PaginatedResponse<UserResponse>
        {
            Items = users.Select(MapToUserResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return ApiResponse<PaginatedResponse<UserResponse>>.SuccessResponse(response);
    }

    public async Task<ApiResponse<UserResponse>> GetUserByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserResponse>.FailResponse("User not found.");
        }

        return ApiResponse<UserResponse>.SuccessResponse(MapToUserResponse(user));
    }

    public async Task<ApiResponse<UserResponse>> CreateUserAsync(CreateUserRequest request)
    {
        // Check email uniqueness
        if (await _userRepository.EmailExistsAsync(request.Email))
        {
            return ApiResponse<UserResponse>.FailResponse("Email is already registered.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            RoleId = (int)request.Role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createdUser = await _userRepository.CreateAsync(user);
        return ApiResponse<UserResponse>.SuccessResponse(MapToUserResponse(createdUser), "User created successfully.");
    }

    public async Task<ApiResponse<UserResponse>> UpdateUserAsync(Guid id, UpdateUserRequest request)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserResponse>.FailResponse("User not found.");
        }

        // Check email uniqueness (excluding current user)
        if (await _userRepository.EmailExistsAsync(request.Email, id))
        {
            return ApiResponse<UserResponse>.FailResponse("Email is already in use by another user.");
        }

        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim().ToLowerInvariant();

        await _userRepository.UpdateAsync(user);
        return ApiResponse<UserResponse>.SuccessResponse(MapToUserResponse(user), "User updated successfully.");
    }

    public async Task<ApiResponse<UserResponse>> UpdateUserRoleAsync(Guid id, UpdateRoleRequest request)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserResponse>.FailResponse("User not found.");
        }

        user.RoleId = (int)request.Role;
        await _userRepository.UpdateAsync(user);

        // Reload to get updated role name
        user = await _userRepository.GetByIdAsync(id);
        return ApiResponse<UserResponse>.SuccessResponse(MapToUserResponse(user!), "User role updated successfully.");
    }

    public async Task<ApiResponse<UserResponse>> UpdateUserStatusAsync(Guid id, UpdateStatusRequest request)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserResponse>.FailResponse("User not found.");
        }

        user.IsActive = request.IsActive!.Value;
        await _userRepository.UpdateAsync(user);
        return ApiResponse<UserResponse>.SuccessResponse(MapToUserResponse(user),
            request.IsActive.Value ? "User activated successfully." : "User deactivated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteUserAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<bool>.FailResponse("User not found.");
        }

        // Soft delete
        user.IsDeleted = true;
        user.IsActive = false;
        await _userRepository.UpdateAsync(user);

        return ApiResponse<bool>.SuccessResponse(true, "User deleted successfully.");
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
