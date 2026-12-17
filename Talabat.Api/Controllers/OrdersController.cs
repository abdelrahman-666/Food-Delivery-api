using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.DTOs.Orders;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICurrentUserService _currentUser;
    private readonly IOwnershipService _ownership;

    public OrdersController(
        IOrderService orderService,
        ICurrentUserService currentUser,
        IOwnershipService ownership)
    {
        _orderService = orderService;
        _currentUser = currentUser;
        _ownership = ownership;
    }

    // Safe check: never use "!" on a value that can be null
    private int GetCurrentUserId()
    {
        if (_currentUser.UserId is not int userId)
            throw new UnauthorizedException("Invalid authentication token.");
        return userId;
    }

    // POST /api/orders  (only a logged-in Customer can place an order)
    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderDto dto)
    {
        var order = await _orderService.CreateAsync(GetCurrentUserId(), dto);
        return Created($"/api/orders/{order.OrderId}", order);
    }

    // GET /api/orders/my?status=&page=&pageSize=  (the logged-in customer's orders)
    [HttpGet("my")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetMyOrders(
        [FromQuery] OrderStatus? status,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var result = await _orderService.GetMyOrdersAsync(GetCurrentUserId(), status, page, pageSize);
        return Ok(result);
    }

    // GET /api/orders/5  (the customer who placed it, the restaurant owner, or an Admin)
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var order = await _orderService.GetByIdAsync(id);
        if (order == null)
            throw new NotFoundException("Order not found.");

        var isTheCustomer = order.CustomerId == _currentUser.UserId;
        if (!isTheCustomer && !await _ownership.IsOwnerOrAdminAsync(order.RestaurantId))
            throw new ForbiddenException("You are not allowed to view this order.");

        return Ok(order);
    }

    // POST /api/orders/5/cancel  (a customer cancels his own Pending order)
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<OrderDto>> Cancel(int id)
    {
        var order = await _orderService.CancelAsync(id, GetCurrentUserId());
        return Ok(order);
    }
}