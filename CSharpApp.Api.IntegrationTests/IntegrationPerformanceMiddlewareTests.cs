using System.Diagnostics;
using CSharpApp.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Testing;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class IntegrationPerformanceMiddlewareTests
{
    // Checks that a call to the upstream API made while a request is handled is logged with its method, address,
    // result and duration, followed by the number of calls and their total time: without it the logs show
    // how long a request took, but not how much of that was the upstream API.
    [Fact]
    public async Task InvokeAsync_LogsTheUpstreamCallsOfTheRequestAndTheirTotal()
    {
        var logger = new FakeLogger<IntegrationPerformanceMiddleware>();
        // HttpClient reports its requests through an activity source with this name. The stubbed network
        // of the tests bypasses that part of HttpClient, so the test reports one call the same way.
        using var httpClientSource = new ActivitySource("System.Net.Http");
        var middleware = new IntegrationPerformanceMiddleware(
            _ =>
            {
                using var call = httpClientSource.StartActivity("GET");
                call?.SetTag("http.request.method", "GET");
                call?.SetTag("url.full", "https://dummyjson.com/products/1");
                call?.SetTag("http.response.status_code", 200);
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(new DefaultHttpContext());

        var records = logger.Collector.GetSnapshot();
        Assert.Equal(2, records.Count);
        Assert.StartsWith("Upstream GET https://dummyjson.com/products/1 responded 200 in ", records[0].Message);
        Assert.StartsWith("Upstream calls: 1, ", records[1].Message);
    }
}
