using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.ViewModels;

public class RoutePageViewModel
{
    [Required, StringLength(300)]
    [Display(Name = "Starting point")]
    public string SourceLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "Destination")]
    public string DestinationLocation { get; set; } = string.Empty;

    public int? SourceStationId { get; set; }
    public int? DestinationStationId { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Route preference")]
    public string RouteType { get; set; } = "Lower pollution";

    public string? StatusMessage { get; set; }
    public List<RouteStationOptionViewModel> Stations { get; set; } = [];
    public List<RouteHistoryItemViewModel> History { get; set; } = [];
}

public class RouteStationOptionViewModel
{
    public int Id { get; set; }
    public string StationName { get; set; } = string.Empty;
    public string? Area { get; set; }
    public string City { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

public class RouteHistoryItemViewModel
{
    public string SourceLocation { get; set; } = string.Empty;
    public string DestinationLocation { get; set; } = string.Empty;
    public double Distance { get; set; }
    public int EstimatedDuration { get; set; }
    public double PollutionScore { get; set; }
    public string RouteType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}