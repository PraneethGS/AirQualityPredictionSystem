using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Integrations.AirQuality;
using AirQualityPredictionSystem.Integrations.Weather;
using AirQualityPredictionSystem.Models;
using AirQualityPredictionSystem.Services.Implementations;
using AirQualityPredictionSystem.Services.Interfaces;
using AirQualityPredictionSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAirQualityService _airQualityService;
    private readonly OpenMeteoClient _weatherClient;
    private readonly AlertService _alertService;

    public DashboardController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IAirQualityService airQualityService,
        OpenMeteoClient weatherClient,
        AlertService alertService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _airQualityService = airQualityService;
        _weatherClient = weatherClient;
        _alertService = alertService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await CreateDashboardModelAsync();
        if (model is null)
        {
            return Challenge();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is not null)
        {
            // Generate alerts based on current AQI thresholds
            await _alertService.GenerateAlertsForUserAsync(user.Id, HttpContext.RequestAborted);
        }

        model.StatusMessage = TempData["StatusMessage"] as string;
        await LoadWeatherAsync(model);
        await LoadDelhiStationsAsync(model);
        model.DelhiStationsMessage = TempData["StationMessage"] as string ?? model.DelhiStationsMessage;

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SynchronizeStations()
    {
        if (await _userManager.GetUserAsync(User) is null)
        {
            return Challenge();
        }

        // OpenAQ integration has been disabled per Phase 3 requirements
        // Station data is sourced from the database only
        TempData["StationMessage"] = "Stations are loaded from the database. OpenAQ integration has been disabled. Use the Route Planner to add or modify monitoring stations.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RefreshCurrentAirQuality()
    {
        var model = await CreateDashboardModelAsync();
        if (model is null)
        {
            return Challenge();
        }

        // OpenAQ integration has been disabled per Phase 3 requirements
        // AQI data is sourced from the database only
        model.AirQualityMessage = "OpenAQ integration has been disabled. AQI data is sourced from the database. No live air-quality data is being fetched.";

        await LoadWeatherAsync(model);
        await LoadDelhiStationsAsync(model);

        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePreference(DashboardViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var userForView = await _userManager.GetUserAsync(User);
            model.UserName = userForView?.UserName ?? userForView?.Email ?? "user";
            model.FullName = userForView?.FullName;
            model.Email = userForView?.Email;
            await LoadDelhiStationsAsync(model);
            await LoadWeatherAsync(model);
            return View("Index", model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var preference = await _dbContext.UserPreferences
            .SingleOrDefaultAsync(item => item.UserId == user.Id);

        if (preference is null)
        {
            preference = new UserPreference
            {
                UserId = user.Id
            };
            _dbContext.UserPreferences.Add(preference);
        }

        preference.PreferredLocation = model.PreferredLocation;
        preference.Latitude = model.Latitude;
        preference.Longitude = model.Longitude;
        preference.AlertThreshold = model.AlertThreshold;
        preference.HealthSensitivity = model.HealthSensitivity;

        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Your preferred location and alert settings were saved.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<DashboardViewModel?> CreateDashboardModelAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return null;
        }

        var preference = await _dbContext.UserPreferences
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id);

        var model = new DashboardViewModel
        {
            UserName = user.UserName ?? user.Email ?? "user",
            FullName = user.FullName,
            Email = user.Email,
            PreferredLocation = preference?.PreferredLocation ?? user.City ?? string.Empty,
            Latitude = preference?.Latitude ?? 0,
            Longitude = preference?.Longitude ?? 0,
            AlertThreshold = preference?.AlertThreshold ?? 101,
            HealthSensitivity = preference?.HealthSensitivity ?? 0,
            HasSavedPreference = preference is not null
        };

        var aqiValues = await _dbContext.AQIRecords
            .AsNoTracking()
            .Where(record => record.AQIValue.HasValue)
            .Select(record => record.AQIValue!.Value)
            .ToListAsync(HttpContext.RequestAborted);

        model.RegisteredStationCount = await _dbContext.AQIStations
            .AsNoTracking()
            .CountAsync(HttpContext.RequestAborted);
        model.AvailableAqiStationCount = await _dbContext.AQIRecords
            .AsNoTracking()
            .Where(record => record.AQIValue.HasValue)
            .Select(record => record.StationId)
            .Distinct()
            .CountAsync(HttpContext.RequestAborted);
        model.AverageAqi = aqiValues.Count == 0 ? null : (int)Math.Round(aqiValues.Average());
        model.HighestAqi = aqiValues.Count == 0 ? null : aqiValues.Max();
        model.LowestAqi = aqiValues.Count == 0 ? null : aqiValues.Min();
        model.ActiveAlertCount = await _dbContext.Alerts
            .AsNoTracking()
            .CountAsync(alert => alert.UserId == user.Id && !alert.IsRead, HttpContext.RequestAborted);

        // OpenAQ integration has been disabled; History is no longer fetched
        // model.History remains empty unless populated from database

        return model;
    }

    private async Task LoadDelhiStationsAsync(DashboardViewModel model)
    {
        var stations = await _dbContext.AQIStations
            .AsNoTracking()
            .Where(station => station.IsActive)
            .OrderBy(station => station.City)
            .ThenBy(station => station.Area)
            .ThenBy(station => station.StationName)
            .Select(station => new DelhiStationViewModel
            {
                Id = station.Id,
                Name = station.StationName,
                StationCode = station.StationCode,
                Area = station.Area,
                Locality = station.City,
                State = station.State,
                Latitude = station.Latitude,
                Longitude = station.Longitude
            })
            .ToListAsync(HttpContext.RequestAborted);

        var stationIds = stations.Select(station => station.Id).ToArray();
        var latestRecords = stationIds.Length == 0
            ? []
            : await _dbContext.AQIRecords
                .AsNoTracking()
                .Where(record => stationIds.Contains(record.StationId))
                .GroupBy(record => record.StationId)
                .Select(records => records
                    .OrderByDescending(record => record.RecordedAt)
                    .First())
                .ToListAsync(HttpContext.RequestAborted);

        var recordsByStation = latestRecords.ToDictionary(record => record.StationId);
        foreach (var station in stations)
        {
            if (recordsByStation.TryGetValue(station.Id, out var record))
            {
                station.AQIValue = record.AQIValue;
                station.PM25 = record.PM25;
                station.PM10 = record.PM10;
                station.NO2 = record.NO2;
                station.SO2 = record.SO2;
                station.CO = record.CO;
                station.O3 = record.O3;
                station.NH3 = record.NH3;
                station.RecordedAt = record.RecordedAt;
                station.DataSource = record.DataSource;
            }
        }

        var weatherTasks = stations.Select(async station =>
        {
            try
            {
                station.Weather = await _weatherClient.GetCurrentAsync(
                    station.Latitude,
                    station.Longitude);
            }
            catch (HttpRequestException)
            {
                station.Weather = null;
            }
            catch (OperationCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                station.Weather = null;
            }
        });
        await Task.WhenAll(weatherTasks);

        model.DelhiStations = stations;
        model.DelhiStationCount = stations.Count;
        model.RegisteredStationCount = stations.Count;
        model.AvailableWeatherStationCount = stations.Count(s => s.Weather is not null);
        model.DelhiStationsMessage = stations.Count == 0
            ? "No active stations are registered in the database yet. Verified station records will appear here without requiring a live reading."
            : $"Showing all {stations.Count} active station record{(stations.Count == 1 ? "" : "s")} in the database. AQI and weather are shown only when available.";
    }

    private async Task LoadWeatherAsync(DashboardViewModel model)
    {
        var latitude = model.HasSavedPreference ? model.Latitude : 28.6139;
        var longitude = model.HasSavedPreference ? model.Longitude : 77.2090;

        try
        {
            model.CurrentWeather = await _weatherClient.GetCurrentAsync(latitude, longitude);
            model.WeatherMessage = model.CurrentWeather is null
                ? "Weather data is temporarily unavailable."
                : "Current conditions from Open-Meteo.";
        }
        catch (HttpRequestException)
        {
            model.WeatherMessage = "Weather provider could not be reached.";
        }
        catch (OperationCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
        {
            model.WeatherMessage = "Weather provider timed out.";
        }
    }

    /// <summary>
    /// API endpoint for Leaflet.js map to retrieve all verified stations
    /// Returns stations with latest AQI data for marker coloring
    /// </summary>
    [HttpGet]
    [Route("api/dashboard/stations")]
    public async Task<IActionResult> GetStationsForMap()
    {
        var stations = await _dbContext.AQIStations
            .AsNoTracking()
            .Where(station => station.IsActive)
            .OrderBy(station => station.StationName)
            .Select(station => new
            {
                id = station.Id,
                name = station.StationName,
                area = station.Area,
                city = station.City,
                state = station.State,
                latitude = station.Latitude,
                longitude = station.Longitude,
                stationCode = station.StationCode,
                // Get latest AQI record for this station
                latestRecord = station.Records
                    .OrderByDescending(r => r.RecordedAt)
                    .FirstOrDefault()
            })
            .ToListAsync(HttpContext.RequestAborted);

        // Transform to include AQI category
        var stationsWithCategory = stations.Select(s => new
        {
            s.id,
            s.name,
            s.area,
            s.city,
            s.state,
            s.latitude,
            s.longitude,
            s.stationCode,
            aqiValue = s.latestRecord?.AQIValue,
            pm25 = s.latestRecord?.PM25,
            pm10 = s.latestRecord?.PM10,
            no2 = s.latestRecord?.NO2,
            so2 = s.latestRecord?.SO2,
            co = s.latestRecord?.CO,
            o3 = s.latestRecord?.O3,
            nh3 = s.latestRecord?.NH3,
            recordedAt = s.latestRecord?.RecordedAt,
            // Determine AQI category for marker color
            aqiCategory = s.latestRecord?.AQIValue switch
            {
                >= 0 and <= 50 => "good",
                >= 51 and <= 100 => "satisfactory",
                >= 101 and <= 200 => "moderate",
                >= 201 and <= 300 => "poor",
                >= 301 and <= 400 => "very-poor",
                >= 401 and <= 500 => "severe",
                _ => "unavailable"
            }
        });

        return Ok(stationsWithCategory);
    }
}