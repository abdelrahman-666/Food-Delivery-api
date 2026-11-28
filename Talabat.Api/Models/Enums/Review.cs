namespace Talabat.Api.Models.Entities;

public class Review
{
    public int ReviewId { get; set; }
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public int RestaurantId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public User Customer { get; set; } = null!;
    public Restaurant Restaurant { get; set; } = null!;
}