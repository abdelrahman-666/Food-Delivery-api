using Talabat.Api.Models.Enums;

namespace Talabat.Api.Dtos.Admin;

public class RevenueStatsResponse
{
    public decimal TotalRevenue { get; set; }

    public List<OrderStatusCountDto> OrdersByStatus { get; set; } = new();

    public List<RestaurantRevenueDto> RevenuePerRestaurant { get; set; } = new();
}

public class OrderStatusCountDto
{
    public OrderStatus Status { get; set; }

    public int Count { get; set; }
}

public class RestaurantRevenueDto
{
    public int RestaurantId { get; set; }

    public string RestaurantName { get; set; } = string.Empty;

    public decimal Revenue { get; set; }
}
