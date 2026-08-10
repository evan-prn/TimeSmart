using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimeSmart.Application;

namespace TimeSmart.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTimeSmartInfrastructure(this IServiceCollection services, string sqliteConnectionString)
    {
        services.AddDbContext<TimeSmartDbContext>(options => options.UseSqlite(sqliteConnectionString));
        services.AddScoped<ITimeEntryRepository, TimeEntryRepository>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<TimeTrackingService>();
        return services;
    }
}
