using WeatherAggregator.Domain;

namespace WeatherAggregator.Providers;

public interface IWeatherProvider
{
    string Name { get; }
    Task<WeatherReading> GetCurrentAsync(string city, CancellationToken cancellationToken);
}
