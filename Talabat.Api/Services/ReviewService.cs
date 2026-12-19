using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.DTOs.Reviews;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;
namespace Talabat.Api.Services;

public class ReviewService(
    AppDbContext db,
    IOwnershipService ownership) : IReviewService
{
    public async Task<ReviewDto> CreateAsync(int customerId, CreateReviewDto dto)
    {
        if (dto.Rating < 1 || dto.Rating > 5)
            throw new BadRequestException("Rating must be between 1 and 5.");

        var order = await db.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.OrderId == dto.OrderId);

        if (order == null)
            throw new NotFoundException("Order not found.");

        if (order.CustomerId != customerId)
            throw new ForbiddenException("You can only review your own orders.");

        if (order.Status != OrderStatus.Delivered)
            throw new BadRequestException("You can only review delivered orders.");

        if (await db.Reviews.AnyAsync(r => r.OrderId == order.OrderId))
            throw new BadRequestException("This order has already been reviewed.");

        var review = new Review
        {
            OrderId = order.OrderId,
            CustomerId = customerId,
            RestaurantId = order.RestaurantId,
            Rating = dto.Rating,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim()
        };

        db.Reviews.Add(review);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new BadRequestException("This order has already been reviewed.");
        }

        return new ReviewDto
        {
            ReviewId = review.ReviewId,
            OrderId = review.OrderId,
            CustomerId = review.CustomerId,
            CustomerName = order.Customer.FullName,
            RestaurantId = review.RestaurantId,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }

    public async Task<PagedResult<ReviewDto>> GetRestaurantReviewsAsync(
        int restaurantId,
        int? page,
        int? pageSize)
    {
        var restaurant = await db.Restaurants
            .FirstOrDefaultAsync(r => r.RestaurantId == restaurantId);

        if (restaurant == null)
            throw new NotFoundException("Restaurant not found.");

        if (!restaurant.IsActive &&
            !await ownership.IsOwnerOrAdminAsync(restaurantId))
        {
            throw new NotFoundException("Restaurant not found.");
        }

        var (normalizedPage, normalizedPageSize) =
            PagedResult<ReviewDto>.Normalize(page, pageSize);

        var query = db.Reviews
            .Where(r => r.RestaurantId == restaurantId);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.ReviewId)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(r => new ReviewDto
            {
                ReviewId = r.ReviewId,
                OrderId = r.OrderId,
                CustomerId = r.CustomerId,
                CustomerName = r.Customer.FullName,
                RestaurantId = r.RestaurantId,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return PagedResult<ReviewDto>.Create(
            items,
            totalCount,
            normalizedPage,
            normalizedPageSize);
    }
}
