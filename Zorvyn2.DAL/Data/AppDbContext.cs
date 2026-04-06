using Microsoft.EntityFrameworkCore;
using Zorvyn2.DAL.Entities;

namespace Zorvyn2.DAL.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<FinancialRecord> FinancialRecords { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ============ Role Configuration ============
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Name).HasMaxLength(50).IsRequired();
            entity.HasIndex(r => r.Name).IsUnique();
            entity.Property(r => r.Description).HasMaxLength(255);

            // Seed default roles
            entity.HasData(
                new Role { Id = 1, Name = "Viewer", Description = "Can only view dashboard data and records", CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Role { Id = 2, Name = "Analyst", Description = "Can view records and access detailed analytics", CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Role { Id = 3, Name = "Admin", Description = "Full management access to records and users", CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) }
            );
        });

        // ============ User Configuration ============
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(150).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).HasMaxLength(255).IsRequired();

            entity.HasOne(u => u.Role)
                  .WithMany(r => r.Users)
                  .HasForeignKey(u => u.RoleId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Global query filter for soft delete
            entity.HasQueryFilter(u => !u.IsDeleted);

        });

        // ============ FinancialRecord Configuration ============
        modelBuilder.Entity<FinancialRecord>(entity =>
        {
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Amount).HasPrecision(18, 2).IsRequired();
            entity.Property(f => f.Type).HasMaxLength(20).IsRequired();
            entity.Property(f => f.Category).HasMaxLength(100).IsRequired();
            entity.Property(f => f.Description).HasMaxLength(500);

            entity.HasOne(f => f.CreatedBy)
                  .WithMany(u => u.FinancialRecords)
                  .HasForeignKey(f => f.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Indexes for filtering performance
            entity.HasIndex(f => f.Date);
            entity.HasIndex(f => f.Type);
            entity.HasIndex(f => f.Category);

            // Global query filter for soft delete
            entity.HasQueryFilter(f => !f.IsDeleted);
        });
    }
}
