namespace AirQualityPredictionSystem.Configuration;

public class OpenAqSettings
{
    public const string SectionName = "OpenAQ";

    public string BaseUrl { get; set; } = "https://api.openaq.org/v3/";
    public int SearchRadiusMeters { get; set; } = 25000;
    public int ResultLimit { get; set; } = 10;
}