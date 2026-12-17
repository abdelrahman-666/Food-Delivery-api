using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.DTOs.Orders;
using Talabat.Api.Helpers;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICurrentUserService _currentUser;

    public OrdersController(IOrderService orderService, ICurrentUserService currentUser)
    {
        _orderService = orderService;
        _currentUser = currentUser;
    }

    // POST /api/orders  (only a logged-in Customer can place an order)
    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderDto dto)
    {
        // Safe check: never use "!" on a value that can be null
        if (_currentUser.UserId is not int customerId)
            throw new UnauthorizedException("Invalid authentication token.");

        var order = await _orderService.CreateAsync(customerId, dto);
        return Created($"/api/orders/{order.OrderId}", order);
    }
}