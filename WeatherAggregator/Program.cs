using WeatherAggregator.Providers;
using WeatherAggregator.Services;
using WeatherAggregator.UI;

using var http = new HttpClient
{
    Timeout = TimeSpan.FromSeconds(8)
};
http.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherAggregator/1.0");

var providers = new IWeatherProvider[]
{
    new OpenMeteoProvider(http),
    new WttrInProvider(http)
};

var service = new WeatherAggregatorService(providers);
var app = new ConsoleApp(service);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    await app.RunAsync(cts.Token).ConfigureAwait(false);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Cancelled.");
}
