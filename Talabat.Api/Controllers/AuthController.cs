using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Dtos.Auth;
using Talabat.Api.Helpers;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;
using Talabat.Api.Services;

namespace Talabat.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, ITokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new BadRequestException("Email is already registered.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.Customer,   // owners are created by an admin, never via public register
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two simultaneous registrations with the same email: the unique index catches the loser.
            throw new BadRequestException("Email is already registered.");
        }

        return Ok(ToResponse(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                           title: "Unauthorized",
                           detail: "Invalid email or password.");

        return Ok(ToResponse(user));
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