namespace Talabat.Api.DTOs.Orders;

// The body of POST /api/orders
public class CreateOrderDto
{
    public int RestaurantId { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public List<OrderItemInputDto> Items { get; set; } = new();
}