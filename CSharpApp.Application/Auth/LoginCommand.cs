namespace CSharpApp.Application.Auth;

public sealed record LoginCommand : IRequest<LoginResult?>
{
    [Required]
    public string? Username { get; init; }

    [Required]
    public string? Password { get; init; }
}
