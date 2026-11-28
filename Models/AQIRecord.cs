using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.Models;

public class AQIRecord
{
    public int Id { get; set; }

    public int StationId { get; set; }

    [Range(0, 500)]
    public int? AQIValue { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PM25 { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PM10 { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? NO2 { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? SO2 { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? CO { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? O3 { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? NH3 { get; set; }

    public DateTime RecordedAt { get; set; }

    [Required, StringLength(100)]
    public string DataSource { get; set; } = string.Empty;

    public AQIStation Station { get; set; } = null!;
}