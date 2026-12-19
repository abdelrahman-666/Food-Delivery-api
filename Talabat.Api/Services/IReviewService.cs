using Talabat.Api.DTOs.Reviews;
using Talabat.Api.Helpers;

namespace Talabat.Api.Services;

public interface IReviewService
{
    Task<ReviewDto> CreateAsync(int customerId, CreateReviewDto dto);

    Task<PagedResult<ReviewDto>> GetRestaurantReviewsAsync(
        int restaurantId,
        int? page,
        int? pageSize);
}