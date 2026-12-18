using Talabat.Api.Services;

namespace Talabat.Api.Extensions;

public static class ReviewsFeatureExtensions
{
    public static IServiceCollection AddReviewsFeature(this IServiceCollection services)
    {
        services.AddScoped<IReviewService, ReviewService>();
        return services;
    }
}