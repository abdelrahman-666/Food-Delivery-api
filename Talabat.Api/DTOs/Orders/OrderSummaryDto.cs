using Talabat.Api.Models.Enums;

namespace Talabat.Api.DTOs.Orders;

// Short version of an order (one row in the My Orders table)
public class OrderSummaryDto
{
    public int OrderId { get; set; }
    public int RestaurantId { get; set; }
    public string RestaurantName { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasReview { get; set; }
}