using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.DTOs.Restaurants;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class RestaurantService(
    AppDbContext db,
    ICurrentUserService currentUser,
    IOwnershipService ownershipService) : IRestaurantService
{
    public async Task<PagedResult<RestaurantListDto>> GetPublicAsync(
        string? search,
        string? cuisine,
        decimal? maxDeliveryFee,
        double? minRating,
        int? page,
        int? pageSize)
    {
        var (p, size) = PagedResult<RestaurantListDto>.Normalize(page, pageSize);

        var query = db.Restaurants
            .AsNoTracking()
            .Where(r => r.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                EF.Functions.ILike(r.Name, $"%{term}%") ||
                EF.Functions.ILike(r.CuisineCategory, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(cuisine))
        {
            var cuisineFilter = cuisine.Trim();
            query = query.Where(r => EF.Functions.ILike(r.CuisineCategory, cuisineFilter));
        }

        if (maxDeliveryFee.HasValue)
        {
            query = query.Where(r => r.DeliveryFee <= maxDeliveryFee.Value);
        }

        var projected = ProjectToListDto(query);

        if (minRating.HasValue)
        {
            projected = projected.Where(r => r.AverageRating >= minRating.Value);
        }

        var total = await projected.CountAsync();
        var items = await projected
            .OrderBy(r => r.RestaurantId)
            .Skip((p - 1) * size)
            .Take(size)
            .ToListAsync();

        return PagedResult<RestaurantListDto>.Create(items, total, p, size);
    }

    public async Task<RestaurantDetailsDto> GetByIdAsync(int id)
    {
        var restaurant = await ProjectToDetailsDto(
                db.Restaurants.AsNoTracking().Where(r => r.RestaurantId == id))
            .FirstOrDefaultAsync();

        if (restaurant is null)
            throw new NotFoundException("Restaurant not found.");

        if (!restaurant.IsActive && !await ownershipService.IsOwnerOrAdminAsync(id))
            throw new NotFoundException("Restaurant not found.");

        return restaurant;
    }

    public async Task<PagedResult<RestaurantListDto>> GetManagedAsync(int? page, int? pageSize)
    {
        var (p, size) = PagedResult<RestaurantListDto>.Normalize(page, pageSize);

        IQueryable<Restaurant> query = db.Restaurants.AsNoTracking();

        if (currentUser.Role == UserRole.Admin)
        {
            // Admin sees all restaurants including inactive ones.
        }
        else if (currentUser.Role == UserRole.RestaurantOwner && currentUser.UserId is int ownerId)
        {
            query = query.Where(r => r.OwnerId == ownerId);
        }
        else
        {
            throw new ForbiddenException("Only admins or restaurant owners can access managed restaurants.");
        }

        var projected = ProjectToListDto(query);
        var total = await projected.CountAsync();
        var items = await projected
            .OrderBy(r => r.RestaurantId)
            .Skip((p - 1) * size)
            .Take(size)
            .ToListAsync();

        return PagedResult<RestaurantListDto>.Create(items, total, p, size);
    }

    public async Task<RestaurantDetailsDto> CreateAsync(CreateRestaurantDto dto)
    {
        var name = dto.Name.Trim();
        var cuisine = dto.CuisineCategory.Trim();

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(cuisine))
            throw new BadRequestException("Name and CuisineCategory are required.");

        var owner = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == dto.OwnerId);

        if (owner is null || owner.Role != UserRole.RestaurantOwner)
            throw new BadRequestException("OwnerId must reference an existing RestaurantOwner user.");

        var restaurant = new Restaurant
        {
            OwnerId = dto.OwnerId,
            Name = name,
            CuisineCategory = cuisine,
            DeliveryFee = dto.DeliveryFee,
            EstimatedDeliveryMinutes = dto.EstimatedDeliveryMinutes,
            IsActive = true
        };

        db.Restaurants.Add(restaurant);
        await db.SaveChangesAsync();

        return new RestaurantDetailsDto
        {
            RestaurantId = restaurant.RestaurantId,
            OwnerId = restaurant.OwnerId,
            OwnerName = owner.FullName,
            Name = restaurant.Name,
            CuisineCategory = restaurant.CuisineCategory,
            DeliveryFee = restaurant.DeliveryFee,
            EstimatedDeliveryMinutes = restaurant.EstimatedDeliveryMinutes,
            IsActive = restaurant.IsActive,
            AverageRating = 0.0,
            ReviewCount = 0
        };
    }

    public async Task<RestaurantDetailsDto> UpdateAsync(int id, UpdateRestaurantDto dto)
    {
        var name = dto.Name.Trim();
        var cuisine = dto.CuisineCategory.Trim();

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(cuisine))
            throw new BadRequestException("Name and CuisineCategory are required.");

        var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.RestaurantId == id)
            ?? throw new NotFoundException("Restaurant not found.");

        if (!await ownershipService.IsOwnerOrAdminAsync(id))
            throw new ForbiddenException("You do not have permission to edit this restaurant.");

        restaurant.Name = name;
        restaurant.CuisineCategory = cuisine;
        restaurant.DeliveryFee = dto.DeliveryFee;
        restaurant.EstimatedDeliveryMinutes = dto.EstimatedDeliveryMinutes;

        await db.SaveChangesAsync();

        return await ProjectToDetailsDto(
                db.Restaurants.AsNoTracking().Where(r => r.RestaurantId == id))
            .FirstAsync();
    }

    public async Task<RestaurantDetailsDto> UpdateStatusAsync(int id, UpdateRestaurantStatusDto dto)
    {
        var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.RestaurantId == id)
            ?? throw new NotFoundException("Restaurant not found.");

        restaurant.IsActive = dto.IsActive!.Value;
        await db.SaveChangesAsync();

        return await ProjectToDetailsDto(
                db.Restaurants.AsNoTracking().Where(r => r.RestaurantId == id))
            .FirstAsync();
    }

    private static IQueryable<RestaurantListDto> ProjectToListDto(IQueryable<Restaurant> query) =>
        query.Select(r => new RestaurantListDto
        {
            RestaurantId = r.RestaurantId,
            OwnerId = r.OwnerId,
            Name = r.Name,
            CuisineCategory = r.CuisineCategory,
            DeliveryFee = r.DeliveryFee,
            EstimatedDeliveryMinutes = r.EstimatedDeliveryMinutes,
            IsActive = r.IsActive,
            AverageRating = r.Reviews.Select(rv => (double?)rv.Rating).Average() ?? 0.0,
            ReviewCount = r.Reviews.Count()
        });

    private static IQueryable<RestaurantDetailsDto> ProjectToDetailsDto(IQueryable<Restaurant> query) =>
        query.Select(r => new RestaurantDetailsDto
        {
            RestaurantId = r.RestaurantId,
            OwnerId = r.OwnerId,
            OwnerName = r.Owner.FullName,
            Name = r.Name,
            CuisineCategory = r.CuisineCategory,
            DeliveryFee = r.DeliveryFee,
            EstimatedDeliveryMinutes = r.EstimatedDeliveryMinutes,
            IsActive = r.IsActive,
            AverageRating = r.Reviews.Select(rv => (double?)rv.Rating).Average() ?? 0.0,
            ReviewCount = r.Reviews.Count()
        });
}
