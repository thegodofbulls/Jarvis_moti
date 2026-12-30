namespace MOTI.Core.Companion;

/// <summary>One cell of the sprite sheet and how long it stays on screen.</summary>
public readonly record struct SpriteFrame(int Column, int Row, int Milliseconds);

/// <summary>
/// Sheet layout: 4 columns (stand, bob, bob-alternate, blink).
/// Rows 0-3 are the moods; rows 4-7 are the same moods while being held.
/// </summary>
public static class SpriteAnimation
{
    public const int FrameSize = 32;
    public const int Columns = 4;
    public const int Rows = 8;

    public static IReadOnlyList<SpriteFrame> For(Mood mood, bool held)
    {
        int row = (int)mood;
        if (held)
        {
            return [new(0, row + 4, 1000)];
        }

        // Slower breathing when sleepy or sad.
        int beat = mood switch
        {
            Mood.Sleepy => 1100,
            Mood.Sad => 900,
            Mood.Focused => 800,
            _ => 550,
        };

        return
        [
            new(0, row, beat), new(1, row, beat),
            new(0, row, beat), new(2, row, beat),
            new(0, row, beat), new(1, row, beat),
            new(0, row, beat), new(3, row, 140), // blink
        ];
    }
}
