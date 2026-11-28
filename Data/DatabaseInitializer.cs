using AirQualityPredictionSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Data;

public sealed class DatabaseInitializer
{
    private static readonly string[] Roles = ["Admin", "User"];

    private readonly ApplicationDbContext _dbContext;
    private readonly RoleManager<IdentityRole> _roleManager;

    public DatabaseInitializer(
        ApplicationDbContext dbContext,
        RoleManager<IdentityRole> roleManager)
    {
        _dbContext = dbContext;
        _roleManager = roleManager;
    }

    public async Task InitializeAsync(
        IEnumerable<AQIStation>? verifiedStations = null,
        CancellationToken cancellationToken = default)
    {
        await EnsureRolesAsync(cancellationToken);

        if (verifiedStations is not null)
        {
            await SeedVerifiedStationsAsync(verifiedStations, cancellationToken);
        }
    }

    private async Task EnsureRolesAsync(CancellationToken cancellationToken)
    {
        foreach (var role in Roles)
        {
            if (await _roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await _roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create the '{role}' role: {string.Join(", ", result.Errors.Select(error => error.Description))}");
            }
        }
    }

    private async Task SeedVerifiedStationsAsync(
        IEnumerable<AQIStation> verifiedStations,
        CancellationToken cancellationToken)
    {
        var stations = verifiedStations.ToList();
        if (stations.Count == 0)
        {
            return;
        }

        var existingStations = await _dbContext.AQIStations
            .ToListAsync(cancellationToken);

        foreach (var station in stations)
        {
            var existingStation = station.StationCode is null
                ? existingStations.FirstOrDefault(existing =>
                    existing.City == station.City && existing.StationName == station.StationName)
                : existingStations.FirstOrDefault(existing =>
                    existing.StationCode == station.StationCode);

            if (existingStation is null)
            {
                _dbContext.AQIStations.Add(station);
                existingStations.Add(station);
                continue;
            }

            existingStation.StationName = station.StationName;
            existingStation.StationCode = station.StationCode;
            existingStation.Area = station.Area;
            existingStation.City = station.City;
            existingStation.State = station.State;
            existingStation.Latitude = station.Latitude;
            existingStation.Longitude = station.Longitude;
            existingStation.IsActive = station.IsActive;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
