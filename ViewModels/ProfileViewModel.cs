using System.ComponentModel.DataAnnotations;

namespace AirQualityPredictionSystem.ViewModels;

public class ProfileViewModel
{
    [Required, StringLength(200)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Preferred location")]
    public string PreferredLocation { get; set; } = string.Empty;

    [Range(0, 500)]
    [Display(Name = "AQI safety threshold")]
    public int AlertThreshold { get; set; } = 101;

    [Range(0, 10)]
    [Display(Name = "Health sensitivity")]
    public int HealthSensitivity { get; set; }

    [Range(0, double.MaxValue)]
    [Display(Name = "PM2.5 alert threshold")]
    public decimal? PM25AlertThreshold { get; set; }

    [Range(0, double.MaxValue)]
    [Display(Name = "PM10 alert threshold")]
    public decimal? PM10AlertThreshold { get; set; }

    [Display(Name = "Enable in-app notifications")]
    public bool EnableNotifications { get; set; } = true;

    [Required, StringLength(30)]
    [Display(Name = "Alert frequency")]
    public string AlertFrequency { get; set; } = "Immediate";

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    [StringLength(500)]
    [Display(Name = "Profile image")]
    public string? ProfileImagePath { get; set; }

    public DateTime MemberSince { get; set; }
    public int SavedSearchCount { get; set; }
    public int AlertCount { get; set; }
    public int UnreadAlertCount { get; set; }
    public string? StatusMessage { get; set; }
}