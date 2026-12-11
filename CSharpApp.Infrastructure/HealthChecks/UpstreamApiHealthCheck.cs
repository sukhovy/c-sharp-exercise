namespace CSharpApp.Infrastructure.HealthChecks;

public sealed class UpstreamApiHealthCheck(IHttpClientFactory httpClientFactory) : IHealthCheck
{
    // A real dummyjson endpoint made for connectivity checks, not a mock:
    // GET https://dummyjson.com/test returns 200 {"status":"ok","method":"GET"} and touches no data.
    private const string Path = "test";

    // A failed or timed out request needs no handling here: the health check service reports it as unhealthy.
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
        using var response = await httpClient.GetAsync(Path, cancellationToken);

        return response.IsSuccessStatusCode
            ? HealthCheckResult.Healthy()
            : new HealthCheckResult(context.Registration.FailureStatus, $"Upstream API responded with {(int)response.StatusCode}.");
    }
}
