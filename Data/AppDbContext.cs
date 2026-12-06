using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Modules.Auth;
using NarrpratyApi.Modules.Finance;
using NarrpratyApi.Modules.Maintenance;
using NarrpratyApi.Modules.Notifications;
using NarrpratyApi.Modules.Property;
using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<UserModal> Users => Set<UserModal>();
    public DbSet<PropertyModel> Properties => Set<PropertyModel>();
    public DbSet<PropertyUnitModel> PropertyUnits => Set<PropertyUnitModel>();
    public DbSet<UserSessionModel> UserSessions => Set<UserSessionModel>();
    public DbSet<PasswordResetTokenModel> PasswordResetTokens => Set<PasswordResetTokenModel>();
    public DbSet<MfaChallengeModel> MfaChallenges => Set<MfaChallengeModel>();
    public DbSet<MfaRecoveryCodeModel> MfaRecoveryCodes => Set<MfaRecoveryCodeModel>();
    public DbSet<RentPaymentModel> RentPayments => Set<RentPaymentModel>();
    public DbSet<ExpenseModel> Expenses => Set<ExpenseModel>();
    public DbSet<NotificationModel> Notifications => Set<NotificationModel>();
    public DbSet<NotificationPreferenceModel> NotificationPreferences => Set<NotificationPreferenceModel>();
    public DbSet<MaintenanceTicketModel> MaintenanceTickets => Set<MaintenanceTicketModel>();
    public DbSet<MaintenanceCommentModel> MaintenanceComments => Set<MaintenanceCommentModel>();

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

        modelBuilder.Entity<UserSessionModel>(entity =>
        {
            entity.ToTable("user_sessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.SessionTokenHash).IsRequired().HasMaxLength(256);
            entity.Property(s => s.RefreshTokenHash).IsRequired().HasMaxLength(256);
            entity.Property(s => s.DeviceName).HasMaxLength(150);
            entity.Property(s => s.IpAddress).HasMaxLength(64);
            entity.Property(s => s.UserAgent).HasMaxLength(500);
            entity.Property(s => s.RevokedReason).HasMaxLength(200);
            entity.HasIndex(s => s.SessionTokenHash).IsUnique();
            entity.HasIndex(s => s.RefreshTokenHash).IsUnique();
            entity.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PasswordResetTokenModel>(entity =>
        {
            entity.ToTable("password_reset_tokens");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.TokenHash).IsRequired().HasMaxLength(256);
            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MfaChallengeModel>(entity =>
        {
            entity.ToTable("mfa_challenges");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.ChallengeTokenHash).IsRequired().HasMaxLength(256);
            entity.Property(c => c.IpAddress).HasMaxLength(64);
            entity.Property(c => c.UserAgent).HasMaxLength(500);
            entity.HasIndex(c => c.ChallengeTokenHash).IsUnique();
            entity.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MfaRecoveryCodeModel>(entity =>
        {
            entity.ToTable("mfa_recovery_codes");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.CodeHash).IsRequired().HasMaxLength(256);
            entity.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RentPaymentModel>(entity =>
        {
            entity.ToTable("rent_payments");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Amount).HasPrecision(12, 2);
            entity.Property(p => p.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(p => p.PaymentMethod).HasConversion<string>().HasMaxLength(50);
            entity.Property(p => p.PeriodLabel).IsRequired().HasMaxLength(100);
            entity.Property(p => p.ReferenceNumber).HasMaxLength(120);
            entity.Property(p => p.Notes).HasMaxLength(1000);
            entity.HasOne(p => p.Property).WithMany().HasForeignKey(p => p.PropertyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Unit).WithMany().HasForeignKey(p => p.UnitId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(p => !p.IsDeleted);
        });

        modelBuilder.Entity<ExpenseModel>(entity =>
        {
            entity.ToTable("expenses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.Amount).HasPrecision(12, 2);
            entity.Property(e => e.VendorName).HasMaxLength(150);
            entity.Property(e => e.ReceiptUrl).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.HasOne(e => e.Property).WithMany().HasForeignKey(e => e.PropertyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Unit).WithMany().HasForeignKey(e => e.UnitId).OnDelete(DeleteBehavior.SetNull);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<NotificationModel>(entity =>
        {
            entity.ToTable("notifications");
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).IsRequired().HasMaxLength(160);
            entity.Property(n => n.Message).IsRequired().HasMaxLength(1000);
            entity.Property(n => n.Category).HasConversion<string>().HasMaxLength(50);
            entity.Property(n => n.Severity).HasConversion<string>().HasMaxLength(50);
            entity.Property(n => n.TargetSection).HasMaxLength(80);
            entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
            entity.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(n => !n.IsDeleted);
        });

        modelBuilder.Entity<NotificationPreferenceModel>(entity =>
        {
            entity.ToTable("notification_preferences");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.UserId).IsUnique();
            entity.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MaintenanceTicketModel>(entity =>
        {
            entity.ToTable("maintenance_tickets");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Description).IsRequired().HasMaxLength(2000);
            entity.Property(t => t.Category).HasConversion<string>().HasMaxLength(50);
            entity.Property(t => t.Priority).HasConversion<string>().HasMaxLength(50);
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(t => t.EstimatedCost).HasPrecision(12, 2);
            entity.Property(t => t.ActualCost).HasPrecision(12, 2);
            entity.Property(t => t.ResolutionNotes).HasMaxLength(2000);
            entity.HasOne(t => t.Property).WithMany().HasForeignKey(t => t.PropertyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.Unit).WithMany().HasForeignKey(t => t.UnitId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(t => t.AssignedToUser).WithMany().HasForeignKey(t => t.AssignedToUserId).OnDelete(DeleteBehavior.SetNull);
            entity.HasQueryFilter(t => !t.IsDeleted);
        });

        modelBuilder.Entity<MaintenanceCommentModel>(entity =>
        {
            entity.ToTable("maintenance_comments");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.AuthorName).IsRequired().HasMaxLength(150);
            entity.Property(c => c.Comment).IsRequired().HasMaxLength(2000);
            entity.HasOne(c => c.Ticket).WithMany(t => t.Comments).HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.AuthorUser).WithMany().HasForeignKey(c => c.AuthorUserId).OnDelete(DeleteBehavior.SetNull);
            entity.HasQueryFilter(c => !c.Ticket.IsDeleted);
        });
    }
}
