using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Admin;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class StatsService(
    AppDbContext context,
    ICurrentUserService currentUser) : IStatsService
{
    public async Task<RevenueStatsResponse> GetRevenueStatsAsync()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
            throw new UnauthorizedException("User is not authenticated.");

        var userId = currentUser.UserId.Value;

        var ordersQuery = context.Orders
            .AsNoTracking()
            .AsQueryable();

        if (currentUser.Role == UserRole.RestaurantOwner)
        {
            ordersQuery = ordersQuery
                .Where(o => o.Restaurant.OwnerId == userId);
        }
        else if (currentUser.Role != UserRole.Admin)
        {
            throw new ForbiddenException(
                "You are not authorized to view revenue statistics.");
        }

        var deliveredOrders = ordersQuery
            .Where(o => o.Status == OrderStatus.Delivered);

        var totalRevenue = await deliveredOrders
            .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m;

        var ordersByStatus = await ordersQuery
            .GroupBy(o => o.Status)
            .Select(g => new OrderStatusCountDto
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        var revenuePerRestaurant = await ordersQuery
            .GroupBy(o => new { o.RestaurantId, o.Restaurant.Name })
            .Select(g => new RestaurantRevenueDto
            {
                RestaurantId = g.Key.RestaurantId,
                RestaurantName = g.Key.Name,
                Revenue = g
                    .Where(o => o.Status == OrderStatus.Delivered)
                    .Sum(o => (decimal?)o.TotalPrice) ?? 0m
            })
            .OrderBy(r => r.RestaurantName)
            .ToListAsync();

        return new RevenueStatsResponse
        {
            TotalRevenue = totalRevenue,
            OrdersByStatus = ordersByStatus,
            RevenuePerRestaurant = revenuePerRestaurant
        };
    }
}
