using MOTI.Core.Activity;
using MOTI.Core.Companion;

namespace MOTI.Core.Experience;

/// <summary>Everything about progress that is saved between launches.</summary>
public sealed class ProgressState
{
    public int TotalXp { get; set; }
    public string Day { get; set; } = "";
    public double ProductiveSeconds { get; set; }
    public int SessionsToday { get; set; }
    public bool GoalDone { get; set; }
    public string LastGoalDay { get; set; } = "";
    public int Streak { get; set; }
}

public static class Rewards
{
    public const int SessionXp = 10;
    public const int ThreeSessionsXp = 15;
    public const int GoalXp = 25;
    public const int StreakXp = 10;
    public static readonly TimeSpan DailyGoal = TimeSpan.FromHours(2);

    /// <summary>Counts verified productive time. Returns any XP just earned.</summary>
    public static int Tick(ProgressState state, DateOnly today, ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        StartDay(state, today);
        // An app left open while nobody is there earns nothing.
        if (category != ActivityCategory.Productive || idle >= HappinessEngine.SleepAfter) return 0;

        state.ProductiveSeconds += elapsed.TotalSeconds;
        if (state.GoalDone || state.ProductiveSeconds < DailyGoal.TotalSeconds) return 0;

        state.GoalDone = true;
        state.Streak = state.LastGoalDay == Key(today.AddDays(-1)) ? state.Streak + 1 : 1;
        state.LastGoalDay = Key(today);
        return Award(state, GoalXp + (state.Streak > 1 ? StreakXp : 0));
    }

    public static int CompleteSession(ProgressState state, DateOnly today)
    {
        StartDay(state, today);
        state.SessionsToday++;
        return Award(state, SessionXp + (state.SessionsToday == 3 ? ThreeSessionsXp : 0));
    }

    public static void StartDay(ProgressState state, DateOnly today)
    {
        if (state.Day == Key(today)) return;
        state.Day = Key(today);
        state.ProductiveSeconds = 0;
        state.SessionsToday = 0;
        state.GoalDone = false;
    }

    private static string Key(DateOnly day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static int Award(ProgressState state, int xp)
    {
        state.TotalXp += xp;
        return xp;
    }
}

/// <summary>A 30-minute session. Reading and thinking count; walking away or drifting does not.</summary>
public sealed class FocusSession
{
    public static readonly TimeSpan Length = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan AwayAfter = TimeSpan.FromMinutes(10);

    public TimeSpan Done { get; private set; }
    public bool IsComplete => Done >= Length;

    public static bool Counts(ActivityCategory category, TimeSpan idle) =>
        category != ActivityCategory.Distracting && idle < AwayAfter;

    public void Tick(ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        if (Counts(category, idle)) Done += elapsed;
    }
}
