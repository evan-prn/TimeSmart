using Microsoft.EntityFrameworkCore;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class TimeSmartDbContext : DbContext
{
    public TimeSmartDbContext(DbContextOptions<TimeSmartDbContext> options) : base(options)
    {
    }

    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TimeEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Description).IsRequired();
            entity.Property(e => e.StartedAt).IsRequired();
        });
    }
}
