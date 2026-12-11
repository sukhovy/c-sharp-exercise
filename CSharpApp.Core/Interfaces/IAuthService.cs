namespace CSharpApp.Core.Interfaces;

public interface IAuthService
{
    /// <summary>Returns the profile of the user whose credentials are configured in <c>RestApiSettings</c>.</summary>
    Task<UserProfile> GetProfile(CancellationToken cancellationToken);
}
