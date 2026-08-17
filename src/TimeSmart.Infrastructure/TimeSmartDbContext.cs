using Microsoft.EntityFrameworkCore;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class TimeSmartDbContext : DbContext
{
    public TimeSmartDbContext(DbContextOptions<TimeSmartDbContext> options) : base(options)
    {
    }

    public DbSet<WorkDay> WorkDays => Set<WorkDay>();
    public DbSet<WeeklySchedule> WeeklySchedules => Set<WeeklySchedule>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<AppPreferences> AppPreferences => Set<AppPreferences>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkDay>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Date).IsRequired();
            entity.HasIndex(w => w.Date).IsUnique();
            entity.Property(w => w.StartTime).IsRequired();
            entity.Property(w => w.EndTime).IsRequired();
            entity.Property(w => w.BreakDuration).IsRequired();
            entity.Property(w => w.Note).HasMaxLength(2000);
        });

        modelBuilder.Entity<WeeklySchedule>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Monday).IsRequired();
            entity.Property(s => s.Tuesday).IsRequired();
            entity.Property(s => s.Wednesday).IsRequired();
            entity.Property(s => s.Thursday).IsRequired();
            entity.Property(s => s.Friday).IsRequired();
            entity.Property(s => s.Saturday).IsRequired();
            entity.Property(s => s.Sunday).IsRequired();
            entity.Ignore(s => s.TotalWeeklyDuration);
            entity.HasData(WeeklySchedule.CreateDefault(WeeklySchedule.SingletonId));
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(p => p.LastName).IsRequired().HasMaxLength(100);
            entity.Property(p => p.PhotoData).HasMaxLength(UserProfile.PhotoMaximumOctets);
            entity.Ignore(p => p.FullName);
            entity.Ignore(p => p.Initials);
            entity.Ignore(p => p.HasPhoto);
            entity.HasData(UserProfile.CreateDefault(UserProfile.SingletonId));
        });

        modelBuilder.Entity<AppPreferences>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Email).IsRequired().HasMaxLength(320);
            entity.Property(p => p.JobTitle).IsRequired().HasMaxLength(120);
            entity.Property(p => p.TimeZoneId).IsRequired().HasMaxLength(120);
            entity.Property(p => p.ExportDirectory).IsRequired().HasMaxLength(500);
            // Les énumérations sont stockées en entier : leur valeur numérique est fixée
            // explicitement dans le domaine, un renommage ne cassera donc pas la base.
            entity.Property(p => p.Theme).IsRequired();
            entity.Property(p => p.Accent).IsRequired();
            entity.Property(p => p.Density).IsRequired();
            entity.Property(p => p.DurationFormat).IsRequired();
            entity.HasData(Domain.AppPreferences.CreateDefault(Domain.AppPreferences.SingletonId));
        });
    }
}
