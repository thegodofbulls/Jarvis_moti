using System.Text.RegularExpressions;

namespace MOTI.Core.Companion;

/// <summary>Turns written stage directions ("*ears up*") into a movement, so he does them instead of saying them.</summary>
public static partial class Performance
{
    [GeneratedRegex(@"\*([A-Za-z][A-Za-z ,'-]{1,40})\*")]
    private static partial Regex Direction();

    private static readonly (string Word, string Move)[] Moves =
    [
        ("stretch", "stretch"), ("curl", "slump"), ("rumble", "slump"), ("sigh", "slump"),
        ("happy", "cheer"), ("pounce", "hop"), ("nod", "hop"), ("jump", "hop"), ("shoot", "hop"),
        ("tail", "wiggle"), ("munch", "wiggle"), ("wag", "wiggle"),
        ("ear", "tilt"), ("head", "tilt"), ("sniff", "tilt"),
    ];

    public static (string Move, string Words) Read(string text)
    {
        var first = Direction().Match(text);
        if (!first.Success) return ("", text);
        var action = first.Groups[1].Value.ToLowerInvariant();
        var move = Moves.FirstOrDefault(m => action.Contains(m.Word)).Move ?? "hop";
        var words = Regex.Replace(Direction().Replace(text, ""), @"[ \t]{2,}", " ").Trim();
        return (move, words);
    }
}
