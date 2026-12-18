using Talabat.Api.DTOs.MenuItems;

namespace Talabat.Api.Services;

public interface IMenuItemService
{
    Task<IReadOnlyList<MenuItemDto>> GetByRestaurantAsync(int restaurantId);
    Task<MenuItemDto> CreateAsync(int restaurantId, CreateMenuItemDto dto);
    Task<MenuItemDto> UpdateAsync(int menuItemId, UpdateMenuItemDto dto);
    Task<MenuItemDto> UpdateAvailabilityAsync(int menuItemId, UpdateMenuItemAvailabilityDto? dto);
}
