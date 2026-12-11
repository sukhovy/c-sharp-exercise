using CSharpApp.Core.Settings;
using CSharpApp.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CSharpApp.Api.IntegrationTests;

/// <summary>
/// Hosts the real application in memory. Only the network is replaced: the named client keeps its
/// configuration, but sends requests to the given stub instead of the upstream API.
/// </summary>
internal sealed class ApiFactory(StubHttpMessageHandler upstream) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services => services
            .AddHttpClient(RestApiSettings.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => upstream));
}
