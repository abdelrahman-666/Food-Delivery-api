using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public interface ICurrentUserService
{
    int? UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
}