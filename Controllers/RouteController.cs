using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Models;
using AirQualityPredictionSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Controllers;

[Authorize]
public class RouteController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public RouteController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new RoutePageViewModel();
        await LoadStationsAsync(model);
        await LoadHistoryAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Plan(RoutePageViewModel model)
    {
        if (model.SourceStationId.HasValue || model.DestinationStationId.HasValue)
        {
            var stationIds = new[] { model.SourceStationId, model.DestinationStationId }
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToArray();
            var stations = await _dbContext.AQIStations
                .AsNoTracking()
                .Where(station => stationIds.Contains(station.Id) && station.IsActive)
                .ToListAsync();

            if (model.SourceStationId.HasValue)
            {
                var source = stations.SingleOrDefault(station => station.Id == model.SourceStationId.Value);
                if (source is null)
                {
                    ModelState.AddModelError(nameof(model.SourceStationId), "The selected starting station is not available.");
                }
                else
                {
                    model.SourceLocation = source.StationName;
                }
            }

            if (model.DestinationStationId.HasValue)
            {
                var destination = stations.SingleOrDefault(station => station.Id == model.DestinationStationId.Value);
                if (destination is null)
                {
                    ModelState.AddModelError(nameof(model.DestinationStationId), "The selected destination station is not available.");
                }
                else
                {
                    model.DestinationLocation = destination.StationName;
                }
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadStationsAsync(model);
            await LoadHistoryAsync(model);
            return View("Index", model);
        }

        model.StatusMessage = "No route was calculated. A live routing provider is not configured, so the map shows only a location preview and no distance, travel time, or pollution exposure has been invented.";
        await LoadStationsAsync(model);
        await LoadHistoryAsync(model);
        return View("Index", model);
    }

    private async Task LoadStationsAsync(RoutePageViewModel model)
    {
        model.Stations = await _dbContext.AQIStations
            .AsNoTracking()
            .Where(station => station.IsActive)
            .OrderBy(station => station.City)
            .ThenBy(station => station.StationName)
            .Select(station => new RouteStationOptionViewModel
            {
                Id = station.Id,
                StationName = station.StationName,
                Area = station.Area,
                City = station.City,
                Latitude = station.Latitude,
                Longitude = station.Longitude
            })
            .ToListAsync();
    }

    private async Task LoadHistoryAsync(RoutePageViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return;
        }

        model.History = await _dbContext.RouteHistories
            .AsNoTracking()
            .Where(route => route.UserId == user.Id)
            .OrderByDescending(route => route.CreatedAt)
            .Select(route => new RouteHistoryItemViewModel
            {
                SourceLocation = route.SourceLocation,
                DestinationLocation = route.DestinationLocation,
                Distance = route.Distance,
                EstimatedDuration = route.EstimatedDuration,
                PollutionScore = route.PollutionScore,
                RouteType = route.RouteType,
                CreatedAt = route.CreatedAt
            })
            .ToListAsync();
    }

    /// <summary>
    /// API endpoint for route map to retrieve all verified stations
    /// Returns stations for dropdown selection and map display
    /// </summary>
    [HttpGet]
    [Route("api/route/stations")]
    public async Task<IActionResult> GetStationsForRouteMap()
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