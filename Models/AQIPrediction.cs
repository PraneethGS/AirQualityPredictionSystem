using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class AQIPrediction
{
    public int Id { get; set; }

    public int StationId { get; set; }

    [Range(0, 500)]
    public int PredictedAQI { get; set; }

    public DateTime PredictionTime { get; set; }

    [Range(1, 168)]
    public int ForecastHorizon { get; set; }

    [Required, StringLength(100)]
    public string ModelName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AQIStation Station { get; set; } = null!;
}