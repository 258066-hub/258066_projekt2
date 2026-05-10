using WeatherAggregator.Domain;
using WeatherAggregator.Exceptions;
using WeatherAggregator.Providers;

namespace WeatherAggregator.Services;

public sealed class WeatherAggregatorService : IWeatherAggregatorService
{
    private readonly IReadOnlyList<IWeatherProvider> _providers;

    public WeatherAggregatorService(IEnumerable<IWeatherProvider> providers)
    {
        _providers = providers?.ToList() ?? throw new ArgumentNullException(nameof(providers));
        if (_providers.Count == 0)
            throw new ArgumentException("At least one provider must be supplied.", nameof(providers));
    }

    public async Task<AggregatedWeather> GetForCityAsync(string city, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("City must not be empty.", nameof(city));

        var tasks = _providers
            .Select(p => (Provider: p, Task: p.GetCurrentAsync(city, ct)))
            .ToList();

        try
        {
            await Task.WhenAll(tasks.Select(t => t.Task)).ConfigureAwait(false);
        }
        catch
        {
            if (ct.IsCancellationRequested) throw;
        }

        var readings = new List<WeatherReading>();
        var failures = new List<ProviderFailure>();

        foreach (var (provider, task) in tasks)
        {
            if (task.IsCompletedSuccessfully)
            {
                readings.Add(task.Result);
            }
            else if (task.IsCanceled)
            {
                failures.Add(new ProviderFailure(provider.Name, "Cancelled."));
            }
            else if (task.IsFaulted)
            {
                var ex = task.Exception?.GetBaseException();
                failures.Add(new ProviderFailure(provider.Name, ex?.Message ?? "Unknown error."));
            }
        }

        if (readings.Count == 0)
        {
            var combined = string.Join("; ", failures.Select(f => $"{f.ProviderName}: {f.Reason}"));
            throw new AggregateException(
                $"All providers failed for city '{city}'. {combined}",
                tasks.Where(t => t.Task.IsFaulted).Select(t => t.Task.Exception!.GetBaseException()));
        }

        var ordered = readings.OrderBy(r => r.TemperatureCelsius).ToList();
        var min = ordered.First();
        var max = ordered.Last();
        var avg = readings.Average(r => r.TemperatureCelsius);
        var humidities = readings.Where(r => r.HumidityPercent.HasValue).Select(r => r.HumidityPercent!.Value).ToList();
        var winds = readings.Where(r => r.WindKph.HasValue).Select(r => r.WindKph!.Value).ToList();

        return new AggregatedWeather(
            City: readings[0].City,
            Readings: ordered,
            Failures: failures,
            AverageTempC: avg,
            MinTempC: min.TemperatureCelsius,
            MinTempProvider: min.ProviderName,
            MaxTempC: max.TemperatureCelsius,
            MaxTempProvider: max.ProviderName,
            TempSpreadC: max.TemperatureCelsius - min.TemperatureCelsius,
            AverageHumidity: humidities.Count > 0 ? humidities.Average() : (double?)null,
            AverageWindKph: winds.Count > 0 ? winds.Average() : (double?)null);
    }

    public async Task<IReadOnlyList<AggregatedWeather>> GetForCitiesAsync(IEnumerable<string> cities, CancellationToken ct)
    {
        var cityList = cities?.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            ?? throw new ArgumentNullException(nameof(cities));

        if (cityList.Count == 0)
            throw new ArgumentException("At least one city is required.", nameof(cities));

        var tasks = cityList.Select(async c =>
        {
            try { return (City: c, Result: (AggregatedWeather?)await GetForCityAsync(c, ct).ConfigureAwait(false), Error: (Exception?)null); }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { return (City: c, Result: (AggregatedWeather?)null, Error: (Exception?)ex); }
        }).ToList();

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);

        var aggregated = new List<AggregatedWeather>();
        foreach (var r in results)
        {
            if (r.Result is not null)
                aggregated.Add(r.Result);
            else
                Console.Error.WriteLine($"[!] {r.City}: {r.Error?.Message}");
        }
        return aggregated;
    }
}
