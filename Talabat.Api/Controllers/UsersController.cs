using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talabat.Api.Dtos.Users;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Authorize]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet("api/users/me")]
    public async Task<ActionResult<UserProfileResponse>> GetMe() =>
        Ok(await userService.GetMeAsync());

    [HttpPut("api/users/me")]
    public async Task<ActionResult<UserProfileResponse>> UpdateMe(UpdateProfileRequest request) =>
        Ok(await userService.UpdateMeAsync(request));

    [HttpPut("api/users/me/password")]
    public async Task<ActionResult<ChangePasswordResponse>> ChangePassword(ChangePasswordRequest request) =>
        Ok(await userService.ChangePasswordAsync(request));

    [HttpGet("api/admin/owners")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<PagedResult<UserProfileResponse>>> GetOwners(int? page, int? pageSize) =>
        Ok(await userService.GetOwnersAsync(page, pageSize));

    [HttpPost("api/admin/owners")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<UserProfileResponse>> CreateOwner(CreateOwnerRequest request) =>
        StatusCode(StatusCodes.Status201Created, await userService.CreateOwnerAsync(request));
}