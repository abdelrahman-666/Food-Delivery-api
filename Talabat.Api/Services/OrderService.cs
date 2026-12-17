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
}