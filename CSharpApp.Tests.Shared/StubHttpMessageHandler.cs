using System.Net;
using System.Text;

namespace CSharpApp.Tests.Shared;

/// <summary>
/// Stands in for the upstream API: answers with the given statuses in order (the last one repeats,
/// 200 when none are given), always with the same JSON body, and records every request it receives.
/// </summary>
internal sealed class StubHttpMessageHandler(string json, params HttpStatusCode[] statuses) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var status = statuses.Length == 0
            ? HttpStatusCode.OK
            : statuses[Math.Min(Requests.Count, statuses.Length - 1)];
        Requests.Add(request);

        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        });
    }
}
