namespace AirQualityPredictionSystem.ViewModels;

public class AirQualityHistoryPointViewModel
{
    public DateTime RecordedAt { get; set; }
    public int? AQIValue { get; set; }
    public decimal? PM25 { get; set; }
    public decimal? PM10 { get; set; }
}