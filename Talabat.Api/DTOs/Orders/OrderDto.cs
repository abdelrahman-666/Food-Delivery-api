using Talabat.Api.Models.Enums;

namespace Talabat.Api.DTOs.Orders;

// Full details of one order (used by GET /api/orders/{id} and after placing an order)
public class OrderDto
{
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public int RestaurantId { get; set; }
    public string RestaurantName { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasReview { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}