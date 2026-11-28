using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using AirQualityPredictionSystem.Configuration;
using Microsoft.Extensions.Options;

namespace AirQualityPredictionSystem.Integrations.AirQuality;

public sealed class OpenAqApiClient : IAirQualityApiClient
{
    private const string ApiKeyHeaderName = "X-API-Key";
    private readonly HttpClient _httpClient;
    private readonly OpenAqSettings _settings;
    private readonly ILogger<OpenAqApiClient> _logger;
    private readonly IConfiguration _configuration;

    public OpenAqApiClient(
        HttpClient httpClient,
        IOptions<OpenAqSettings> settings,
        IConfiguration configuration,
        ILogger<OpenAqApiClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<OpenAqLocationDto?> FindNearestLocationAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var query = $"locations?coordinates={latitude.ToString(CultureInfo.InvariantCulture)},{longitude.ToString(CultureInfo.InvariantCulture)}&radius={_settings.SearchRadiusMeters}&limit={_settings.ResultLimit}&order_by=distance";
        var response = await SendAsync<OpenAqLocationsResponse>(query, cancellationToken);
        return response.Results.FirstOrDefault();
    }

    public async Task<IReadOnlyList<OpenAqLocationDto>> GetLocationsAsync(
        double latitude,
        double longitude,
        int radiusMeters,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = $"locations?coordinates={latitude.ToString(CultureInfo.InvariantCulture)},{longitude.ToString(CultureInfo.InvariantCulture)}&radius={radiusMeters}&limit={limit}&order_by=distance";
        var response = await SendAsync<OpenAqLocationsResponse>(query, cancellationToken);
        return response.Results;
    }

    public async Task<IReadOnlyList<OpenAqLatestMeasurementDto>> GetLatestMeasurementsAsync(
        int locationId,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync<OpenAqLatestResponse>($"locations/{locationId}/latest", cancellationToken);
        return response.Results;
    }

    private async Task<T> SendAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        var apiKey = _configuration["OpenAQ:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new AirQualityProviderException(
                "The OpenAQ API key is not configured. Add it using the OpenAQ:ApiKey user secret.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        request.Headers.Add(ApiKeyHeaderName, apiKey);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return result ?? throw new AirQualityProviderException("OpenAQ returned an empty response.");
            }

            var message = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "OpenAQ rejected the API key.",
                HttpStatusCode.TooManyRequests => "OpenAQ rate limit reached. Please try again later.",
                _ => $"OpenAQ returned HTTP {(int)response.StatusCode}."
            };

            _logger.LogWarning("OpenAQ request {RelativeUrl} failed with status {StatusCode}.", relativeUrl, response.StatusCode);
            throw new AirQualityProviderException(message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AirQualityProviderException("The OpenAQ request timed out.");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "The OpenAQ request {RelativeUrl} failed.", relativeUrl);
            throw new AirQualityProviderException("OpenAQ could not be reached.", exception);
        }
    }
}