using MOTI.Core.Activity;

namespace MOTI.Core.Companion;

/// <summary>
/// Happiness moves a little each minute, and the mood follows it one level at a time:
/// 1 sad, 2 bored, 3 okay, 4 happy, 5 excited.
/// </summary>
public sealed class HappinessEngine
{
    public const double PerMinute = 3;
    public static readonly TimeSpan SleepAfter = TimeSpan.FromSeconds(90);

    private static readonly double[] Floors = [0, 20, 40, 60, 80];
    private const double Margin = 2; // Stops flickering on a boundary.

    private double _score;

    public HappinessEngine(double happiness = 50)
    {
        _score = Math.Clamp(happiness, 0, 100);
        Level = 1 + Floors.Count(f => _score >= f) - 1;
        Mood = MoodFor(Level);
    }

    public int Happiness => (int)Math.Round(_score);
    public int Level { get; private set; }
    public Mood Mood { get; private set; }

    public Mood Update(ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        if (idle >= SleepAfter) return Mood = Mood.Sleepy; // Resting is never penalised.

        var step = PerMinute * elapsed.TotalMinutes;
        _score = category switch
        {
            ActivityCategory.Productive => _score + step,
            ActivityCategory.Distracting => _score - step,
            // Neutral time slowly settles back to "okay".
            _ => _score > 50 ? Math.Max(50, _score - step / 3) : Math.Min(50, _score + step / 3),
        };
        _score = Math.Clamp(_score, 0, 100);

        if (Level < 5 && _score >= Floors[Level] + Margin || Level == 4 && _score >= 100) Level++;
        else if (Level > 1 && _score < Floors[Level - 1] - Margin) Level--;

        return Mood = MoodFor(Level);
    }

    private static Mood MoodFor(int level) => level switch
    {
        1 => Mood.Sad,
        2 => Mood.Bored,
        5 => Mood.Excited,
        _ => Mood.Happy,
    };

    /// <summary>Explains a level change in words.</summary>
    public static string Explain(int level, bool rising) => (level, rising) switch
    {
        (5, _) => "All this focus has me buzzing! (5/5)",
        (4, true) => "Ooh, we're getting somewhere. I'm happy! (4/5)",
        (4, false) => "Calming down a bit, still happy. (4/5)",
        (3, true) => "Feeling better already. (3/5)",
        (3, false) => "Hmm, the buzz is fading. I'm just okay. (3/5)",
        (2, true) => "Not so gloomy now. Keep going? (2/5)",
        (2, false) => "I'm getting bored of this scrolling. (2/5)",
        _ => "I'm feeling low. One small task together? (1/5)",
    };
}
