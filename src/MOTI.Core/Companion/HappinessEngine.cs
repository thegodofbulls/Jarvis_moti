using MOTI.Core.Activity;

namespace MOTI.Core.Companion;

/// <summary>Happiness rises with productive time and falls with distracting time.</summary>
public sealed class HappinessEngine
{
    public const double PerMinute = 4;
    public static readonly TimeSpan SleepAfter = TimeSpan.FromSeconds(90);

    private double _score = 50;

    public HappinessEngine(double happiness = 50) => _score = Math.Clamp(happiness, 0, 100);

    public int Happiness => (int)Math.Round(_score);
    public Mood Mood { get; private set; } = Mood.Happy;

    public Mood Update(ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        if (idle >= SleepAfter) return Mood = Mood.Sleepy; // Resting is never penalised.

        double direction = category switch
        {
            ActivityCategory.Productive => 1,
            ActivityCategory.Distracting => -1,
            _ => 0,
        };
        _score = Math.Clamp(_score + direction * PerMinute * elapsed.TotalMinutes, 0, 100);

        return Mood = category switch
        {
            ActivityCategory.Distracting => _score < 30 ? Mood.Sad : Mood.Bored,
            _ when _score >= 75 => Mood.Excited,
            ActivityCategory.Productive => Mood.Happy,
            _ => _score < 30 ? Mood.Sad : Mood.Happy,
        };
    }
}
