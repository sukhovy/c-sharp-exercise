namespace CSharpApp.Application.Auth;

public sealed class LoginCommandHandler(IAuthService authService) : IRequestHandler<LoginCommand, LoginResult?>
{
    // Both values are present: the request is validated before it gets here.
    public async ValueTask<LoginResult?> Handle(LoginCommand request, CancellationToken cancellationToken) =>
        await authService.Login(request.Username!, request.Password!, cancellationToken);
}
