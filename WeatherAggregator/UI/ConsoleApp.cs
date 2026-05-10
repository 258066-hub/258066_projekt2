using System.Globalization;
using WeatherAggregator.Domain;
using WeatherAggregator.Services;

namespace WeatherAggregator.UI;

public sealed class ConsoleApp
{
    private readonly IWeatherAggregatorService _service;

    public ConsoleApp(IWeatherAggregatorService service)
    {
        _service = service;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        Console.WriteLine("=== Weather Aggregator ===");
        Console.WriteLine("Zadaj jedno alebo viac miest (oddeľ čiarkou). 'exit' pre koniec.");
        Console.WriteLine();

        while (!ct.IsCancellationRequested)
        {
            Console.Write("> ");
            var input = Console.ReadLine();
            if (input is null) break;
            input = input.Trim();
            if (input.Length == 0) continue;
            if (string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase)) break;

            var cities = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            try
            {
                ValidateCities(cities);

                using var requestCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                requestCts.CancelAfter(TimeSpan.FromSeconds(15));

                var results = await _service.GetForCitiesAsync(cities, requestCts.Token).ConfigureAwait(false);

                foreach (var agg in results)
                    Print(agg);
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("[!] Operácia zrušená alebo timeout.");
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine($"[!] Neplatný vstup: {ex.Message}");
            }
            catch (AggregateException ex)
            {
                Console.Error.WriteLine($"[!] Všetci provideri zlyhali: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[!] Neočakávaná chyba: {ex.Message}");
            }
        }

        Console.WriteLine("Bye.");
    }

    private static void ValidateCities(IReadOnlyList<string> cities)
    {
        if (cities.Count == 0)
            throw new ArgumentException("Žiadne mesto nebolo zadané.");
        foreach (var c in cities)
        {
            if (c.Length < 2 || c.Length > 80)
                throw new ArgumentException($"Mesto '{c}' má neplatnú dĺžku.");
            if (c.Any(ch => char.IsControl(ch)))
                throw new ArgumentException($"Mesto '{c}' obsahuje neplatné znaky.");
        }
    }

    private static void Print(AggregatedWeather a)
    {
        var inv = CultureInfo.InvariantCulture;
        Console.WriteLine();
        Console.WriteLine($"--- {a.City} ---");
        Console.WriteLine($"{"Provider",-12} {"Temp °C",10} {"Humidity %",12} {"Wind km/h",12}");
        foreach (var r in a.Readings)
        {
            Console.WriteLine($"{r.ProviderName,-12} " +
                              $"{r.TemperatureCelsius.ToString("F1", inv),10} " +
                              $"{(r.HumidityPercent?.ToString("F0", inv) ?? "-"),12} " +
                              $"{(r.WindKph?.ToString("F1", inv) ?? "-"),12}");
        }
        Console.WriteLine();
        Console.WriteLine($"Priemer  : {a.AverageTempC.ToString("F2", inv)} °C" +
                          (a.AverageHumidity is double h ? $", vlhkosť {h.ToString("F0", inv)} %" : "") +
                          (a.AverageWindKph is double w ? $", vietor {w.ToString("F1", inv)} km/h" : ""));
        Console.WriteLine($"Min      : {a.MinTempC.ToString("F1", inv)} °C ({a.MinTempProvider})");
        Console.WriteLine($"Max      : {a.MaxTempC.ToString("F1", inv)} °C ({a.MaxTempProvider})");
        Console.WriteLine($"Rozdiel  : {a.TempSpreadC.ToString("F2", inv)} °C");

        if (a.Failures.Count > 0)
        {
            Console.WriteLine("Zlyhania :");
            foreach (var f in a.Failures)
                Console.WriteLine($"  - {f.ProviderName}: {f.Reason}");
        }
    }
}
