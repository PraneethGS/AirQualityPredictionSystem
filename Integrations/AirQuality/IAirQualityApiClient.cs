namespace AirQualityPredictionSystem.Integrations.AirQuality;

public interface IAirQualityApiClient
{
    Task<IReadOnlyList<OpenAqLocationDto>> GetLocationsAsync(
        double latitude,
        double longitude,
        int radiusMeters,
        int limit,
        CancellationToken cancellationToken = default);

    Task<OpenAqLocationDto?> FindNearestLocationAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpenAqLatestMeasurementDto>> GetLatestMeasurementsAsync(
        int locationId,
        CancellationToken cancellationToken = default);
}