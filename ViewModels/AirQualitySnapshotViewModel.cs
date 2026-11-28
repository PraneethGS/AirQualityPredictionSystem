namespace AirQualityPredictionSystem.ViewModels;

public class AirQualitySnapshotViewModel
{
    public string StationName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public int? AQIValue { get; set; }
    public decimal? PM25 { get; set; }
    public decimal? PM10 { get; set; }
    public decimal? NO2 { get; set; }
    public decimal? SO2 { get; set; }
    public decimal? CO { get; set; }
    public decimal? O3 { get; set; }
    public decimal? NH3 { get; set; }
    public DateTime? RecordedAt { get; set; }
    public string DataSource { get; set; } = string.Empty;

    public bool HasMeasurements => PM25.HasValue || PM10.HasValue || NO2.HasValue || SO2.HasValue || CO.HasValue || O3.HasValue || NH3.HasValue;
}