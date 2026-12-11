namespace CSharpApp.Application.Auth;

public sealed class GetProfileQueryHandler(IAuthService authService) : IRequestHandler<GetProfileQuery, UserProfile?>
{
    public async ValueTask<UserProfile?> Handle(GetProfileQuery request, CancellationToken cancellationToken) =>
        await authService.GetProfile(request.AccessToken, cancellationToken);
}
