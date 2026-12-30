namespace MOTI.Core.Activity;

public enum ActivityCategory
{
    Neutral,
    Productive,
    Distracting,
}

/// <summary>
/// What the tracker is allowed to report: which program is in front and how long
/// the user has been idle. No window titles, keystrokes or screen contents.
/// </summary>
public sealed record ActivitySample(DateTimeOffset Timestamp, string ProcessName, TimeSpan IdleTime);

/// <summary>Implemented by the Windows tracker in the next sprint. Not implemented yet.</summary>
public interface IActivitySource
{
    /// <summary>Returns null when nothing can be read, for example on the lock screen.</summary>
    ActivitySample? Sample();
}
