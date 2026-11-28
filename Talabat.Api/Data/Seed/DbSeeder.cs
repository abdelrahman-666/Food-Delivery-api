using Microsoft.EntityFrameworkCore;
using Talabat.Api.Models.Entities;
using Talabat.Api.Models.Enums;

namespace Talabat.Api.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        // Idempotent: do nothing if data already exists.
        if (await db.Users.AnyAsync()) return;

        var now = DateTime.UtcNow;

        // --- Users (throwaway demo passwords; the repo is public) ---
        var admin = new User
        {
            FullName = "Demo Admin", Email = "admin@fooddelivery.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Role = UserRole.Admin, PhoneNumber = "01000000001", CreatedAt = now
        };
        var owner1 = new User
        {
            FullName = "Owner One", Email = "owner1@fooddelivery.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Owner123!"),
            Role = UserRole.RestaurantOwner, PhoneNumber = "01000000002", CreatedAt = now
        };
        var owner2 = new User
        {
            FullName = "Owner Two", Email = "owner2@fooddelivery.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Owner123!"),
            Role = UserRole.RestaurantOwner, PhoneNumber = "01000000003", CreatedAt = now
        };
        var customer = new User
        {
            FullName = "Demo Customer", Email = "customer@fooddelivery.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Customer123!"),
            Role = UserRole.Customer, PhoneNumber = "01000000004", CreatedAt = now
        };

        // --- Restaurants (one per owner) ---
        var r1 = new Restaurant
        {
            Owner = owner1, Name = "Cairo Grill", CuisineCategory = "Egyptian",
            DeliveryFee = 20m, EstimatedDeliveryMinutes = 30, IsActive = true
        };
        var r2 = new Restaurant
        {
            Owner = owner2, Name = "Pasta Corner", CuisineCategory = "Italian",
            DeliveryFee = 25m, EstimatedDeliveryMinutes = 40, IsActive = true
        };

        // --- Menu items (3 per restaurant) ---
        var koshary = new MenuItem { Restaurant = r1, Title = "Koshary", Description = "Rice, lentils, pasta and spicy tomato sauce", Price = 60m, IsAvailable = true };
        var chicken = new MenuItem { Restaurant = r1, Title = "Grilled Chicken", Description = "Half chicken with rice and salad", Price = 120m, IsAvailable = true };
        var falafel = new MenuItem { Restaurant = r1, Title = "Falafel Sandwich", Description = "Fresh falafel with tahini", Price = 25m, IsAvailable = true };
        var pizza   = new MenuItem { Restaurant = r2, Title = "Margherita Pizza", Description = "Tomato, mozzarella and basil", Price = 150m, IsAvailable = true };
        var pasta   = new MenuItem { Restaurant = r2, Title = "Spaghetti Carbonara", Description = "Creamy pasta with beef bacon", Price = 130m, IsAvailable = true };
        var dessert = new MenuItem { Restaurant = r2, Title = "Tiramisu", Description = "Classic coffee dessert", Price = 70m, IsAvailable = true };

        // --- Orders: TotalPrice = sum(UnitPrice * Quantity) + DeliveryFee ---
        Order MakeOrder(Restaurant restaurant, OrderStatus status, DateTime createdAt,
                        params (MenuItem item, int qty)[] lines)
        {
            var order = new Order
            {
                Customer = customer, Restaurant = restaurant, Status = status,
                CreatedAt = createdAt, DeliveryAddress = "12 Demo Street, Cairo"
            };
            foreach (var (item, qty) in lines)
                order.Items.Add(new OrderItem { MenuItem = item, Quantity = qty, UnitPrice = item.Price });
            order.TotalPrice = order.Items.Sum(i => i.UnitPrice * i.Quantity) + restaurant.DeliveryFee;
            return order;
        }

        // Restaurant 1: 2 Delivered (one reviewed, one not), 1 Pending, 1 Cancelled
        var deliveredA = MakeOrder(r1, OrderStatus.Delivered,      now.AddDays(-5), (koshary, 2), (falafel, 1));
        var deliveredC = MakeOrder(r1, OrderStatus.Delivered,      now.AddDays(-4), (chicken, 1));
        var pending    = MakeOrder(r1, OrderStatus.Pending,        now.AddMinutes(-10), (koshary, 1));
        var cancelled  = MakeOrder(r1, OrderStatus.Cancelled,      now.AddDays(-2), (falafel, 3));

        // Restaurant 2: 1 Delivered (reviewed), 1 Preparing, 1 OutForDelivery
        var deliveredB = MakeOrder(r2, OrderStatus.Delivered,      now.AddDays(-6), (pizza, 1), (dessert, 1));
        var preparing  = MakeOrder(r2, OrderStatus.Preparing,      now.AddMinutes(-25), (pasta, 2));
        var onTheWay   = MakeOrder(r2, OrderStatus.OutForDelivery, now.AddMinutes(-45), (pizza, 2));

        // --- Reviews: on two different restaurants; deliveredC stays unreviewed ---
        var review1 = new Review
        {
            Order = deliveredA, Customer = customer, Restaurant = r1,
            Rating = 5, Comment = "Great koshary, arrived hot!", CreatedAt = now.AddDays(-4)
        };
        var review2 = new Review
        {
            Order = deliveredB, Customer = customer, Restaurant = r2,
            Rating = 3, Comment = "Good pizza but a bit late.", CreatedAt = now.AddDays(-5)
        };

        db.Users.AddRange(admin, owner1, owner2, customer);
        db.Restaurants.AddRange(r1, r2);
        db.MenuItems.AddRange(koshary, chicken, falafel, pizza, pasta, dessert);
        db.Orders.AddRange(deliveredA, deliveredC, pending, cancelled, deliveredB, preparing, onTheWay);
        db.Reviews.AddRange(review1, review2);

        await db.SaveChangesAsync();
    }
}