using System.ComponentModel.DataAnnotations;

namespace Talabat.Api.DTOs.Orders;

// The body of POST /api/orders
public class CreateOrderDto
{
    public int RestaurantId { get; set; }

    // The database column allows at most 500 characters
    [Required, StringLength(500)]
    public string DeliveryAddress { get; set; } = string.Empty;

    public List<OrderItemInputDto> Items { get; set; } = new();
}