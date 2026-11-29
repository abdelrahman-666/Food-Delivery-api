using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Users;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Authorize]
public class UsersController(AppDbContext db, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("api/users/me")]
    public async Task<ActionResult<UserProfileResponse>> GetMe()
    {
        var user = await FindCurrentUserAsync();
        return Ok(ToProfile(user));
    }

    [HttpPut("api/users/me")]
    public async Task<ActionResult<UserProfileResponse>> UpdateMe(UpdateProfileRequest request)
    {
        var user = await FindCurrentUserAsync();

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        await db.SaveChangesAsync();
        return Ok(ToProfile(user));
    }

    [HttpGet("api/admin/owners")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<PagedResult<UserProfileResponse>>> GetOwners(int? page, int? pageSize)
    {
        var (p, size) = PagedResult<UserProfileResponse>.Normalize(page, pageSize);

        var query = db.Users.AsNoTracking().Where(u => u.Role == UserRole.RestaurantOwner);
        var total = await query.CountAsync();

        var owners = await query
            .OrderBy(u => u.UserId)
            .Skip((p - 1) * size)
            .Take(size)
            .Select(u => new UserProfileResponse
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role,
                PhoneNumber = u.PhoneNumber,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return Ok(PagedResult<UserProfileResponse>.Create(owners, total, p, size));
    }

    [HttpPost("api/admin/owners")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<UserProfileResponse>> CreateOwner(CreateOwnerRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new BadRequestException("Email is already registered.");

        var owner = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.RestaurantOwner,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

        db.Users.Add(owner);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new BadRequestException("Email is already registered.");
        }

        return StatusCode(StatusCodes.Status201Created, ToProfile(owner));
    }

    private async Task<User> FindCurrentUserAsync()
    {
        var id = currentUser.UserId!.Value;   // safe: [Authorize] guarantees a valid token with this claim
        return await db.Users.FirstOrDefaultAsync(u => u.UserId == id)
               ?? throw new NotFoundException("User not found.");
    }

    private static UserProfileResponse ToProfile(User u) => new()
    {
        UserId = u.UserId,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        PhoneNumber = u.PhoneNumber,
        CreatedAt = u.CreatedAt
    };
}