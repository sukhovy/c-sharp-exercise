namespace CSharpApp.Application.Auth;

public sealed class AuthService(
    IHttpClientFactory httpClientFactory,
    IOptions<RestApiSettings> restApiSettings) : IAuthService
{
    public async Task<UserProfile> GetProfile(CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        // Logs in on every call: the token is not cached yet.
        var accessToken = await Login(httpClient, cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, restApiSettings.Value.Me);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var profile = await response.Content.ReadFromJsonAsync<UserProfile>(cancellationToken);
        return profile ?? throw new InvalidOperationException("The upstream API returned an empty profile.");
    }

    private async Task<string> Login(HttpClient httpClient, CancellationToken cancellationToken)
    {
        var settings = restApiSettings.Value;
        var credentials = new { settings.Username, settings.Password };
        using var response = await httpClient.PostAsJsonAsync(settings.Auth, credentials, cancellationToken);
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken);
        return login?.AccessToken ?? throw new InvalidOperationException("The upstream API returned no access token.");
    }

    // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
    private HttpClient CreateClient() => httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
}
