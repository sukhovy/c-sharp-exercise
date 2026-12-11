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

    /// <summary>Request bodies in the order received, read while the request is still alive.</summary>
    public List<string> RequestBodies { get; } = [];

    /// <summary>How long the upstream API takes to answer. <see cref="Timeout.InfiniteTimeSpan"/>: it never answers.</summary>
    public TimeSpan Delay { get; init; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var status = statuses.Length == 0
            ? HttpStatusCode.OK
            : statuses[Math.Min(Requests.Count, statuses.Length - 1)];
        Requests.Add(request);
        await Task.Delay(Delay, cancellationToken);
        if (request.Content is not null)
        {
            var body = await request.Content.ReadAsStringAsync(cancellationToken);
            RequestBodies.Add(body);
        }

        return new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }
}
