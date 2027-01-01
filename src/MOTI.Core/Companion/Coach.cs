using MOTI.Core.Activity;

namespace MOTI.Core.Companion;

public sealed class Goal
{
    public string Text { get; set; } = "";
    public string FirstStep { get; set; } = "";
    public bool Done { get; set; }
}

public enum CoachStyle { Gentle, Coach, Strict }

public enum CoachNudge { None, Drift, CheckIn }

/// <summary>Decides when to ask about the goal being worked on.</summary>
public sealed class Coach
{
    private TimeSpan _drifting, _sinceCheckIn, _quiet;

    public static (TimeSpan Drift, TimeSpan CheckIn) Limits(CoachStyle style) => style switch
    {
        CoachStyle.Gentle => (TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(90)),
        CoachStyle.Strict => (TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(15)),
        _ => (TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(30)),
    };

    public void Reset() => _drifting = _sinceCheckIn = _quiet = TimeSpan.Zero;

    /// <summary>A break: nothing is asked until it is over.</summary>
    public void Rest(TimeSpan length)
    {
        Reset();
        _quiet = length;
    }

    public CoachNudge Update(CoachStyle style, ActivityCategory category, TimeSpan idle, TimeSpan elapsed, bool canSpeak)
    {
        if (_quiet > TimeSpan.Zero)
        {
            _quiet -= elapsed;
            return CoachNudge.None;
        }
        // Being away from the PC is not drifting.
        if (idle >= HappinessEngine.SleepAfter) return CoachNudge.None;

        _sinceCheckIn += elapsed;
        if (category == ActivityCategory.Distracting) _drifting += elapsed;
        else if (category == ActivityCategory.Productive) _drifting = TimeSpan.Zero;
        if (!canSpeak) return CoachNudge.None;

        var (drift, checkIn) = Limits(style);
        if (category == ActivityCategory.Distracting && _drifting >= drift)
        {
            _drifting = _sinceCheckIn = TimeSpan.Zero;
            return CoachNudge.Drift;
        }
        if (_sinceCheckIn < checkIn) return CoachNudge.None;
        _sinceCheckIn = TimeSpan.Zero;
        return CoachNudge.CheckIn;
    }
}
