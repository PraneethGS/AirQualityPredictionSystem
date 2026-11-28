using AirQualityPredictionSystem.ViewModels;

namespace AirQualityPredictionSystem.Services.Interfaces;

public interface IAirQualityService
{
    Task<AirQualitySnapshotViewModel?> GetAndStoreCurrentAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AirQualityHistoryPointViewModel>> GetHistoryAsync(
        double latitude,
        double longitude,
        int hours = 24,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DelhiStationViewModel>> GetDelhiStationsAsync(
        CancellationToken cancellationToken = default);

    Task<int> SynchronizeDelhiStationsAsync(
        CancellationToken cancellationToken = default);
}