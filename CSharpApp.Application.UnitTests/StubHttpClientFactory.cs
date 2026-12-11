namespace CSharpApp.Application.UnitTests;

/// <summary>Hands out clients that send every request to the given handler instead of the network.</summary>
internal sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://upstream.test/") };
}
