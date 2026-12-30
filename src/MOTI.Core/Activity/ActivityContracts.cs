namespace MOTI.Core.Activity;

public enum ActivityCategory
{
    Neutral,
    Productive,
    Distracting,
}

/// <summary>
/// What the tracker is allowed to report: which program is in front and how long
/// the user has been idle. The window title is used only to classify and is never saved. No keystrokes or screen contents.
/// </summary>
public sealed record ActivitySample(DateTimeOffset Timestamp, string ProcessName, string WindowTitle, TimeSpan IdleTime);

/// <summary>Implemented by the Windows tracker (see the desktop project).</summary>
public interface IActivitySource
{
    /// <summary>Returns null when nothing can be read, for example on the lock screen.</summary>
    ActivitySample? Sample();
}
