using Microsoft.EntityFrameworkCore;
using Talabat.Api.Data;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Services;

public class OwnershipService(AppDbContext db, ICurrentUserService currentUser) : IOwnershipService
{
    public async Task<bool> IsOwnerOrAdminAsync(int restaurantId)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not int userId)
            return false;

        if (currentUser.Role == UserRole.Admin)
            return true;

        if (currentUser.Role != UserRole.RestaurantOwner)
            return false;

        return await db.Restaurants.AnyAsync(r => r.RestaurantId == restaurantId && r.OwnerId == userId);
    }
}