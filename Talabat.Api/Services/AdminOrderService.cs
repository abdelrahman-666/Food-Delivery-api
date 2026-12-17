using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Admin;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class AdminOrderService(
    AppDbContext db,
    ICurrentUserService currentUser) : IAdminOrderService
{
    public async Task<PagedResult<AdminOrderResponse>> GetOrdersAsync(
        OrderStatus? status,
        int? restaurantId,
        int? page,
        int? pageSize)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not int userId)
            throw new UnauthorizedException("Invalid authentication token.");

        var query = db.Orders
            .AsNoTracking()
            .AsQueryable();

        if (currentUser.Role == UserRole.RestaurantOwner)
        {
            query = query.Where(o => o.Restaurant.OwnerId == userId);
        }
        else if (currentUser.Role != UserRole.Admin)
        {
            throw new UnauthorizedException("You are not authorized to view admin orders.");
        }

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (restaurantId.HasValue)
            query = query.Where(o => o.RestaurantId == restaurantId.Value);

        var total = await query.CountAsync();

        var (p, size) = PagedResult<AdminOrderResponse>.Normalize(page, pageSize);

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.OrderId)
            .Skip((p - 1) * size)
            .Take(size)
            .Select(o => new AdminOrderResponse
            {
                OrderId = o.OrderId,
                CustomerName = o.Customer.FullName,
                RestaurantName = o.Restaurant.Name,
                TotalPrice = o.TotalPrice,
                Status = o.Status,
                CreatedAt = o.CreatedAt
            })
            .ToListAsync();

        return PagedResult<AdminOrderResponse>.Create(
            orders, total, p, size);
    }
}
