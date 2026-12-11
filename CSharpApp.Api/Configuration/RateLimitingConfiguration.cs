namespace CSharpApp.Api.Configuration;

public static class RateLimitingConfiguration
{
    /// <summary>For every endpoint of the API: each request costs a call to the upstream API.</summary>
    public const string ApiPolicy = "api";

    /// <summary>For login only, stricter: it is where a password can be guessed.</summary>
    public const string LoginPolicy = "login";

    public const int ApiRequestsPerMinute = 100;
    public const int LoginRequestsPerMinute = 5;

    extension(IServiceCollection services)
    {
        public IServiceCollection AddRateLimitingConfiguration() =>
            services.AddRateLimiter(options =>
            {
                // The default is 503.
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(ApiPolicy, context => PerClient(context, ApiRequestsPerMinute));
                options.AddPolicy(LoginPolicy, context => PerClient(context, LoginRequestsPerMinute));
            });
    }

    // Each client address gets its own count, so one caller cannot use up the limit of the others.
    private static RateLimitPartition<string> PerClient(HttpContext context, int requestsPerMinute)
    {
        var client = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = requestsPerMinute,
            Window = TimeSpan.FromMinutes(1),
        });
    }
}
