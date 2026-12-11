namespace CSharpApp.Core.Settings;

public sealed record HttpClientSettings
{
    public int LifeTime { get; init; }
    public int RetryCount { get; init; }
    public int SleepDuration { get; init; }

    /// <summary>How long one attempt may take before it is cut off and, if the method allows it, retried.</summary>
    public TimeSpan AttemptTimeout { get; init; }

    /// <summary>How long a call may take in total, with all its attempts and the pauses between them.</summary>
    public TimeSpan TotalTimeout { get; init; }
}
