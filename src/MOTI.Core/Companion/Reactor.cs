using MOTI.Core.Activity;

namespace MOTI.Core.Companion;

public sealed record Reaction(Mood Face, string Line, bool CategoryChanged);

/// <summary>Instant response when you switch apps or tabs. Separate from the slow mood levels.</summary>
public sealed class Reactor
{
    private static readonly TimeSpan SameKindGap = TimeSpan.FromSeconds(30);

    private string _seen = "", _current = "";
    private ActivityCategory? _category;
    private DateTimeOffset _lastSpoke;
    private int _turn;

    public Reaction? Update(string window, ActivityCategory category, DateTimeOffset now)
    {
        // Must be seen twice in a row, so flicking past a window says nothing.
        var key = $"{category}|{window}";
        var settled = key == _seen;
        _seen = key;
        if (!settled || key == _current) return null;
        _current = key;

        var previous = _category;
        _category = category;
        var changed = previous != category;
        if (!changed && now - _lastSpoke < SameKindGap) return null;
        _lastSpoke = now;

        var (face, lines) = (category, changed) switch
        {
            (ActivityCategory.Productive, true) when previous is not null =>
                (Mood.Excited, new[] { "Yes! Back to work!", "There you are. Let's go!", "Work mode on!" }),
            (ActivityCategory.Productive, _) =>
                (Mood.Happy, new[] { "Good choice.", "I like this one.", "Keep at it!" }),
            (ActivityCategory.Distracting, true) =>
                (Mood.Bored, new[] { "Uh-oh. Quick break?", "Hmm, wandering off?", "Don't get lost in there..." }),
            (ActivityCategory.Distracting, _) =>
                (Mood.Bored, new[] { "Still scrolling?", "One more, then back?" }),
            _ => (Mood.Happy, new[] { "Ooh, what's this?", "I'm watching with you.", "New window!" }),
        };
        return new Reaction(face, lines[_turn++ % lines.Length], changed);
    }
}
