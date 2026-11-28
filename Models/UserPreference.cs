using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class UserPreference
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string PreferredLocation { get; set; } = string.Empty;

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    [Range(0, 500)]
    public int AlertThreshold { get; set; } = 101;

    [Range(0, double.MaxValue)]
    public decimal? PM25AlertThreshold { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PM10AlertThreshold { get; set; }

    [Range(0, 10)]
    public int HealthSensitivity { get; set; } = 0;

    public bool EnableNotifications { get; set; } = true;

    [Required, StringLength(30)]
    public string AlertFrequency { get; set; } = "Immediate";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}