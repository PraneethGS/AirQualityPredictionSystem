using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Integrations.AirQuality;
using AirQualityPredictionSystem.Models;
using AirQualityPredictionSystem.Services.Interfaces;
using AirQualityPredictionSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AirQualityPredictionSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAirQualityService _airQualityService;

        public HomeController(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager,
            IAirQualityService airQualityService)
        {
            _dbContext = dbContext;
            _userManager = userManager;
            _airQualityService = airQualityService;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                MonitoringStationCount = await _dbContext.AQIStations.CountAsync(station => station.IsActive),
                MeasurementCount = await _dbContext.AQIRecords.CountAsync()
            };

            return View(model);
        }

        [Authorize]
        public async Task<IActionResult> Welcome()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            var preference = await _dbContext.UserPreferences.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == user.Id);
            var model = new WelcomeViewModel
            {
                DisplayName = user.FullName?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? user.UserName ?? "there",
                LocationName = preference?.PreferredLocation ?? user.City ?? "your preferred location",
                HasSavedLocation = preference is not null
            };
            model.CanRefresh = preference is not null;

            if (preference is null)
            {
                model.ProviderMessage = "Save your preferred location from the Dashboard to load live OpenAQ measurements.";
                return View(model);
            }

            try
            {
                model.CurrentAirQuality = await _airQualityService.GetAndStoreCurrentAsync(
                    preference.Latitude,
                    preference.Longitude,
                    HttpContext.RequestAborted);

                if (model.CurrentAirQuality is null)
                {
                    model.ProviderMessage = "OpenAQ did not return pollutant measurements for this location.";
                    model.AqiStatus = "No verified reading available";
                }
                else
                {
                    model.LocationName = model.CurrentAirQuality.LocationName;
                    model.AqiStatus = model.CurrentAirQuality.AQIValue is null
                        ? "AQI not provided by OpenAQ"
                        : "Verified provider value";
                    model.LatestMeasurement = model.CurrentAirQuality.RecordedAt?.ToLocalTime().ToString("f");
                    model.ProviderMessage = $"Live measurements from {model.CurrentAirQuality.StationName}.";
                }
            }
            catch (AirQualityProviderException exception)
            {
                model.ProviderMessage = exception.Message;
                model.AqiStatus = "Provider unavailable";
            }

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
