using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class RouteHistory
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string SourceLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string DestinationLocation { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public double Distance { get; set; }

    [Range(0, int.MaxValue)]
    public int EstimatedDuration { get; set; }

    [Range(0, 100)]
    public double PollutionScore { get; set; }

    [Required, StringLength(50)]
    public string RouteType { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}