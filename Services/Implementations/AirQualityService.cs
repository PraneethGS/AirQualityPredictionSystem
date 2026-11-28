using AirQualityPredictionSystem.Data;
using AirQualityPredictionSystem.Integrations.AirQuality;
using AirQualityPredictionSystem.Models;
using AirQualityPredictionSystem.Services.Interfaces;
using AirQualityPredictionSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AirQualityPredictionSystem.Services.Implementations;

public sealed class AirQualityService : IAirQualityService
{
    private const string DataSource = "OpenAQ v3";
    private readonly ApplicationDbContext _dbContext;
    private readonly IAirQualityApiClient _apiClient;

    public AirQualityService(ApplicationDbContext dbContext, IAirQualityApiClient apiClient)
    {
        _dbContext = dbContext;
        _apiClient = apiClient;
    }

    public async Task<AirQualitySnapshotViewModel?> GetAndStoreCurrentAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var location = await _apiClient.FindNearestLocationAsync(latitude, longitude, cancellationToken);
        if (location is null || location.Coordinates is null)
        {
            return null;
        }

        var latestMeasurements = await _apiClient.GetLatestMeasurementsAsync(location.Id, cancellationToken);
        if (latestMeasurements.Count == 0)
        {
            return null;
        }

        var parameterNames = location.Sensors
            .Where(sensor => sensor.Parameter is not null)
            .ToDictionary(
                sensor => sensor.Id,
                sensor => NormalizeParameterName(sensor.Parameter!.Name));

        var snapshot = new AirQualitySnapshotViewModel
        {
            StationName = location.Name ?? $"OpenAQ station {location.Id}",
            LocationName = location.Locality ?? location.Name ?? "Nearest OpenAQ station",
            DataSource = DataSource
        };

        DateTime? latestTimestamp = null;
        foreach (var measurement in latestMeasurements)
        {
            var sensorId = measurement.SensorId ?? measurement.SensorsId;
            if (!sensorId.HasValue || !parameterNames.TryGetValue(sensorId.Value, out var parameterName))
            {
                continue;
            }

            switch (parameterName)
            {
                case "pm25":
                    snapshot.PM25 = measurement.Value;
                    break;
                case "pm10":
                    snapshot.PM10 = measurement.Value;
                    break;
                case "no2":
                    snapshot.NO2 = measurement.Value;
                    break;
                case "so2":
                    snapshot.SO2 = measurement.Value;
                    break;
                case "co":
                    snapshot.CO = measurement.Value;
                    break;
                case "o3":
                    snapshot.O3 = measurement.Value;
                    break;
                case "nh3":
                    snapshot.NH3 = measurement.Value;
                    break;
            }

            if (measurement.DateTime?.Utc is { } timestamp &&
                (latestTimestamp is null || timestamp > latestTimestamp))
            {
                latestTimestamp = timestamp;
            }
        }

        if (!snapshot.HasMeasurements)
        {
            return null;
        }

        snapshot.RecordedAt = latestTimestamp;

        var stationName = snapshot.StationName;
        var city = snapshot.LocationName;
        var station = await _dbContext.AQIStations
            .SingleOrDefaultAsync(item => item.City == city && item.StationName == stationName, cancellationToken);

        if (station is null)
        {
            station = new AQIStation
            {
                StationName = stationName,
                City = city,
                Latitude = location.Coordinates.Latitude,
                Longitude = location.Coordinates.Longitude,
                IsActive = true
            };
            _dbContext.AQIStations.Add(station);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var recordedAt = snapshot.RecordedAt ?? DateTime.UtcNow;
        var record = await _dbContext.AQIRecords
            .SingleOrDefaultAsync(item =>
                item.StationId == station.Id &&
                item.RecordedAt == recordedAt &&
                item.DataSource == DataSource,
                cancellationToken);

        if (record is null)
        {
            record = new AQIRecord
            {
                StationId = station.Id,
                RecordedAt = recordedAt,
                DataSource = DataSource,
                AQIValue = null
            };
            _dbContext.AQIRecords.Add(record);
        }

        record.PM25 = snapshot.PM25;
        record.PM10 = snapshot.PM10;
        record.NO2 = snapshot.NO2;
        record.SO2 = snapshot.SO2;
        record.CO = snapshot.CO;
        record.O3 = snapshot.O3;
        record.NH3 = snapshot.NH3;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return snapshot;
    }

