using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Modules.Property;
using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<UserModal> Users => Set<UserModal>();
    public DbSet<PropertyModel> Properties => Set<PropertyModel>();
    public DbSet<PropertyUnitModel> PropertyUnits => Set<PropertyUnitModel>();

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

        modelBuilder.Entity<PropertyModel>(entity =>
        {
            entity.ToTable("properties");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(p => p.Address)
                .IsRequired()
                .HasMaxLength(250);

            entity.Property(p => p.CityStateZip)
                .IsRequired()
                .HasMaxLength(120);

            entity.Property(p => p.Type)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(p => p.Status)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(p => p.Notes)
                .HasMaxLength(2000);

            entity.HasOne(p => p.Owner)
                .WithMany()
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasQueryFilter(p => !p.IsDeleted);
        });

        modelBuilder.Entity<PropertyUnitModel>(entity =>
        {
            entity.ToTable("property_units");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.UnitNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(u => u.MonthlyRent)
                .HasPrecision(12, 2);

            entity.Property(u => u.Status)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.HasIndex(u => new { u.PropertyId, u.UnitNumber })
                .IsUnique();

            entity.HasOne(u => u.Property)
                .WithMany(p => p.Units)
                .HasForeignKey(u => u.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(u => !u.IsDeleted);
        });
    }
}
