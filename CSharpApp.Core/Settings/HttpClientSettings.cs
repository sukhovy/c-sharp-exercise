namespace CSharpApp.Core.Settings;

public sealed record HttpClientSettings
{
    public int LifeTime { get; init; }
    public int RetryCount { get; init; }
    public int SleepDuration { get; init; }
}