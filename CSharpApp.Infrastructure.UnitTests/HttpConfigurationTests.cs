using System.Net;
using CSharpApp.Core.Settings;
using CSharpApp.Infrastructure.Configuration;
using CSharpApp.Tests.Shared;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CSharpApp.Infrastructure.UnitTests;

public sealed class HttpConfigurationTests
{
    // Checks that a GET is retried after a transient upstream failure.
    // Pairs with the POST test below: without it that test would also pass with retries broken altogether.
    [Fact]
    public async Task Get_WhenUpstreamFailsTransiently_IsRetriedUntilItSucceeds()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
        using var provider = BuildProvider(upstream);

        using var response = await CreateClient(provider).GetAsync("products", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, upstream.Requests.Count);
    }

    // Checks that a failed POST is sent only once.
    // By default the retry handler repeats every HTTP method, and a repeated POST could apply the same change twice,
    // so retries are disabled for unsafe methods.
    [Fact]
    public async Task Post_WhenUpstreamFails_IsNotRetried()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
        using var provider = BuildProvider(upstream);

        using var response = await CreateClient(provider)
            .PostAsync("products/add", new StringContent("{}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Single(upstream.Requests);
    }

    private static HttpClient CreateClient(ServiceProvider provider) =>
        provider.GetRequiredService<IHttpClientFactory>().CreateClient(RestApiSettings.HttpClientName);

    private static ServiceProvider BuildProvider(StubHttpMessageHandler upstream)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RestApiSettings:BaseUrl"] = "https://upstream.test/",
                ["HttpClientSettings:LifeTime"] = "5",
                ["HttpClientSettings:RetryCount"] = "2",
                ["HttpClientSettings:SleepDuration"] = "1",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDefaultConfiguration(configuration);
        services.AddHttpConfiguration();
        services.AddHttpClient(RestApiSettings.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => upstream);

        return services.BuildServiceProvider();
    }
}
