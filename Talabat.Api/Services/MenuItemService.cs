using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.DTOs.MenuItems;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;

namespace Talabat.Api.Services;

public class MenuItemService(AppDbContext db, IOwnershipService ownershipService) : IMenuItemService
{
    public async Task<IReadOnlyList<MenuItemDto>> GetByRestaurantAsync(int restaurantId)
    {
        var restaurant = await db.Restaurants
            .AsNoTracking()
            .Where(r => r.RestaurantId == restaurantId)
            .Select(r => new { r.RestaurantId, r.IsActive })
            .FirstOrDefaultAsync();

        if (restaurant is null)
            throw new NotFoundException("Restaurant not found.");

        if (!restaurant.IsActive && !await ownershipService.IsOwnerOrAdminAsync(restaurantId))
            throw new NotFoundException("Restaurant not found.");

        return await db.MenuItems
            .AsNoTracking()
            .Where(m => m.RestaurantId == restaurantId)
            .OrderBy(m => m.MenuItemId)
            .Select(m => new MenuItemDto
            {
                MenuItemId = m.MenuItemId,
                RestaurantId = m.RestaurantId,
                Title = m.Title,
                Description = m.Description,
                Price = m.Price,
                ImageUrl = m.ImageUrl,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();
    }

    public async Task<MenuItemDto> CreateAsync(int restaurantId, CreateMenuItemDto dto)
    {
        var title = dto.Title.Trim();
        if (string.IsNullOrEmpty(title))
            throw new BadRequestException("Title is required.");

        if (dto.Price <= 0)
            throw new BadRequestException("Price must be greater than 0.");

        var exists = await db.Restaurants.AnyAsync(r => r.RestaurantId == restaurantId);
        if (!exists)
            throw new NotFoundException("Restaurant not found.");

        if (!await ownershipService.IsOwnerOrAdminAsync(restaurantId))
            throw new ForbiddenException("You do not have permission to add menu items to this restaurant.");

        var item = new MenuItem
        {
            RestaurantId = restaurantId,
            Title = title,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            Price = dto.Price,
            ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim(),
            IsAvailable = dto.IsAvailable
        };

        db.MenuItems.Add(item);
        await db.SaveChangesAsync();

        return ToDto(item);
    }

    public async Task<MenuItemDto> UpdateAsync(int menuItemId, UpdateMenuItemDto dto)
    {
        var title = dto.Title.Trim();
        if (string.IsNullOrEmpty(title))
            throw new BadRequestException("Title is required.");

        if (dto.Price <= 0)
            throw new BadRequestException("Price must be greater than 0.");

        var item = await db.MenuItems.FirstOrDefaultAsync(m => m.MenuItemId == menuItemId)
            ?? throw new NotFoundException("Menu item not found.");

        if (!await ownershipService.IsOwnerOrAdminAsync(item.RestaurantId))
            throw new ForbiddenException("You do not have permission to edit this menu item.");

        item.Title = title;
        item.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        item.Price = dto.Price;
        item.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim();
        item.IsAvailable = dto.IsAvailable;

        await db.SaveChangesAsync();
        return ToDto(item);
    }

    public async Task<MenuItemDto> UpdateAvailabilityAsync(int menuItemId, UpdateMenuItemAvailabilityDto? dto)
    {
        var item = await db.MenuItems.FirstOrDefaultAsync(m => m.MenuItemId == menuItemId)
            ?? throw new NotFoundException("Menu item not found.");

        if (!await ownershipService.IsOwnerOrAdminAsync(item.RestaurantId))
            throw new ForbiddenException("You do not have permission to update this menu item.");

        item.IsAvailable = dto?.IsAvailable ?? !item.IsAvailable;
        await db.SaveChangesAsync();

        return ToDto(item);
    }

    private static MenuItemDto ToDto(MenuItem m) => new()
    {
        MenuItemId = m.MenuItemId,
        RestaurantId = m.RestaurantId,
        Title = m.Title,
        Description = m.Description,
        Price = m.Price,
        ImageUrl = m.ImageUrl,
        IsAvailable = m.IsAvailable
    };
}
