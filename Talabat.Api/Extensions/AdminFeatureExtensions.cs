using Talabat.Api.Services;

namespace Talabat.Api.Extensions;

public static class AdminFeatureExtensions
{
    public static IServiceCollection AddAdminFeature(this IServiceCollection services)
    {
        services.AddScoped<IAdminOrderService, AdminOrderService>();

        return services;
    }
}
