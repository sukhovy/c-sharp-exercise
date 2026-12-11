namespace CSharpApp.Core.Interfaces;

public interface IAuthService
{
    /// <summary>Logs in to the upstream API. Returns <c>null</c> when it does not accept the credentials.</summary>
    Task<LoginResult?> Login(string username, string password, CancellationToken cancellationToken);

    /// <summary>Returns the profile of the user the access token belongs to, or <c>null</c> when the upstream API does not accept the token.</summary>
    Task<UserProfile?> GetProfile(string accessToken, CancellationToken cancellationToken);
}
