using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Admin;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class AdminOrderService(
    AppDbContext db,
    ICurrentUserService currentUser,
    IOwnershipService ownership) : IAdminOrderService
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

    public async Task<AdminOrderResponse> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusRequest request)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
            throw new UnauthorizedException("Invalid authentication token.");

        if (currentUser.Role is not (UserRole.Admin or UserRole.RestaurantOwner))
            throw new ForbiddenException("You are not authorized to update orders.");

        if (!request.Status.HasValue)
            throw new BadRequestException("A new order status is required.");

        var order = await db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Restaurant)
            .FirstOrDefaultAsync(o => o.OrderId == orderId);

        if (order is null)
            throw new NotFoundException("Order not found.");

        if (!await ownership.IsOwnerOrAdminAsync(order.RestaurantId))
            throw new ForbiddenException("You are not authorized to update this order.");

        if (request.Status.Value == OrderStatus.Cancelled)
            throw new BadRequestException("Admins and owners cannot cancel orders.");

        if (!OrderStatusTransitions.CanTransition(
            order.Status,
            request.Status.Value,
            currentUser.Role))
        {
            throw new BadRequestException("Invalid order status transition.");
        }

        order.Status = request.Status.Value;

        await db.SaveChangesAsync();

        return new AdminOrderResponse
        {
            OrderId = order.OrderId,
            CustomerName = order.Customer.FullName,
            RestaurantName = order.Restaurant.Name,
            TotalPrice = order.TotalPrice,
            Status = order.Status,
            CreatedAt = order.CreatedAt
        };
    }
}
