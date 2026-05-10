using WeatherAggregator.Domain;

namespace WeatherAggregator.Services;

public interface IWeatherAggregatorService
{
    Task<AggregatedWeather> GetForCityAsync(string city, CancellationToken cancellationToken);
    Task<IReadOnlyList<AggregatedWeather>> GetForCitiesAsync(IEnumerable<string> cities, CancellationToken cancellationToken);
}
