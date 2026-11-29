namespace Talabat.Api.Services;

public interface IOwnershipService
{
    Task<bool> IsOwnerOrAdminAsync(int restaurantId);
}