using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.Dtos.Admin;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,RestaurantOwner")]
public class StatsController(IStatsService statsService) : ControllerBase
{
    [HttpGet("api/admin/stats/revenue")]
    public async Task<ActionResult<RevenueStatsResponse>> GetRevenueStats()
    {
        var result = await statsService.GetRevenueStatsAsync();

        return Ok(result);
    }
}
