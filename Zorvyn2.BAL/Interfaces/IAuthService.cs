using Zorvyn2.DataContract.Common;
using Zorvyn2.DataContract.DTOs.Auth;

namespace Zorvyn2.BAL.Interfaces;

public interface IAuthService
{
    Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request);
    Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
}
