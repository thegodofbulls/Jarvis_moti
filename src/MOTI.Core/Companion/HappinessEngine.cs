using MOTI.Core.Activity;

namespace MOTI.Core.Companion;

/// <summary>
/// Seven stages. The first reaction comes after about 2 minutes; the top takes
/// about 30 productive minutes and the bottom about 25 distracted ones.
/// Points are roughly "minutes above or below okay".
/// </summary>
public sealed class HappinessEngine
{
    public static readonly TimeSpan SleepAfter = TimeSpan.FromSeconds(90);
    private static readonly string[] Names = ["Sad", "Down", "Bored", "Okay", "Happy", "Cheerful", "Excited"];

    public HappinessEngine(double points = 0)
    {
        Points = Math.Clamp(points, -28, 33);
        Mood = MoodFor(Level);
    }

    public double Points { get; private set; }
    public Mood Mood { get; private set; }
    public string StageName => Names[Level - 1];

    public int Level => Points switch
    {
        <= -24.9 => 1,
        <= -9.9 => 2,
        <= -1.9 => 3,
        < 1.9 => 4,
        < 9.9 => 5,
        < 29.9 => 6,
        _ => 7,
    };

    public Mood Update(ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        if (idle >= SleepAfter) return Mood = Mood.Sleepy; // Resting is never penalised.

        var minutes = elapsed.TotalMinutes;
        Points = Math.Clamp(category switch
        {
            // Turning things around counts double.
            ActivityCategory.Productive => Points + minutes * (Points < 0 ? 2 : 1),
            ActivityCategory.Distracting => Points - minutes * (Points > 0 ? 2 : 1),
            _ => Points > 0 ? Math.Max(0, Points - minutes / 5) : Math.Min(0, Points + minutes / 5),
        }, -28, 33);

        return Mood = MoodFor(Level);
    }

    private static Mood MoodFor(int level) => level switch
    {
        1 => Mood.Sad,
        2 or 3 => Mood.Bored,
        7 => Mood.Excited,
        _ => Mood.Happy,
    };

    public static string Explain(int level, bool rising) => (level, rising) switch
    {
        (7, _) => "WOW. Half an hour of focus! I'm buzzing!",
        (6, true) => "You're on a roll. I'm cheerful!",
        (6, false) => "Still cheerful, but I felt that dip.",
        (5, true) => "Nice start. I'm happy!",
        (5, false) => "Calming down to happy.",
        (4, true) => "Phew, back to okay.",
        (4, false) => "Just okay now.",
        (3, true) => "Only a bit bored now. Keep going?",
        (3, false) => "Getting a little bored...",
        (2, true) => "Climbing out of it. Thank you!",
        (2, false) => "Feeling down. One small task?",
        _ => "I'm sad. Start with just 5 minutes together?",
    };
}
