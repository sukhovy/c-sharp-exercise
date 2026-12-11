namespace CSharpApp.Application.Auth;

public sealed class GetProfileQueryHandler(IAuthService authService) : IRequestHandler<GetProfileQuery, UserProfile?>
{
    public Task<UserProfile?> Handle(GetProfileQuery request, CancellationToken cancellationToken) =>
        authService.GetProfile(request.AccessToken, cancellationToken);
}
