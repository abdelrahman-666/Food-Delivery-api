using Talabat.Api.Services;

namespace Talabat.Api.Extensions;

public static class OrderFeatureExtensions
{
    public static IServiceCollection AddOrderFeature(this IServiceCollection services)
    {
        // Tell ASP.NET: when someone asks for IOrderService, give them OrderService
        services.AddScoped<IOrderService, OrderService>();
        return services;
    }
}