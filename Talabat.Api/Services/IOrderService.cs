using Talabat.Api.DTOs.Orders;

namespace Talabat.Api.Services;

public interface IOrderService
{
    // Places a new order for the given customer
    Task<OrderDto> CreateAsync(int customerId, CreateOrderDto dto);
}