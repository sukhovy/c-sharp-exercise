namespace CSharpApp.Core.Settings;

public sealed record RestApiSettings
{
    public const string HttpClientName = "RestApi";

    public string? BaseUrl { get; init; }
    public string? Products { get; init; }
    public string? Product { get; init; }
    public string? Categories { get; init; }
    public string? CategoryList { get; init; }
    public string? ProductsByCategory { get; init; }
    public string? Auth { get; init; }
    public string? Me { get; init; }
}