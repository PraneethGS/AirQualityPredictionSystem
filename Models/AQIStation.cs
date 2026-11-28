using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class AQIStation
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string StationName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? StationCode { get; set; }

    [StringLength(150)]
    public string? Area { get; set; }

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [StringLength(100)]
    public string? State { get; set; }

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AQIRecord> Records { get; set; } = new List<AQIRecord>();
    public ICollection<AQIPrediction> Predictions { get; set; } = new List<AQIPrediction>();
}