using Talabat.Api.DTOs.Restaurants;
using Talabat.Api.Helpers;

namespace Talabat.Api.Services;

public interface IRestaurantService
{
    Task<PagedResult<RestaurantListDto>> GetPublicAsync(
        string? search,
        string? cuisine,
        decimal? maxDeliveryFee,
        double? minRating,
        int? page,
        int? pageSize);

    Task<RestaurantDetailsDto> GetByIdAsync(int id);

    Task<PagedResult<RestaurantListDto>> GetManagedAsync(int? page, int? pageSize);

    Task<RestaurantDetailsDto> CreateAsync(CreateRestaurantDto dto);

    Task<RestaurantDetailsDto> UpdateAsync(int id, UpdateRestaurantDto dto);

    Task<RestaurantDetailsDto> UpdateStatusAsync(int id, UpdateRestaurantStatusDto dto);
}
