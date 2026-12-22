using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Users;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class UserService(AppDbContext db, ICurrentUserService currentUser) : IUserService
{
    public async Task<UserProfileResponse> GetMeAsync()
    {
        var user = await FindCurrentUserAsync();
        return ToProfile(user);
    }

    public async Task<UserProfileResponse> UpdateMeAsync(UpdateProfileRequest request)
    {
        var user = await FindCurrentUserAsync();

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        await db.SaveChangesAsync();
        return ToProfile(user);
    }

    public async Task<ChangePasswordResponse> ChangePasswordAsync(ChangePasswordRequest request)
    {
        var user = await FindCurrentUserAsync();

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new BadRequestException("Current password is incorrect.");

        if (request.NewPassword == request.CurrentPassword)
            throw new BadRequestException("New password must be different from your current password.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await db.SaveChangesAsync();

        return new ChangePasswordResponse
        {
            Message = "Password updated successfully."
        };
    }

    public async Task<PagedResult<UserProfileResponse>> GetOwnersAsync(int? page, int? pageSize)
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

        return PagedResult<UserProfileResponse>.Create(owners, total, p, size);
    }

    public async Task<UserProfileResponse> CreateOwnerAsync(CreateOwnerRequest request)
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

        return ToProfile(owner);
    }

    private async Task<User> FindCurrentUserAsync()
    {
        if (currentUser.UserId is not int id)
            throw new UnauthorizedException("Invalid authentication token.");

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