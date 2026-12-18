using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.DTOs.Orders;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class OrderService : IOrderService
{
    private readonly AppDbContext _db;

    public OrderService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<OrderDto> CreateAsync(int customerId, CreateOrderDto dto)
    {
        // 1) Basic validation of the request
        if (string.IsNullOrWhiteSpace(dto.DeliveryAddress))
            throw new BadRequestException("Delivery address is required.");

        if (dto.Items == null || dto.Items.Count == 0)
            throw new BadRequestException("The order must contain at least one item.");

        // Check every line BEFORE summing, so huge numbers can never overflow
        if (dto.Items.Any(i => i.Quantity < 1 || i.Quantity > 50))
            throw new BadRequestException("Quantity must be between 1 and 50.");

        // Everything below happens in one transaction: all saved or nothing saved
        using var transaction = await _db.Database.BeginTransactionAsync();

        // 2) The restaurant must exist and be active
        var restaurant = await _db.Restaurants
            .FirstOrDefaultAsync(r => r.RestaurantId == dto.RestaurantId);

        if (restaurant == null)
            throw new NotFoundException("Restaurant not found.");

        if (!restaurant.IsActive)
            throw new BadRequestException("This restaurant is not active.");

        // 3) Merge duplicate menu items by summing their quantities
        var lines = dto.Items
            .GroupBy(i => i.MenuItemId)
            .Select(g => new { MenuItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        // 4) Load the real menu items (and real prices) from the database
        var ids = lines.Select(l => l.MenuItemId).ToList();
        var menuItems = await _db.MenuItems
            .Where(m => ids.Contains(m.MenuItemId))
            .ToDictionaryAsync(m => m.MenuItemId);

        // 5) Build the order items and calculate the total
        var order = new Order
        {
            CustomerId = customerId,
            RestaurantId = restaurant.RestaurantId,
            DeliveryAddress = dto.DeliveryAddress.Trim(),
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        decimal itemsTotal = 0;

        foreach (var line in lines)
        {
            if (!menuItems.TryGetValue(line.MenuItemId, out var menuItem)
                || menuItem.RestaurantId != restaurant.RestaurantId)
                throw new BadRequestException($"Menu item {line.MenuItemId} does not belong to this restaurant.");

            if (!menuItem.IsAvailable)
                throw new BadRequestException($"'{menuItem.Title}' is not available right now.");

            // After merging duplicates the total quantity can still be more than 50
            if (line.Quantity > 50)
                throw new BadRequestException($"Quantity of '{menuItem.Title}' cannot be more than 50.");

            order.Items.Add(new OrderItem
            {
                MenuItemId = menuItem.MenuItemId,
                Quantity = line.Quantity,
                UnitPrice = menuItem.Price // price snapshot from the DB
            });

            itemsTotal += menuItem.Price * line.Quantity;
        }

        order.TotalPrice = itemsTotal + restaurant.DeliveryFee;

        // 6) Save and commit
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        // 7) Build the response
        return new OrderDto
        {
            OrderId = order.OrderId,
            CustomerId = order.CustomerId,
            RestaurantId = restaurant.RestaurantId,
            RestaurantName = restaurant.Name,
            TotalPrice = order.TotalPrice,
            DeliveryAddress = order.DeliveryAddress,
            Status = order.Status,
            CreatedAt = order.CreatedAt,
            HasReview = false, // a brand new order has no review yet
            Items = order.Items.Select(i => new OrderItemDto
            {
                MenuItemId = i.MenuItemId,
                MenuItemTitle = menuItems[i.MenuItemId].Title,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };
    }

    public async Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(
        int customerId, OrderStatus? status, int? page, int? pageSize)
    {
        // Make sure page >= 1 and pageSize is between 1 and 50
        var (currentPage, size) = PagedResult<OrderSummaryDto>.Normalize(page, pageSize);

        // Only the orders of this customer
        var query = _db.Orders.Where(o => o.CustomerId == customerId);

        // Optional filter by status
        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.OrderId)
            .Skip((currentPage - 1) * size)
            .Take(size)
            .Select(o => new OrderSummaryDto
            {
                OrderId = o.OrderId,
                RestaurantId = o.RestaurantId,
                RestaurantName = o.Restaurant.Name,
                TotalPrice = o.TotalPrice,
                Status = o.Status,
                CreatedAt = o.CreatedAt,
                HasReview = o.Review != null
            })
            .ToListAsync();

        return PagedResult<OrderSummaryDto>.Create(items, totalCount, currentPage, size);
    }

    public async Task<OrderDto?> GetByIdAsync(int orderId)
    {
        return await _db.Orders
            .Where(o => o.OrderId == orderId)
            .Select(o => new OrderDto
            {
                OrderId = o.OrderId,
                CustomerId = o.CustomerId,
                RestaurantId = o.RestaurantId,
                RestaurantName = o.Restaurant.Name,
                TotalPrice = o.TotalPrice,
                DeliveryAddress = o.DeliveryAddress,
                Status = o.Status,
                CreatedAt = o.CreatedAt,
                HasReview = o.Review != null,
                Items = o.Items.Select(i => new OrderItemDto
                {
                    MenuItemId = i.MenuItemId,
                    MenuItemTitle = i.MenuItem.Title, // loaded on the server
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<OrderDto> CancelAsync(int orderId, int customerId)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);

        // 404: there is no such order
        if (order == null)
            throw new NotFoundException("Order not found.");

        // 403: the order belongs to another customer
        if (order.CustomerId != customerId)
            throw new ForbiddenException("You can only cancel your own orders.");

        // 400: a customer can only cancel a Pending order (rule from Member 1's helper)
        if (!OrderStatusTransitions.CanTransition(order.Status, OrderStatus.Cancelled, UserRole.Customer))
            throw new BadRequestException("Only pending orders can be cancelled.");

        order.Status = OrderStatus.Cancelled;
        await _db.SaveChangesAsync();

        return (await GetByIdAsync(orderId))!;
    }
}