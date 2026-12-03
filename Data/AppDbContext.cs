using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<UserModal> Users => Set<UserModal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserModal>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.HasIndex(u => u.Email)
                .IsUnique();

            entity.Property(u => u.PhoneNumber)
                .HasMaxLength(32);

            entity.Property(u => u.PortfolioName)
                .HasMaxLength(150);

            entity.Property(u => u.AvatarUrl)
                .HasMaxLength(500);

            entity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(512);

            entity.Property(u => u.Role)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(u => u.Status)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.HasQueryFilter(u => !u.IsDeleted);
        });
    }
}
