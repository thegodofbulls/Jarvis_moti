namespace MOTI.Core.Companion;

/// <summary>Pulls reminder requests ("REMIND|20|Stretch") and facts to keep ("REMEMBER|Likes tea") out of what the chat model says.</summary>
public static class ChatReply
{
    private const string Marker = "REMIND|";

    private const string Keep = "REMEMBER|";

    /// <summary>A coaching answer: what to say, steps to offer, or one question back.</summary>
    public static (string Say, List<string> Steps, string Question) Coaching(string reply)
    {
        var say = new List<string>();
        var steps = new List<string>();
        var question = "";
        foreach (var line in reply.Split('\n').Select(l => l.Trim()))
        {
            if (line.StartsWith("STEP|", StringComparison.Ordinal))
            {
                if (steps.Count < 3 && line[5..].Trim() is { Length: > 0 } step)
                    steps.Add(step.Length > 100 ? step[..100] : step);
            }
            else if (line.StartsWith("ASK|", StringComparison.Ordinal)) question = line[4..].Trim();
            else if (line.Length > 0) say.Add(line);
        }
        var words = string.Join(" ", say);
        return (words.Length > 300 ? words[..300] : words, steps, question);
    }

    /// <summary>Takes out a suggested goal ("GOAL|Finish my CV"), which the app only offers to add.</summary>
    public static (string Text, string Goal) Goal(string reply)
    {
        var lines = reply.Split('\n');
        var goal = lines.Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("GOAL|", StringComparison.Ordinal))?[5..].Trim() ?? "";
        var rest = lines.Where(l => !l.Trim().StartsWith("GOAL|", StringComparison.Ordinal));
        return (string.Join("\n", rest).Trim(), goal.Length > 80 ? goal[..80] : goal);
    }

    public static (string Text, List<Reminder> Reminders, List<string> Facts) Read(string reply, DateTime now)
    {
        var words = new List<string>();
        var reminders = new List<Reminder>();
        var facts = new List<string>();
        foreach (var line in reply.Split('\n'))
        {
            if (line.Trim().StartsWith(Keep, StringComparison.Ordinal))
            {
                if (facts.Count < 3 && line.Trim()[Keep.Length..].Trim() is { Length: > 0 } fact)
                    facts.Add(fact.Length > 150 ? fact[..150] : fact);
                continue;
            }
            if (!line.Trim().StartsWith(Marker, StringComparison.Ordinal))
            {
                words.Add(line.TrimEnd('\r'));
                continue;
            }
            var parts = line.Trim().Split('|', 3);
            // A few at most, so a strange reply cannot flood the list.
            if (parts.Length == 3 && reminders.Count < 3 && parts[2].Trim() is { Length: > 0 } text &&
                Reminder.TryParseWhen(parts[1], now, out var due))
                reminders.Add(new Reminder { Text = text.Length > 80 ? text[..80] : text, Due = due });
        }
        return (string.Join("\n", words).Trim(), reminders, facts);
    }
}
