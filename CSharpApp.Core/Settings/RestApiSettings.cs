namespace CSharpApp.Core.Settings;

public sealed class RestApiSettings
{
    public const string HttpClientName = "RestApi";

    public string? BaseUrl { get; set; }
    public string? Products { get; set; }
    public string? Product { get; set; }
    public string? Categories { get; set; }
    public string? CategoryList { get; set; }
    public string? ProductsByCategory { get; set; }
    public string? Auth { get; set; }
    public string? Me { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}