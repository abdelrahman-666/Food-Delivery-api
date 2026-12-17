using Talabat.Api.Models.Enums;

namespace Talabat.Api.Dtos.Admin;

public class AdminOrderResponse
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string RestaurantName { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}