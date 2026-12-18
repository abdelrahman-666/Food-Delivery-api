using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.Dtos.Admin;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,RestaurantOwner")]
public class AdminOrdersController(IAdminOrderService adminOrderService) : ControllerBase
{
    [HttpGet("api/admin/orders")]
    public async Task<ActionResult<PagedResult<AdminOrderResponse>>> GetOrders(
        [FromQuery] OrderStatus? status,
        [FromQuery] int? restaurantId,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var result = await adminOrderService.GetOrdersAsync(
            status,
            restaurantId,
            page,
            pageSize);

        return Ok(result);
    }

    [HttpPatch("api/orders/{id:int}/status")]
    public async Task<ActionResult<AdminOrderResponse>> UpdateOrderStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request)
    {
        var result = await adminOrderService.UpdateOrderStatusAsync(id, request);

        return Ok(result);
    }
}
