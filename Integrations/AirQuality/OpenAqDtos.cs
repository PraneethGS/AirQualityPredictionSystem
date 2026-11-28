using System.Text.Json.Serialization;

namespace AirQualityPredictionSystem.Integrations.AirQuality;

public sealed class OpenAqLocationsResponse
{
    [JsonPropertyName("results")]
    public List<OpenAqLocationDto> Results { get; set; } = [];
}

public sealed class OpenAqLocationDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("locality")]
    public string? Locality { get; set; }

    [JsonPropertyName("country")]
    public OpenAqCountryDto? Country { get; set; }

    [JsonPropertyName("coordinates")]
    public OpenAqCoordinatesDto? Coordinates { get; set; }

    [JsonPropertyName("sensors")]
    public List<OpenAqSensorDto> Sensors { get; set; } = [];
}

public sealed class OpenAqCountryDto
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }
}

public sealed class OpenAqCoordinatesDto
{
    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }
}

public sealed class OpenAqSensorDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("parameter")]
    public OpenAqParameterDto? Parameter { get; set; }
}

public sealed class OpenAqParameterDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("units")]
    public string? Units { get; set; }
}

public sealed class OpenAqLatestResponse
{
    [JsonPropertyName("results")]
    public List<OpenAqLatestMeasurementDto> Results { get; set; } = [];
}

public sealed class OpenAqLatestMeasurementDto
{
    [JsonPropertyName("value")]
    public decimal Value { get; set; }

    [JsonPropertyName("datetime")]
    public OpenAqDateTimeDto? DateTime { get; set; }

    [JsonPropertyName("parameterId")]
    public int? ParameterId { get; set; }

    [JsonPropertyName("sensorId")]
    public int? SensorId { get; set; }

    [JsonPropertyName("sensorsId")]
    public int? SensorsId { get; set; }
}

public sealed class OpenAqDateTimeDto
{
    [JsonPropertyName("utc")]
    public DateTime? Utc { get; set; }
}