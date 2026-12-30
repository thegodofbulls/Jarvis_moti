using MOTI.Core.Activity;

namespace MOTI.Core.Companion;

public enum Nudge { None, Kudos, Frown, Question, Snack }

/// <summary>Decides when the pet speaks up, without nagging.</summary>
public sealed class Chatter
{
    public static readonly TimeSpan Gap = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan KudosEvery = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan FrownAfter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan QuestionEvery = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan SnackEvery = TimeSpan.FromMinutes(75);

    private TimeSpan _productive, _distracted, _sinceQuestion, _sinceSnack, _sinceAny = Gap;

    public Nudge Update(ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        if (idle >= HappinessEngine.SleepAfter)
        {
            _productive = _distracted = TimeSpan.Zero; // Nobody is there.
            return Nudge.None;
        }

        _sinceAny += elapsed;
        _sinceQuestion += elapsed;
        _sinceSnack += elapsed;
        // A short visit to a neutral app pauses a streak; the opposite kind ends it.
        if (category == ActivityCategory.Productive) { _productive += elapsed; _distracted = TimeSpan.Zero; }
        if (category == ActivityCategory.Distracting) { _distracted += elapsed; _productive = TimeSpan.Zero; }

        if (_sinceAny < Gap) return Nudge.None;

        var nudge = Nudge.None;
        if (category == ActivityCategory.Distracting && _distracted >= FrownAfter) { nudge = Nudge.Frown; _distracted = TimeSpan.Zero; }
        else if (category == ActivityCategory.Productive && _productive >= KudosEvery) { nudge = Nudge.Kudos; _productive = TimeSpan.Zero; }
        else if (_sinceSnack >= SnackEvery) { nudge = Nudge.Snack; _sinceSnack = TimeSpan.Zero; }
        else if (_sinceQuestion >= QuestionEvery) { nudge = Nudge.Question; _sinceQuestion = TimeSpan.Zero; }

        if (nudge != Nudge.None) _sinceAny = TimeSpan.Zero;
        return nudge;
    }
}
