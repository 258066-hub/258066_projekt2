namespace WeatherAggregator.Exceptions;

public sealed class CityNotFoundException : WeatherProviderException
{
    public CityNotFoundException(string providerName, string city)
        : base(providerName, $"City '{city}' was not found.") { }
}
