using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.DTOs.Reviews;
using Talabat.Api.Helpers;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
public class ReviewsController(
    IReviewService reviewService,
    ICurrentUserService currentUser) : ControllerBase
{
    private int GetCurrentUserId()
    {
        if (currentUser.UserId is not int userId)
            throw new UnauthorizedException("Invalid authentication token.");

        return userId;
    }

    // POST /api/reviews
    // Only customers can review their own delivered orders.
    [HttpPost("api/reviews")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewDto dto)
    {
        var review = await reviewService.CreateAsync(GetCurrentUserId(), dto);

        return Created(
            $"/api/restaurants/{review.RestaurantId}/reviews",
            review);
    }

    // GET /api/restaurants/5/reviews?page=1&pageSize=10
    // Public for active restaurants.
    [HttpGet("api/restaurants/{id:int}/reviews")]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetRestaurantReviews(
        int id,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var reviews = await reviewService.GetRestaurantReviewsAsync(id, page, pageSize);

        return Ok(reviews);
    }
}