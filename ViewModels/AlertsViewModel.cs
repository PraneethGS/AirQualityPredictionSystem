namespace AirQualityPredictionSystem.ViewModels;

public class AlertsViewModel
{
    public int UnreadCount { get; set; }
    public string? AlertTypeFilter { get; set; }
    public string? ReadFilter { get; set; }
    public bool NotificationsEnabled { get; set; } = true;
    public List<string> AlertTypes { get; set; } = [];
    public List<AlertItemViewModel> Alerts { get; set; } = [];
}

public class AlertItemViewModel
{
    public int Id { get; set; }
    public int? AQIValue { get; set; }
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? StationName { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public string AQICategory => AQIValue switch
    {
        >= 0 and <= 50 => "Good",
        >= 51 and <= 100 => "Satisfactory",
        >= 101 and <= 200 => "Moderate",
        >= 201 and <= 300 => "Poor",
        >= 301 and <= 400 => "Very Poor",
        >= 401 and <= 500 => "Severe",
        _ => "Unavailable"
    };

    public string SeverityColor => Severity switch
    {
        "Critical" => "danger",
        "High" => "warning",
        "Medium" => "info",
        "Low" => "secondary",
        _ => "secondary"
    };
}
