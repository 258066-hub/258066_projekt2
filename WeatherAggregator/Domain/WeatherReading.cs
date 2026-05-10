namespace WeatherAggregator.Domain;

public sealed record WeatherReading(
    string ProviderName,
    string City,
    double TemperatureCelsius,
    double? HumidityPercent,
    double? WindKph,
    DateTimeOffset FetchedAt);
