using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Models;
using AirQualityPredictionSystem.Services.Implementations;
using AirQualityPredictionSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Controllers;

[Authorize]
public class AlertController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AlertService _alertService;

    public AlertController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        AlertService alertService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _alertService = alertService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? alertType, string? read)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var query = _dbContext.Alerts
            .AsNoTracking()
            .Where(alert => alert.UserId == user.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(alertType))
        {
            query = query.Where(alert => alert.AlertType == alertType);
        }

        query = read?.ToLowerInvariant() switch
        {
            "unread" => query.Where(alert => !alert.IsRead),
            "read" => query.Where(alert => alert.IsRead),
            _ => query
        };

        var alertTypes = await _dbContext.Alerts
            .AsNoTracking()
            .Where(alert => alert.UserId == user.Id)
            .Select(alert => alert.AlertType)
            .Distinct()
            .OrderBy(type => type)
            .ToListAsync();

        var alerts = await query
            .OrderByDescending(alert => alert.CreatedAt)
            .Select(alert => new AlertItemViewModel
            {
                Id = alert.Id,
                AQIValue = alert.AQIValue,
                AlertType = alert.AlertType,
                Severity = alert.Severity,
                Message = alert.Message,
                StationName = alert.Station == null ? null : alert.Station.StationName,
                IsRead = alert.IsRead,
                CreatedAt = alert.CreatedAt
            })
            .ToListAsync();

        var preference = await _dbContext.UserPreferences
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id);

        return View(new AlertsViewModel
        {
            UnreadCount = alerts.Count(alert => !alert.IsRead),
            AlertTypeFilter = alertType,
            ReadFilter = read,
            AlertTypes = alertTypes,
            NotificationsEnabled = preference?.EnableNotifications ?? true,
            Alerts = alerts
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        await _alertService.MarkAsReadAsync(id, user.Id, HttpContext.RequestAborted);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        await _alertService.MarkAllAsReadAsync(user.Id, HttpContext.RequestAborted);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        await _alertService.DeleteAsync(id, user.Id, HttpContext.RequestAborted);

        return RedirectToAction(nameof(Index));
    }
}