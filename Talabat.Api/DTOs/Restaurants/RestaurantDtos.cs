using System.ComponentModel.DataAnnotations;

namespace Talabat.Api.DTOs.Restaurants;

public class RestaurantListDto
{
    public int RestaurantId { get; set; }
    public int OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CuisineCategory { get; set; } = string.Empty;
    public decimal DeliveryFee { get; set; }
    public int EstimatedDeliveryMinutes { get; set; }
    public bool IsActive { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class RestaurantDetailsDto
{
    public int RestaurantId { get; set; }
    public int OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CuisineCategory { get; set; } = string.Empty;
    public decimal DeliveryFee { get; set; }
    public int EstimatedDeliveryMinutes { get; set; }
    public bool IsActive { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class CreateRestaurantDto
{
    [Range(1, int.MaxValue, ErrorMessage = "OwnerId must be a valid user id.")]
    public int OwnerId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string CuisineCategory { get; set; } = string.Empty;

    [Range(0, 10000, ErrorMessage = "DeliveryFee must be 0 or greater.")]
    public decimal DeliveryFee { get; set; }

    [Range(1, 300, ErrorMessage = "EstimatedDeliveryMinutes must be greater than 0.")]
    public int EstimatedDeliveryMinutes { get; set; }
}

public class UpdateRestaurantDto
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string CuisineCategory { get; set; } = string.Empty;

    [Range(0, 10000, ErrorMessage = "DeliveryFee must be 0 or greater.")]
    public decimal DeliveryFee { get; set; }

    [Range(1, 300, ErrorMessage = "EstimatedDeliveryMinutes must be greater than 0.")]
    public int EstimatedDeliveryMinutes { get; set; }
}

public class UpdateRestaurantStatusDto
{
    [Required]
    public bool? IsActive { get; set; }
}
