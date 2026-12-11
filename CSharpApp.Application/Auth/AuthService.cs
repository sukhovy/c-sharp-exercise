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

    public async Task<UserProfile?> GetProfile(string accessToken, CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, restApiSettings.Value.Me);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        // The upstream API issued the token and is the one that checks it. It answers 401 to an invalid or expired one.
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserProfile>(cancellationToken);
    }

    // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
    private HttpClient CreateClient() => httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
}
