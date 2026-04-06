using Microsoft.EntityFrameworkCore;
using Zorvyn2.DAL.Data;
using Zorvyn2.DAL.Entities;
using Zorvyn2.DAL.Repositories.Interfaces;

namespace Zorvyn2.DAL.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);
    }

    public async Task<(List<User> Users, int TotalCount)> GetAllAsync(int page, int pageSize)
    {
        var query = _context.Users.Include(u => u.Role).AsQueryable();
        var totalCount = await query.CountAsync();
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (users, totalCount);
    }

    public async Task<User> CreateAsync(User user)
    {
        user.Email = user.Email.Trim().ToLowerInvariant();

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        
        // Reload with Role included
        await _context.Entry(user).Reference(u => u.Role).LoadAsync();
        return user;
    }

    public async Task UpdateAsync(User user)
    {
        user.Email = user.Email.Trim().ToLowerInvariant();
        user.UpdatedAt = DateTime.UtcNow;
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> EmailExistsAsync(string email, Guid? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        var query = _context.Users.Where(u => u.Email == normalizedEmail);
        if (excludeId.HasValue)
        {
            query = query.Where(u => u.Id != excludeId.Value);
        }
        return await query.AnyAsync();
    }
}
