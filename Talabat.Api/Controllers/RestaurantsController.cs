using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.DTOs.Restaurants;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public class RestaurantsController(IRestaurantService restaurantService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<RestaurantListDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? cuisine,
        [FromQuery] decimal? maxDeliveryFee,
        [FromQuery] double? minRating,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        CacheHeaderHelper.ApplyPublicCatalogCache(Request, Response);
        var result = await restaurantService.GetPublicAsync(search, cuisine, maxDeliveryFee, minRating, page, pageSize);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<RestaurantDetailsDto>> GetById(int id)
    {
        CacheHeaderHelper.ApplyPublicCatalogCache(Request, Response);
        var result = await restaurantService.GetByIdAsync(id);
        return Ok(result);
    }

    [HttpGet("manage")]
    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.RestaurantOwner)}")]
    public async Task<ActionResult<PagedResult<RestaurantListDto>>> GetManaged(
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var result = await restaurantService.GetManagedAsync(page, pageSize);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<RestaurantDetailsDto>> Create(CreateRestaurantDto dto)
    {
        var created = await restaurantService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.RestaurantId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{nameof(UserRole.Admin)},{nameof(UserRole.RestaurantOwner)}")]
    public async Task<ActionResult<RestaurantDetailsDto>> Update(int id, UpdateRestaurantDto dto)
    {
        var updated = await restaurantService.UpdateAsync(id, dto);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<RestaurantDetailsDto>> UpdateStatus(int id, UpdateRestaurantStatusDto dto)
    {
        var updated = await restaurantService.UpdateStatusAsync(id, dto);
        return Ok(updated);
    }
}
