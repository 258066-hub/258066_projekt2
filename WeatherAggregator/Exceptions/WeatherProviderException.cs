namespace WeatherAggregator.Exceptions;

public class WeatherProviderException : Exception
{
    public string ProviderName { get; }

    public WeatherProviderException(string providerName, string message, Exception? inner = null)
        : base($"[{providerName}] {message}", inner)
    {
        ProviderName = providerName;
    }
}
