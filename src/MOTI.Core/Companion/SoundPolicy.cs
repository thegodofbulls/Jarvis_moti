namespace MOTI.Core.Companion;

/// <summary>Decides when a mood change deserves a sound, so switching windows does not spam.</summary>
public sealed class SoundPolicy
{
    public static readonly TimeSpan RepeatAfter = TimeSpan.FromSeconds(60);

    private readonly Dictionary<Mood, DateTimeOffset> _lastPlayed = [];

    public bool ShouldPlay(Mood previous, Mood next, DateTimeOffset now)
    {
        if (previous == next) return false;
        if (_lastPlayed.TryGetValue(next, out var last) && now - last < RepeatAfter) return false;
        _lastPlayed[next] = now;
        return true;
    }
}
