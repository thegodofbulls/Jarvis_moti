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
                (Mood.Excited, new[] { "*tail up* Back on the trail!", "There you are. Let's go!", "Hunting mode on!" }),
            (ActivityCategory.Productive, _) =>
                (Mood.Happy, new[] { "*nods* Good trail.", "I like this one.", "Keep at it!" }),
            (ActivityCategory.Distracting, true) =>
                (Mood.Bored, new[] { "*ears twitch* Quick break?", "Sniffing off somewhere?", "Don't get lost in there..." }),
            (ActivityCategory.Distracting, _) =>
                (Mood.Bored, new[] { "Still scrolling, hm?", "One more, then back?" }),
            _ => (Mood.Happy, new[] { "*sniff* Ooh, what's this?", "Curious...", "New den!" }),
        };
        return new Reaction(face, lines[_turn++ % lines.Length], changed);
    }
}
