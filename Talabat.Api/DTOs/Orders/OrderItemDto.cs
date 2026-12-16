namespace Talabat.Api.DTOs.Orders;

// One line inside an order that the API returns
public class OrderItemDto
{
    public int MenuItemId { get; set; }
    public string MenuItemTitle { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}