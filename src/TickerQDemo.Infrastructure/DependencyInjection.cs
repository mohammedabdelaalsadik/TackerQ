using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TickerQ.DependencyInjection;
using TickerQ.EntityFrameworkCore.Customizer;
using TickerQ.EntityFrameworkCore.DependencyInjection;
using TickerQDemo.Application.Abstractions;
using TickerQDemo.Infrastructure.Jobs;
using TickerQDemo.Infrastructure.Persistence;

namespace TickerQDemo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IOrderJobScheduler, OrderJobScheduler>();
        services.AddScoped<IJobStatusService, JobStatusService>();
        services.AddScoped<OrderJobs>();
        services.AddScoped<MaintenanceJobs>();

        services.AddTickerQ(options =>
        {
            options.AddTickerQDiscovery([typeof(OrderJobs).Assembly]);

            options.ConfigureScheduler(scheduler =>
            {
                scheduler.MaxConcurrency = 4;
                scheduler.NodeIdentifier = Environment.MachineName;
                scheduler.MinPollingInterval = TimeSpan.FromSeconds(1);
            });

            options.AddOperationalStore(ef =>
            {
                ef.UseApplicationDbContext<ApplicationDbContext>(ConfigurationType.UseModelCustomizer);
                ef.SetSchema("ticker");
            });
        });

        return services;
    }
}
