namespace CSharpApp.Infrastructure.Configuration;

public static class HttpConfiguration
{
    public static IServiceCollection AddHttpConfiguration(this IServiceCollection services)
    {
        services.AddHttpClient(RestApiSettings.HttpClientName, (provider, client) =>
                client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<RestApiSettings>>().Value.BaseUrl!))
            .AddResilienceHandler("retry", (pipeline, context) =>
            {
                var settings = context.ServiceProvider.GetRequiredService<IOptions<HttpClientSettings>>().Value;
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = settings.RetryCount,
                    Delay = TimeSpan.FromMilliseconds(settings.SleepDuration),
                    BackoffType = DelayBackoffType.Constant,
                });
            });

        services.AddOptions<HttpClientFactoryOptions>(RestApiSettings.HttpClientName)
            .Configure<IOptions<HttpClientSettings>>((factory, settings) =>
                factory.HandlerLifetime = TimeSpan.FromMinutes(settings.Value.LifeTime));

        return services;
    }
}