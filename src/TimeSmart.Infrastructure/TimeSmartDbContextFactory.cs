using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TimeSmart.Infrastructure;

// Nécessaire pour "dotnet ef" : il n'y a pas de Program.Main à découvrir, la chaîne de
// connexion est normalement construite dans App.OnStartup (TimeSmart.Desktop).
public sealed class TimeSmartDbContextFactory : IDesignTimeDbContextFactory<TimeSmartDbContext>
{
    public TimeSmartDbContext CreateDbContext(string[] args)
    {
        var appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TimeSmart");
        Directory.CreateDirectory(appDataFolder);

        var optionsBuilder = new DbContextOptionsBuilder<TimeSmartDbContext>();
        optionsBuilder.UseSqlite($"Data Source={Path.Combine(appDataFolder, "timesmart.db")}");

        return new TimeSmartDbContext(optionsBuilder.Options);
    }
}
