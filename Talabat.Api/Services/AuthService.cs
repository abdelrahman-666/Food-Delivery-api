using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Auth;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class AuthService(AppDbContext db, ITokenService tokens) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new BadRequestException("Email is already registered.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.Customer, // owners are created by an admin, never via public register
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new BadRequestException("Email is already registered.");
        }

        return ToResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        return ToResponse(user);
    }

    private AuthResponse ToResponse(User user) => new()
    {
        Token = tokens.CreateToken(user),
        UserId = user.UserId,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role
    };
}