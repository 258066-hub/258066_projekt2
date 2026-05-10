namespace WeatherAggregator.Domain;

public sealed record ProviderFailure(string ProviderName, string Reason);

public sealed record AggregatedWeather(
    string City,
    IReadOnlyList<WeatherReading> Readings,
    IReadOnlyList<ProviderFailure> Failures,
    double AverageTempC,
    double MinTempC,
    string MinTempProvider,
    double MaxTempC,
    string MaxTempProvider,
    double TempSpreadC,
    double? AverageHumidity,
    double? AverageWindKph)
{
    public bool HasAnyData => Readings.Count > 0;
}
