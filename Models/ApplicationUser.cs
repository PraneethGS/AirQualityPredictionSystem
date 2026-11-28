using Microsoft.AspNetCore.Identity;

namespace AirQualityPredictionSystem.Models;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public UserPreference? UserPreference { get; set; }
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    public ICollection<RouteHistory> RouteHistories { get; set; } = new List<RouteHistory>();
    public ICollection<SavedRoute> SavedRoutes { get; set; } = new List<SavedRoute>();
    public ICollection<UserActivityLog> ActivityLogs { get; set; } = new List<UserActivityLog>();
}