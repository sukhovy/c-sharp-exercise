namespace CSharpApp.Core.Dtos;

/// <summary>The only field of the upstream login response the caller needs.</summary>
public sealed record LoginResult
{
    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; init; }
}
