using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Models;
using AirQualityPredictionSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await CreateModelAsync();
        return model is null ? Challenge() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            model.Email = user.Email ?? string.Empty;
            model.MemberSince = user.CreatedAt;
            return View("Index", model);
        }

        user.FullName = model.FullName;
        user.City = model.City;
        user.State = model.State;
        user.Country = model.Country;

        var preference = await _dbContext.UserPreferences.SingleOrDefaultAsync(item => item.UserId == user.Id);
        if (preference is null)
        {
            preference = new UserPreference { UserId = user.Id };
            _dbContext.UserPreferences.Add(preference);
        }

        preference.PreferredLocation = model.PreferredLocation;
        preference.Latitude = model.Latitude;
        preference.Longitude = model.Longitude;
        preference.AlertThreshold = model.AlertThreshold;
        preference.HealthSensitivity = model.HealthSensitivity;
        preference.PM25AlertThreshold = model.PM25AlertThreshold;
        preference.PM10AlertThreshold = model.PM10AlertThreshold;
        preference.EnableNotifications = model.EnableNotifications;
        preference.AlertFrequency = model.AlertFrequency;

        await _dbContext.SaveChangesAsync();
        TempData["ProfileMessage"] = "Your profile and air-quality preferences were updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProfileViewModel?> CreateModelAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return null;
        }

        var preference = await _dbContext.UserPreferences.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == user.Id);
        var savedSearchCount = await _dbContext.RouteHistories.CountAsync(route => route.UserId == user.Id);
        var savedRouteCount = await _dbContext.SavedRoutes.CountAsync(route => route.UserId == user.Id);
        var alertCount = await _dbContext.Alerts.CountAsync(alert => alert.UserId == user.Id);
        var unreadAlertCount = await _dbContext.Alerts.CountAsync(alert => alert.UserId == user.Id && !alert.IsRead);

        return new ProfileViewModel
        {
            FullName = user.FullName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            City = user.City,
            State = user.State,
            Country = user.Country,
            PreferredLocation = preference?.PreferredLocation ?? user.City ?? string.Empty,
            AlertThreshold = preference?.AlertThreshold ?? 101,
            HealthSensitivity = preference?.HealthSensitivity ?? 0,
            Latitude = preference?.Latitude ?? 0,
            Longitude = preference?.Longitude ?? 0,
            MemberSince = user.CreatedAt,
            SavedSearchCount = savedSearchCount + savedRouteCount,
            AlertCount = alertCount,
            UnreadAlertCount = unreadAlertCount,
            PM25AlertThreshold = preference?.PM25AlertThreshold,
            PM10AlertThreshold = preference?.PM10AlertThreshold,
            EnableNotifications = preference?.EnableNotifications ?? true,
            AlertFrequency = preference?.AlertFrequency ?? "Immediate",
            StatusMessage = TempData["ProfileMessage"] as string
        };
    }
}