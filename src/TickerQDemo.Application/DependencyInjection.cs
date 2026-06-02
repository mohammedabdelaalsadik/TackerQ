using Microsoft.Extensions.DependencyInjection;
using TickerQDemo.Application.Orders;

namespace TickerQDemo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IOrderService, OrderService>();
        return services;
    }
}
