using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class SavedRoute
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string SourceLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string DestinationLocation { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string RouteName { get; set; } = string.Empty;

    [Required]
    public string GeometryJson { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public double DistanceKilometers { get; set; }

    [Range(0, int.MaxValue)]
    public int EstimatedDurationSeconds { get; set; }

    [Range(0, double.MaxValue)]
    public double? PollutionExposure { get; set; }

    [Range(0, double.MaxValue)]
    public double? RouteScore { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}