    public async Task<IReadOnlyList<AirQualityHistoryPointViewModel>> GetHistoryAsync(
        double latitude,
        double longitude,
        int hours = 24,
        CancellationToken cancellationToken = default)
    {
        var stations = await _dbContext.AQIStations
            .AsNoTracking()
            .Where(station => station.IsActive)
            .ToListAsync(cancellationToken);

        var nearestStation = stations
            .OrderBy(station => DistanceSquared(latitude, longitude, station.Latitude, station.Longitude))
            .FirstOrDefault();

        if (nearestStation is null)
        {
            return [];
        }

        var cutoff = DateTime.UtcNow.AddHours(-Math.Abs(hours));
        return await _dbContext.AQIRecords
            .AsNoTracking()
            .Where(record => record.StationId == nearestStation.Id && record.RecordedAt >= cutoff)
            .OrderBy(record => record.RecordedAt)
            .Select(record => new AirQualityHistoryPointViewModel
            {
                RecordedAt = record.RecordedAt,
                AQIValue = record.AQIValue,
                PM25 = record.PM25,
                PM10 = record.PM10
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DelhiStationViewModel>> GetDelhiStationsAsync(CancellationToken cancellationToken = default)
    {
        const double delhiLatitude = 28.6139;
        const double delhiLongitude = 77.2090;
        const int requestedStationLimit = 36;

        var locations = await _apiClient.GetLocationsAsync(
            delhiLatitude,
            delhiLongitude,
            radiusMeters: 25000,
            limit: requestedStationLimit,
            cancellationToken);

        var stations = new List<DelhiStationViewModel>();
        foreach (var location in locations.Where(item => item.Coordinates is not null).Take(requestedStationLimit))
        {
            var measurements = await _apiClient.GetLatestMeasurementsAsync(location.Id, cancellationToken);
            var parameterNames = location.Sensors
                .Where(sensor => sensor.Parameter is not null)
                .GroupBy(sensor => sensor.Id)
                .ToDictionary(group => group.Key, group => NormalizeParameterName(group.First().Parameter!.Name));

            var station = new DelhiStationViewModel
            {
                Id = location.Id,
                Name = location.Name ?? $"OpenAQ station {location.Id}",
                StationCode = $"OpenAQ:{location.Id}",
                Area = location.Locality,
                Locality = location.Locality ?? "Delhi",
                Latitude = location.Coordinates!.Latitude,
                Longitude = location.Coordinates.Longitude,
                DataSource = DataSource
            };

            foreach (var measurement in measurements)
            {
                var sensorId = measurement.SensorId ?? measurement.SensorsId;
                if (!sensorId.HasValue || !parameterNames.TryGetValue(sensorId.Value, out var parameterName))
                {
                    continue;
                }

                switch (parameterName)
                {
                    case "pm25": station.PM25 = measurement.Value; break;
                    case "pm10": station.PM10 = measurement.Value; break;
                    case "no2": station.NO2 = measurement.Value; break;
                    case "so2": station.SO2 = measurement.Value; break;
                    case "co": station.CO = measurement.Value; break;
                    case "o3": station.O3 = measurement.Value; break;
                    case "nh3": station.NH3 = measurement.Value; break;
                }

                if (measurement.DateTime?.Utc is { } timestamp &&
                    (station.RecordedAt is null || timestamp > station.RecordedAt))
                {
                    station.RecordedAt = timestamp;
                }
            }

            stations.Add(station);
        }

        return stations;
    }

    public async Task<int> SynchronizeDelhiStationsAsync(CancellationToken cancellationToken = default)
    {
        var stations = await GetDelhiStationsAsync(cancellationToken);
        if (stations.Count == 0)
        {
            return 0;
        }

        var stationCodes = stations
            .Where(station => station.StationCode is not null)
            .Select(station => station.StationCode!)
            .ToArray();
        var existingStations = await _dbContext.AQIStations
            .ToListAsync(cancellationToken);
        var existingByCode = existingStations
            .Where(station => station.StationCode is not null)
            .ToDictionary(station => station.StationCode!);

        foreach (var station in stations)
        {
            if (station.StationCode is null)
            {
                continue;
            }

            if (!existingByCode.TryGetValue(station.StationCode, out var entity))
            {
                entity = existingStations.FirstOrDefault(existing =>
                    existing.StationName == station.Name && existing.City == station.Locality);
            }

            if (entity is null)
            {
                entity = new AQIStation
                {
                    StationCode = station.StationCode,
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.AQIStations.Add(entity);
                existingByCode[station.StationCode] = entity;
            }
            else
            {
                entity.StationCode = station.StationCode;
                existingByCode[station.StationCode] = entity;
            }

            entity.StationName = station.Name;
            entity.Area = station.Area;
            entity.City = station.Locality;
            entity.Latitude = station.Latitude;
            entity.Longitude = station.Longitude;
            entity.IsActive = true;

            if (station.RecordedAt is null || station.PrimaryReading is null)
            {
                continue;
            }

            var record = await _dbContext.AQIRecords.SingleOrDefaultAsync(item =>
                item.StationId == entity.Id &&
                item.RecordedAt == station.RecordedAt.Value &&
                item.DataSource == DataSource, cancellationToken);

            if (record is null)
            {
                record = new AQIRecord
                {
                    Station = entity,
                    RecordedAt = station.RecordedAt.Value,
                    DataSource = DataSource
                };
                _dbContext.AQIRecords.Add(record);
            }

            record.AQIValue = station.AQIValue;
            record.PM25 = station.PM25;
            record.PM10 = station.PM10;
            record.NO2 = station.NO2;
            record.SO2 = station.SO2;
            record.CO = station.CO;
            record.O3 = station.O3;
            record.NH3 = station.NH3;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return stations.Count;
    }

    private static double DistanceSquared(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        var latitudeDifference = latitude1 - latitude2;
        var longitudeDifference = longitude1 - longitude2;
        return latitudeDifference * latitudeDifference + longitudeDifference * longitudeDifference;
    }

    private static string NormalizeParameterName(string? parameterName)
    {
        return parameterName?.Trim().ToLowerInvariant() switch
        {
            "pm2.5" or "pm25" => "pm25",
            "pm10" => "pm10",
            "no2" => "no2",
            "so2" => "so2",
            "co" => "co",
            "o3" or "ozone" => "o3",
            "nh3" or "ammonia" => "nh3",
            _ => string.Empty
        };
    }
}