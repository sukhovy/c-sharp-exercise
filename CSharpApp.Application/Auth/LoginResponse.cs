namespace CSharpApp.Application.Auth;

/// <summary>
/// The only field of the upstream login response the application needs.
/// Internal and kept here, not in Core with the other DTOs: only <see cref="AuthService"/> reads it,
/// and the access token must not become part of a contract other layers could return.
/// </summary>
internal sealed record LoginResponse(string? AccessToken);
