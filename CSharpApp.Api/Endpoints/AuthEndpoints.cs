namespace CSharpApp.Api.Endpoints;

public static class AuthEndpoints
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapAuthEndpoints()
        {
            // The caller's credentials go to the upstream API, which checks them and issues the token.
            endpoints.MapPost("login", async (LoginCommand command, ISender sender, CancellationToken cancellationToken) =>
                {
                    var login = await sender.Send(command, cancellationToken);
                    return login is null ? Results.Unauthorized() : Results.Ok(login);
                })
                .WithName("Login")
                .RequireRateLimiting(RateLimitingConfiguration.LoginPolicy);

            // The profile of the caller. The caller proves who they are with the token from the login above.
            endpoints.MapGet("me", async (HttpRequest request, ISender sender, CancellationToken cancellationToken) =>
                {
                    // No Bearer token: 401 without calling the upstream API.
                    if (!AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var authorization)
                        || !"Bearer".Equals(authorization.Scheme, StringComparison.OrdinalIgnoreCase)
                        || string.IsNullOrEmpty(authorization.Parameter))
                    {
                        return Results.Unauthorized();
                    }

                    var profile = await sender.Send(new GetProfileQuery(authorization.Parameter), cancellationToken);
                    // No profile: the upstream API did not accept the token, it is invalid or expired.
                    return profile is null ? Results.Unauthorized() : Results.Ok(profile);
                })
                .WithName("GetProfile");
        }
    }
}
