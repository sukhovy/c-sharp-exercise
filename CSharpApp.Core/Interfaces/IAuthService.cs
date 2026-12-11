namespace CSharpApp.Core.Interfaces;

public interface IAuthService
{
    /// <summary>Logs in to the upstream API. Returns <c>null</c> when it does not accept the credentials.</summary>
    Task<LoginResult?> Login(string username, string password, CancellationToken cancellationToken);

    /// <summary>Returns the profile of the user whose credentials are configured in <c>RestApiSettings</c>.</summary>
    Task<UserProfile> GetProfile(CancellationToken cancellationToken);
}
