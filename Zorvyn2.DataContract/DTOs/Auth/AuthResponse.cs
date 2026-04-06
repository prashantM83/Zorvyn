using Zorvyn2.DataContract.DTOs.Users;

namespace Zorvyn2.DataContract.DTOs.Auth;

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserResponse User { get; set; } = null!;
}
