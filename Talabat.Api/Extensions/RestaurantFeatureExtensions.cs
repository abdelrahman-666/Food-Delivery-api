using Talabat.Api.Services;

namespace Talabat.Api.Extensions;

public static class RestaurantFeatureExtensions
{
    public static IServiceCollection AddRestaurantFeature(this IServiceCollection services)
    {
        services.AddScoped<IMenuItemService, MenuItemService>();
        return services;
    }
}