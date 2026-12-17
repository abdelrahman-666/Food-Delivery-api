using Talabat.Api.DTOs.Orders;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public interface IOrderService
{
    // Places a new order for the given customer
    Task<OrderDto> CreateAsync(int customerId, CreateOrderDto dto);

    // Returns the customer's own orders, newest first, one page at a time
    Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(int customerId, OrderStatus? status, int? page, int? pageSize);

    // Returns one order with its items, or null if it does not exist
    Task<OrderDto?> GetByIdAsync(int orderId);

    // Cancels a Pending order that belongs to the given customer
    Task<OrderDto> CancelAsync(int orderId, int customerId);
}