using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WeatherAggregator.Domain;
using WeatherAggregator.Exceptions;

namespace WeatherAggregator.Providers;

public sealed class OpenMeteoProvider : IWeatherProvider
{
    public string Name => "Open-Meteo";

    private readonly HttpClient _http;

    public OpenMeteoProvider(HttpClient http)
    {
        _http = http;
    }

    public async Task<WeatherReading> GetCurrentAsync(string city, CancellationToken ct)
    {
        try
        {
            var (lat, lon, resolvedName) = await GeocodeAsync(city, ct).ConfigureAwait(false);

            var url = $"https://api.open-meteo.com/v1/forecast" +
                      $"?latitude={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}" +
                      $"&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}" +
                      $"&current=temperature_2m,relative_humidity_2m,wind_speed_10m" +
                      $"&wind_speed_unit=kmh";

            using var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            var doc = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct).ConfigureAwait(false);
            var current = doc.GetProperty("current");
            var temp = current.GetProperty("temperature_2m").GetDouble();
            var humidity = current.TryGetProperty("relative_humidity_2m", out var h) ? h.GetDouble() : (double?)null;
            var wind = current.TryGetProperty("wind_speed_10m", out var w) ? w.GetDouble() : (double?)null;

            return new WeatherReading(Name, resolvedName, temp, humidity, wind, DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException) { throw; }
        catch (CityNotFoundException) { throw; }
        catch (HttpRequestException ex)
        {
            throw new WeatherProviderException(Name, $"HTTP error: {ex.Message}", ex);
        }
        catch (JsonException ex)
        {
            throw new WeatherProviderException(Name, "Invalid JSON response.", ex);
        }
        catch (Exception ex) when (ex is not WeatherProviderException)
        {
            throw new WeatherProviderException(Name, $"Unexpected error: {ex.Message}", ex);
        }
    }

    private async Task<(double lat, double lon, string name)> GeocodeAsync(string city, CancellationToken ct)
    {
        var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(city)}&count=1&language=en&format=json";
        using var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        var doc = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct).ConfigureAwait(false);
        if (!doc.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array || results.GetArrayLength() == 0)
            throw new CityNotFoundException(Name, city);

        var first = results[0];
        return (
            first.GetProperty("latitude").GetDouble(),
            first.GetProperty("longitude").GetDouble(),
            first.GetProperty("name").GetString() ?? city);
    }
}
