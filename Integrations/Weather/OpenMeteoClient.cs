using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace AirQualityPredictionSystem.Integrations.Weather;

/// <summary>
/// Open-Meteo API client for weather data retrieval.
/// </summary>
public class OpenMeteoClient
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private const string BaseUrl = "https://api.open-meteo.com/v1";
    private const string CacheKeyPrefix = "weather_";
    private const int CacheDurationMinutes = 30;

    public OpenMeteoClient(HttpClient httpClient, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _cache = cache;
    }

    /// <summary>
    /// Retrieves current weather for a given latitude and longitude (as OpenMeteoCurrent).
    /// </summary>
    public async Task<OpenMeteoCurrent?> GetCurrentWeatherAsync(double latitude, double longitude)
    {
        var cacheKey = $"{CacheKeyPrefix}current_{latitude:F2}_{longitude:F2}";

        if (_cache.TryGetValue(cacheKey, out OpenMeteoResponse? cached))
        {
            return cached?.Current;
        }

        try
        {
            var url = $"{BaseUrl}/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m,wind_direction_10m&timezone=auto";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var data = System.Text.Json.JsonSerializer.Deserialize<OpenMeteoResponse>(json);

            if (data?.Current != null)
            {
                _cache.Set(cacheKey, data, TimeSpan.FromMinutes(CacheDurationMinutes));
                return data.Current;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching weather: {ex.Message}");
        }

        return null;
    }

    /// <summary>
    /// Retrieves current weather as WeatherSnapshotViewModel.
    /// </summary>
    public async Task<WeatherSnapshotViewModel?> GetCurrentAsync(double latitude, double longitude)
    {
        var current = await GetCurrentWeatherAsync(latitude, longitude);
        if (current == null)
            return null;

        return new WeatherSnapshotViewModel
        {
            TemperatureCelsius = current.TemperatureCelsius,
            RelativeHumidity = current.RelativeHumidity,
            WindSpeedKph = current.WindSpeedKph,
            WindDirectionDegrees = current.WindDirection,
            WeatherCode = current.WeatherCode,
            ObservedAt = DateTime.UtcNow
        };
    }
}

public class OpenMeteoResponse
{
    [JsonPropertyName("current")]
    public OpenMeteoCurrent? Current { get; set; }
}

public class OpenMeteoCurrent
{
    [JsonPropertyName("temperature_2m")]
    public decimal? TemperatureCelsius { get; set; }

    [JsonPropertyName("relative_humidity_2m")]
    public int? RelativeHumidity { get; set; }

    [JsonPropertyName("weather_code")]
    public int? WeatherCode { get; set; }

    [JsonPropertyName("wind_speed_10m")]
    public decimal? WindSpeedKph { get; set; }

    [JsonPropertyName("wind_direction_10m")]
    public int? WindDirection { get; set; }
}

public sealed class WeatherSnapshotViewModel
{
    public decimal? TemperatureCelsius { get; set; }
    public int? RelativeHumidity { get; set; }
    public decimal? WindSpeedKph { get; set; }
    public int? WindDirectionDegrees { get; set; }
    public int? WeatherCode { get; set; }
    public DateTime? ObservedAt { get; set; }

    public string Condition => WeatherCode switch
    {
        0 => "Clear sky",
        1 or 2 or 3 => "Partly cloudy",
        45 or 48 => "Foggy",
        51 or 53 or 55 or 56 or 57 => "Drizzle",
        61 or 63 or 65 or 66 or 67 => "Rain",
        71 or 73 or 75 or 77 => "Snow",
        80 or 81 or 82 => "Rain showers",
        85 or 86 => "Snow showers",
        95 or 96 or 99 => "Thunderstorm",
        _ => "Condition unavailable"
    };

    public string WindDirection => "N";

    public string WeatherIcon => WeatherCode switch
    {
        0 => "☀️",
        1 or 2 => "🌤️",
        3 => "☁️",
        45 or 48 => "🌫️",
        51 or 53 or 55 or 56 or 57 => "🌦️",
        61 or 63 or 65 or 66 or 67 => "🌧️",
        71 or 73 or 75 or 77 => "❄️",
        80 or 81 or 82 => "🌧️",
        85 or 86 => "❄️",
        95 or 96 or 99 => "⛈️",
        _ => "🌡️"
    };
}

