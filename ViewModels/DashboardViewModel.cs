using System.ComponentModel.DataAnnotations;
using AirQualityPredictionSystem.Integrations.Weather;

namespace AirQualityPredictionSystem.ViewModels;

public class DashboardViewModel
{
    public string UserName { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Email { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Preferred location")]
    public string PreferredLocation { get; set; } = string.Empty;

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    [Range(0, 500)]
    [Display(Name = "Alert threshold")]
    public int AlertThreshold { get; set; } = 101;

    [Range(0, 10)]
    [Display(Name = "Health sensitivity")]
    public int HealthSensitivity { get; set; }

    public bool HasSavedPreference { get; set; }
    public string? StatusMessage { get; set; }
    public string? AirQualityMessage { get; set; }
    public AirQualitySnapshotViewModel? CurrentAirQuality { get; set; }
    public int DelhiStationCount { get; set; }
    public int RegisteredStationCount { get; set; }
    public int AvailableAqiStationCount { get; set; }
    public int AvailableWeatherStationCount { get; set; }
    public int? AverageAqi { get; set; }
    public int? HighestAqi { get; set; }
    public int? LowestAqi { get; set; }
    public int ActiveAlertCount { get; set; }
    public string? DelhiStationsMessage { get; set; }
    public List<DelhiStationViewModel> DelhiStations { get; set; } = [];
    public WeatherSnapshotViewModel? CurrentWeather { get; set; }
    public string? WeatherMessage { get; set; }
    public List<AirQualityHistoryPointViewModel> History { get; set; } = [];
}

public class DelhiStationViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? StationCode { get; set; }
    public string? Area { get; set; }
    public string Locality { get; set; } = "Delhi";
    public string? State { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int? AQIValue { get; set; }
    public string AqiCategory => AQIValue switch
    {
        >= 0 and <= 50 => "Good",
        >= 51 and <= 100 => "Satisfactory",
        >= 101 and <= 200 => "Moderate",
        >= 201 and <= 300 => "Poor",
        >= 301 and <= 400 => "Very Poor",
        >= 401 and <= 500 => "Severe",
        _ => "Unavailable"
    };
    public decimal? PM25 { get; set; }
    public decimal? PM10 { get; set; }
    public decimal? NO2 { get; set; }
    public decimal? SO2 { get; set; }
    public decimal? CO { get; set; }
    public decimal? O3 { get; set; }
    public decimal? NH3 { get; set; }
    public DateTime? RecordedAt { get; set; }
    public string? DataSource { get; set; }
    public WeatherSnapshotViewModel? Weather { get; set; }

    public decimal? PrimaryReading => PM25 ?? PM10 ?? NO2 ?? SO2 ?? CO ?? O3 ?? NH3;
    public string PrimaryParameter => PM25.HasValue ? "PM2.5" : PM10.HasValue ? "PM10" : NO2.HasValue ? "NO₂" : SO2.HasValue ? "SO₂" : CO.HasValue ? "CO" : O3.HasValue ? "O₃" : NH3.HasValue ? "NH₃" : "No reading";
}
