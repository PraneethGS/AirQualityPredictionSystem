using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class UserActivityLog
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Activity { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}