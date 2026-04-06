using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Users;

namespace Zorvyn2.BAL.Interfaces;

public interface IUserService
{
    Task<ApiResponse<PaginatedResponse<UserResponse>>> GetAllUsersAsync(int page, int pageSize);
    Task<ApiResponse<UserResponse>> GetUserByIdAsync(Guid id);
    Task<ApiResponse<UserResponse>> CreateUserAsync(CreateUserRequest request);
    Task<ApiResponse<UserResponse>> UpdateUserAsync(Guid id, UpdateUserRequest request);
    Task<ApiResponse<UserResponse>> UpdateUserRoleAsync(Guid id, UpdateRoleRequest request);
    Task<ApiResponse<UserResponse>> UpdateUserStatusAsync(Guid id, UpdateStatusRequest request);
    Task<ApiResponse<bool>> DeleteUserAsync(Guid id);
}
