using Microsoft.EntityFrameworkCore;
using BitmaskAuth.Models;

namespace BitmaskAuth.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User>       Users       => Set<User>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Role>       Roles       => Set<Role>();
    public DbSet<UserRole>   UserRoles   => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Unique indexes
        builder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        builder.Entity<Permission>().HasIndex(p => p.Name).IsUnique();
        builder.Entity<Permission>().HasIndex(p => p.BitPosition).IsUnique();
        builder.Entity<Role>().HasIndex(r => r.Name).IsUnique();

        // UserRole composite PK
        builder.Entity<UserRole>().HasKey(ur => new { ur.UserId, ur.RoleId });
        builder.Entity<UserRole>()
            .HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId);
        builder.Entity<UserRole>()
            .HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId);

        // PermissionMask stored as nvarchar(max) to support unlimited bits
        builder.Entity<Role>()
            .Property(r => r.PermissionMask)
            .HasColumnType("nvarchar(max)")
            .HasDefaultValue("0");
    }
}
