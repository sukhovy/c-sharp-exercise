namespace CSharpApp.Application.Auth;

public sealed record GetProfileQuery(string AccessToken) : IRequest<UserProfile?>;
