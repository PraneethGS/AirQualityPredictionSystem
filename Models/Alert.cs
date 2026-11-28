using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class Alert
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public int? StationId { get; set; }

    [Range(0, 500)]
    public int AQIValue { get; set; }

    [Required, StringLength(100)]
    public string AlertType { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Message { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Severity { get; set; } = "Warning";

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
    public AQIStation? Station { get; set; }
}