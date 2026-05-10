using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WeatherAggregator.Domain;
using WeatherAggregator.Exceptions;

namespace WeatherAggregator.Providers;

public sealed class WttrInProvider : IWeatherProvider
{
    public string Name => "wttr.in";

    private readonly HttpClient _http;

    public WttrInProvider(HttpClient http)
    {
        _http = http;
    }

    public async Task<WeatherReading> GetCurrentAsync(string city, CancellationToken ct)
    {
        try
        {
            var url = $"https://wttr.in/{Uri.EscapeDataString(city)}?format=j1";
            using var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);

            if (resp.StatusCode == HttpStatusCode.NotFound)
                throw new CityNotFoundException(Name, city);

            resp.EnsureSuccessStatusCode();

            var doc = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct).ConfigureAwait(false);

            var current = doc.GetProperty("current_condition")[0];
            var temp = double.Parse(current.GetProperty("temp_C").GetString()!, CultureInfo.InvariantCulture);
            var humidity = double.Parse(current.GetProperty("humidity").GetString()!, CultureInfo.InvariantCulture);
            var windKph = double.Parse(current.GetProperty("windspeedKmph").GetString()!, CultureInfo.InvariantCulture);

            var resolvedCity = city;
            if (doc.TryGetProperty("nearest_area", out var areas) && areas.ValueKind == JsonValueKind.Array && areas.GetArrayLength() > 0)
            {
                var areaName = areas[0].GetProperty("areaName");
                if (areaName.ValueKind == JsonValueKind.Array && areaName.GetArrayLength() > 0)
                    resolvedCity = areaName[0].GetProperty("value").GetString() ?? city;
            }

            return new WeatherReading(Name, resolvedCity, temp, humidity, windKph, DateTimeOffset.UtcNow);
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
        catch (FormatException ex)
        {
            throw new WeatherProviderException(Name, "Could not parse numeric field.", ex);
        }
        catch (Exception ex) when (ex is not WeatherProviderException)
        {
            throw new WeatherProviderException(Name, $"Unexpected error: {ex.Message}", ex);
        }
    }
}
