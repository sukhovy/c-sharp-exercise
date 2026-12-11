namespace CSharpApp.Application.Auth;

public sealed class AuthService(
    IHttpClientFactory httpClientFactory,
    IOptions<RestApiSettings> restApiSettings) : IAuthService
{
    public async Task<LoginResult?> Login(string username, string password, CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        var credentials = new { username, password };
        using var response = await httpClient.PostAsJsonAsync(restApiSettings.Value.Auth, credentials, cancellationToken);
        // The upstream API answers 400 to credentials it does not accept. That is "not logged in", not a failure.
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResult>(cancellationToken);
    }

    public async Task<UserProfile> GetProfile(CancellationToken cancellationToken)
    {
        var settings = restApiSettings.Value;
        // Logs in on every call: the token is not cached yet.
        var login = await Login(settings.Username!, settings.Password!, cancellationToken);
        var accessToken = login?.AccessToken ?? throw new InvalidOperationException("The upstream API returned no access token.");
        using var request = new HttpRequestMessage(HttpMethod.Get, settings.Me);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var httpClient = CreateClient();
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var profile = await response.Content.ReadFromJsonAsync<UserProfile>(cancellationToken);
        return profile ?? throw new InvalidOperationException("The upstream API returned an empty profile.");
    }

    // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
    private HttpClient CreateClient() => httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
}
