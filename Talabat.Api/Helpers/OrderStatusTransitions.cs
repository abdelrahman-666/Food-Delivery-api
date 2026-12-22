using Talabat.Api.Models.Enums;

namespace Talabat.Api.Helpers;

public static class OrderStatusTransitions
{
    public static bool CanTransition(OrderStatus from, OrderStatus to, UserRole? role)
    {
        if (role is null) return false;

        return role.Value switch
        {
            UserRole.Customer => from == OrderStatus.Pending && to == OrderStatus.Cancelled,

            UserRole.RestaurantOwner or UserRole.Admin => (from, to) switch
            {
                (OrderStatus.Pending, OrderStatus.Preparing) => true,
                (OrderStatus.Preparing, OrderStatus.OutForDelivery) => true,
                (OrderStatus.OutForDelivery, OrderStatus.Delivered) => true,
                (OrderStatus.Pending or OrderStatus.Preparing or OrderStatus.OutForDelivery,
                    OrderStatus.Cancelled) => true,
                _ => false
            },

            _ => false
        };
    }
}