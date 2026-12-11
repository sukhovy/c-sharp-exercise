namespace CSharpApp.Core.Dtos;

/// <summary>The only field of the upstream login response the caller needs.</summary>
public sealed class LoginResult
{
    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; set; }
}
