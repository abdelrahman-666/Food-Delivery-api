using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.DTOs.MenuItems;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
public class MenuItemsController(IMenuItemService menuItemService) : ControllerBase
{
    [HttpGet("api/restaurants/{id:int}/menu-items")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<MenuItemDto>>> GetByRestaurant(int id)
    {
        CacheHeaderHelper.ApplyPublicCatalogCache(Request, Response);
        var items = await menuItemService.GetByRestaurantAsync(id);
        return Ok(items);
    }

    [HttpPost("api/restaurants/{id:int}/menu-items")]
    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.RestaurantOwner)}")]
    public async Task<ActionResult<MenuItemDto>> Create(int id, CreateMenuItemDto dto)
    {
        var created = await menuItemService.CreateAsync(id, dto);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("api/menu-items/{id:int}")]
    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.RestaurantOwner)}")]
    public async Task<ActionResult<MenuItemDto>> Update(int id, UpdateMenuItemDto dto)
    {
        var updated = await menuItemService.UpdateAsync(id, dto);
        return Ok(updated);
    }

    [HttpPatch("api/menu-items/{id:int}/availability")]
    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.RestaurantOwner)}")]
    public async Task<ActionResult<MenuItemDto>> UpdateAvailability(
        int id,
        [FromBody] UpdateMenuItemAvailabilityDto? dto = null)
    {
        var updated = await menuItemService.UpdateAvailabilityAsync(id, dto);
        return Ok(updated);
    }
}
