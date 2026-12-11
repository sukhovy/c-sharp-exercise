namespace CSharpApp.Infrastructure.Configuration;

public static class HttpConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddHttpConfiguration()
        {
            // The standard handler: a total timeout, retries, a circuit breaker and a timeout per attempt.
            services.AddHttpClient(RestApiSettings.HttpClientName, (provider, client) =>
                    client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<RestApiSettings>>().Value.BaseUrl!))
                .AddStandardResilienceHandler()
                .Configure((resilience, provider) =>
                {
                    var settings = provider.GetRequiredService<IOptions<HttpClientSettings>>().Value;
                    resilience.TotalRequestTimeout.Timeout = settings.TotalTimeout;
                    resilience.AttemptTimeout.Timeout = settings.AttemptTimeout;
                    resilience.Retry.MaxRetryAttempts = settings.RetryCount;
                    resilience.Retry.Delay = TimeSpan.FromMilliseconds(settings.SleepDuration);
                    resilience.Retry.BackoffType = DelayBackoffType.Constant;
                    // POST, PUT, PATCH and DELETE are not retried: repeating them could apply a change twice.
                    resilience.Retry.DisableForUnsafeHttpMethods();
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
