namespace AirQualityPredictionSystem.Integrations.AirQuality;

public sealed class AirQualityProviderException : Exception
{
    public AirQualityProviderException(string message)
        : base(message)
    {
    }

    public AirQualityProviderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}