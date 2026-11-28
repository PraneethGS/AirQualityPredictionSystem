namespace AirQualityPredictionSystem.ViewModels;

public class HomeViewModel
{
    public int MonitoringStationCount { get; set; }
    public int MeasurementCount { get; set; }
    public bool HasLiveMeasurements => MeasurementCount > 0;
}