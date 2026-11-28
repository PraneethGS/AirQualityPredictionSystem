namespace AirQualityPredictionSystem.ViewModels;

public class WelcomeViewModel
{
    public string DisplayName { get; set; } = "there";
    public string LocationName { get; set; } = "your preferred location";
    public int? CurrentAqi { get; set; }
    public string AqiStatus { get; set; } = "Awaiting live data";
    public string? LatestMeasurement { get; set; }
    public string? ProviderMessage { get; set; }
    public bool CanRefresh { get; set; }
    public AirQualitySnapshotViewModel? CurrentAirQuality { get; set; }
    public bool HasSavedLocation { get; set; }
    public List<WelcomeForecastPointViewModel> Forecast { get; set; } = [];
}

public class WelcomeForecastPointViewModel
{
    public string TimeLabel { get; set; } = string.Empty;
    public int? Aqi { get; set; }
}