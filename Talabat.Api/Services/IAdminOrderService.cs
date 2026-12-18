using Talabat.Api.Dtos.Admin;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public interface IAdminOrderService
{
    Task<PagedResult<AdminOrderResponse>> GetOrdersAsync(
        OrderStatus? status,
        int? restaurantId,
        int? page,
        int? pageSize);

    Task<AdminOrderResponse> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusRequest request);
}
