namespace CSharpApp.Api.Middleware;

/// <summary>
/// Logs every call to the upstream API as it finishes, and at the end of a request how many calls it made and
/// how long they took in total. Nothing is measured by hand: <see cref="HttpClient"/> reports each request it
/// sends as an <see cref="Activity"/>, the same data OpenTelemetry would export.
/// </summary>
public sealed class IntegrationPerformanceMiddleware(RequestDelegate next, ILogger<IntegrationPerformanceMiddleware> logger)
{
    // What to do with an upstream call of the request being handled. AsyncLocal, so concurrent requests do not see each other's calls.
    private static readonly AsyncLocal<Action<Activity>?> OnUpstreamCall = new();

    // One listener for the whole process, however many times the middleware is created.
    static IntegrationPerformanceMiddleware() => ActivitySource.AddActivityListener(new ActivityListener
    {
        ShouldListenTo = source => source.Name == "System.Net.Http",
        Sample = (ref _) => ActivitySamplingResult.AllData,
        ActivityStopped = activity => OnUpstreamCall.Value?.Invoke(activity),
    });

    public async Task InvokeAsync(HttpContext context)
    {
        // The durations of the upstream calls this request makes. Filled by the handler below as each call finishes.
        var durations = new ConcurrentQueue<TimeSpan>();

        // Tell the listener what to do with the upstream calls of this request. The value is visible
        // only to the code that runs as part of this request, so other requests get their own handler.
        OnUpstreamCall.Value = CreateUpstreamCallHandler(durations);

        // Run the rest of the pipeline. Every upstream call made in there is logged the moment it finishes.
        await next(context);

        // The request is done: log how many upstream calls it made and how long they took together.
        // A request that made none, such as a rejected one, gets no line.
        if (!durations.IsEmpty)
        {
            var total = durations.Sum(duration => duration.TotalMilliseconds);
            logger.LogInformation("Upstream calls: {Count}, {TotalElapsed:0.0000} ms in total", durations.Count, total);
        }
    }

    // Returns what the listener does with a finished upstream call of one request: logs it and remembers how long it took.
    private Action<Activity> CreateUpstreamCallHandler(ConcurrentQueue<TimeSpan> durations) => call =>
    {
        durations.Enqueue(call.Duration);
        LogUpstreamCall(call);
    };

    private void LogUpstreamCall(Activity call)
    {
        // A call that got no response has no status code, only the type of the error.
        var result = call.GetTagItem("http.response.status_code") ?? call.GetTagItem("error.type");
        logger.LogInformation(
            "Upstream {Method} {Url} responded {Result} in {Elapsed:0.0000} ms",
            call.GetTagItem("http.request.method"),
            call.GetTagItem("url.full"),
            result,
            call.Duration.TotalMilliseconds);
    }
}
