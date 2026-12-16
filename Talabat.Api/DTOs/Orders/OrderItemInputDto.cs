namespace Talabat.Api.DTOs.Orders;

// One line in the cart sent by the client (no price here: the server reads it from the DB)
public class OrderItemInputDto
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
}