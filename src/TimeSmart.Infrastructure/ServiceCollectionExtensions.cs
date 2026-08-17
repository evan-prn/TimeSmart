using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TimeSmart.Application;

namespace TimeSmart.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTimeSmartInfrastructure(this IServiceCollection services, string sqliteConnectionString)
    {
        services.AddDbContext<TimeSmartDbContext>(options => options.UseSqlite(sqliteConnectionString));
        services.AddScoped<IWorkDayRepository, WorkDayRepository>();
        services.AddScoped<IWeeklyScheduleRepository, WeeklyScheduleRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IAppPreferencesRepository, AppPreferencesRepository>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<WorkDayService>();
        services.AddScoped<WorkScheduleService>();
        services.AddScoped<WorkSummaryService>();
        services.AddScoped<UserProfileService>();
        services.AddScoped<AppPreferencesService>();
        services.AddScoped<WorkDayExportService>();
        services.AddScoped<SearchService>();
        services.AddScoped<WorkStatisticsService>();
        services.AddScoped<AlertService>();
        return services;
    }
}
