using Zorvyn2.DAL.Entities;

namespace Zorvyn2.DAL.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<(List<User> Users, int TotalCount)> GetAllAsync(int page, int pageSize);
    Task<User> CreateAsync(User user);
    Task UpdateAsync(User user);
    Task<bool> EmailExistsAsync(string email, Guid? excludeId = null);
}
