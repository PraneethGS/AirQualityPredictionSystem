using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Services.Implementations;

public class AlertService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<AlertService> _logger;

    public AlertService(ApplicationDbContext dbContext, ILogger<AlertService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Generate alerts for a user based on AQI thresholds from their preferences
    /// Checks all stations with recent AQI records and generates alerts if threshold is exceeded
    /// </summary>
    public async Task GenerateAlertsForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Get user preference with threshold
            var preference = await _dbContext.UserPreferences
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

            if (preference is null)
            {
                return; // User has no preferences set
            }

            // Get all stations with recent AQI records (within last 24 hours)
            var stationsWithRecentData = await _dbContext.AQIRecords
                .AsNoTracking()
                .Where(r => r.RecordedAt >= DateTime.UtcNow.AddHours(-24) && r.AQIValue.HasValue)
                .Select(r => new { r.StationId, r.AQIValue })
                .Distinct()
                .ToListAsync(cancellationToken);

            if (!stationsWithRecentData.Any())
            {
                return;
            }

            foreach (var stationData in stationsWithRecentData)
            {
                // Check if AQI exceeds user's threshold
                if (stationData.AQIValue.HasValue && stationData.AQIValue.Value > preference.AlertThreshold)
                {
                    // Check if alert already exists for this station/user/AQI value (avoid duplicates)
                    var existingAlert = await _dbContext.Alerts
                        .FirstOrDefaultAsync(a =>
                            a.UserId == userId &&
                            a.StationId == stationData.StationId &&
                            a.AQIValue == stationData.AQIValue.Value &&
                            a.CreatedAt >= DateTime.UtcNow.AddHours(-1),
                            cancellationToken);

                    if (existingAlert is null)
                    {
                        // Get station details for message
                        var station = await _dbContext.AQIStations
                            .AsNoTracking()
                            .FirstOrDefaultAsync(s => s.Id == stationData.StationId, cancellationToken);

                        var aqiValue = stationData.AQIValue.Value;
                        var category = GetAQICategory(aqiValue);
                        var severity = GetAlertSeverity(aqiValue);

                        var alert = new Alert
                        {
                            UserId = userId,
                            StationId = stationData.StationId,
                            AQIValue = aqiValue,
                            AlertType = category,
                            Message = $"AQI reading of {aqiValue} ({category}) at {station?.StationName ?? $"Station {stationData.StationId}"} exceeded your alert threshold of {preference.AlertThreshold}.",
                            Severity = severity,
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow
                        };

                        _dbContext.Alerts.Add(alert);
                        _logger.LogInformation($"Generated alert for user {userId} at station {stationData.StationId} with AQI {aqiValue}");
                    }
                }
            }

            if (_dbContext.ChangeTracker.HasChanges())
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error generating alerts for user {userId}");
        }
    }

    /// <summary>
    /// Mark a specific alert as read
    /// </summary>
    public async Task MarkAsReadAsync(int alertId, string userId, CancellationToken cancellationToken = default)
    {
        var alert = await _dbContext.Alerts
            .FirstOrDefaultAsync(a => a.Id == alertId && a.UserId == userId, cancellationToken);

        if (alert is not null)
        {
            alert.IsRead = true;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Mark all alerts for a user as read
    /// </summary>
    public async Task MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        await _dbContext.Alerts
            .Where(a => a.UserId == userId && !a.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.IsRead, true), cancellationToken);
    }

    /// <summary>
    /// Delete a specific alert
    /// </summary>
    public async Task DeleteAsync(int alertId, string userId, CancellationToken cancellationToken = default)
    {
        await _dbContext.Alerts
            .Where(a => a.Id == alertId && a.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>
    /// Get AQI category based on value
    /// </summary>
    private string GetAQICategory(int aqiValue)
    {
        return aqiValue switch
        {
            >= 0 and <= 50 => "Good",
            >= 51 and <= 100 => "Satisfactory",
            >= 101 and <= 200 => "Moderate",
            >= 201 and <= 300 => "Poor",
            >= 301 and <= 400 => "Very Poor",
            >= 401 => "Severe",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Get alert severity based on AQI value
    /// </summary>
    private string GetAlertSeverity(int aqiValue)
    {
        return aqiValue switch
        {
            >= 0 and <= 100 => "Low",
            >= 101 and <= 200 => "Medium",
            >= 201 and <= 300 => "High",
            >= 301 => "Critical",
            _ => "Warning"
        };
    }
}
