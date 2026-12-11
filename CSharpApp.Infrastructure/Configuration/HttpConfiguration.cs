namespace CSharpApp.Infrastructure.Configuration;

public static class HttpConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddHttpConfiguration()
        {
            services.AddHttpClient(RestApiSettings.HttpClientName, (provider, client) =>
                    client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<RestApiSettings>>().Value.BaseUrl!))
                .AddResilienceHandler("retry", (pipeline, context) =>
                {
                    var settings = context.ServiceProvider.GetRequiredService<IOptions<HttpClientSettings>>().Value;
                    var retry = new HttpRetryStrategyOptions
                    {
                        MaxRetryAttempts = settings.RetryCount,
                        Delay = TimeSpan.FromMilliseconds(settings.SleepDuration),
                        BackoffType = DelayBackoffType.Constant,
                    };
                    // POST, PUT, PATCH and DELETE are not retried: repeating them could apply a change twice.
                    retry.DisableForUnsafeHttpMethods();
                    pipeline.AddRetry(retry);
                });

            services.AddOptions<HttpClientFactoryOptions>(RestApiSettings.HttpClientName)
                .Configure<IOptions<HttpClientSettings>>((factory, settings) =>
                    factory.HandlerLifetime = TimeSpan.FromMinutes(settings.Value.LifeTime));

            services.AddHealthChecks()
                .AddCheck<UpstreamApiHealthCheck>("upstream-api", timeout: TimeSpan.FromSeconds(5));

            return services;
        }
    }
}
