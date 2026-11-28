using Microsoft.EntityFrameworkCore;
using Talabat.Api.Models.Entities;

namespace Talabat.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.UserId);
            e.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            e.Property(u => u.Email).IsRequired().HasMaxLength(256);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.PasswordHash).IsRequired();
            e.Property(u => u.PhoneNumber).HasMaxLength(30);
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<Restaurant>(e =>
        {
            e.HasKey(r => r.RestaurantId);
            e.Property(r => r.Name).IsRequired().HasMaxLength(150);
            e.Property(r => r.CuisineCategory).IsRequired().HasMaxLength(60);
            e.Property(r => r.DeliveryFee).HasPrecision(18, 2);
            e.HasOne(r => r.Owner)
                .WithMany(u => u.OwnedRestaurants)
                .HasForeignKey(r => r.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MenuItem>(e =>
        {
            e.HasKey(m => m.MenuItemId);
            e.Property(m => m.Title).IsRequired().HasMaxLength(150);
            e.Property(m => m.Description).HasMaxLength(1000);
            e.Property(m => m.ImageUrl).HasMaxLength(500);
            e.Property(m => m.Price).HasPrecision(18, 2);
            e.HasOne(m => m.Restaurant)
                .WithMany(r => r.MenuItems)
                .HasForeignKey(m => m.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.HasKey(o => o.OrderId);
            e.Property(o => o.DeliveryAddress).IsRequired().HasMaxLength(500);
            e.Property(o => o.TotalPrice).HasPrecision(18, 2);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(o => o.CreatedAt);
            e.HasOne(o => o.Customer)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Restaurant)
                .WithMany(r => r.Orders)
                .HasForeignKey(o => o.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.HasKey(i => i.OrderItemId);
            e.Property(i => i.UnitPrice).HasPrecision(18, 2);
            e.HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(i => i.MenuItem)
                .WithMany(m => m.OrderItems)
                .HasForeignKey(i => i.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Review>(e =>
        {
            e.HasKey(r => r.ReviewId);
            e.Property(r => r.Comment).HasMaxLength(1000);
            e.ToTable(t => t.HasCheckConstraint(
                "CK_Reviews_Rating", "\"Rating\" >= 1 AND \"Rating\" <= 5"));
            e.HasIndex(r => r.OrderId).IsUnique();
            e.HasOne(r => r.Order)
                .WithOne(o => o.Review)
                .HasForeignKey<Review>(r => r.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Customer)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Restaurant)
                .WithMany(x => x.Reviews)
                .HasForeignKey(r => r.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}