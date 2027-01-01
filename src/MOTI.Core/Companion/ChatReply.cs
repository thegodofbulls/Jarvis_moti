namespace MOTI.Core.Companion;

/// <summary>Pulls reminder requests ("REMIND|20|Stretch") out of what the chat model says.</summary>
public static class ChatReply
{
    private const string Marker = "REMIND|";

    public static (string Text, List<Reminder> Reminders) Read(string reply, DateTime now)
    {
        var words = new List<string>();
        var reminders = new List<Reminder>();
        foreach (var line in reply.Split('\n'))
        {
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
        return (string.Join("\n", words).Trim(), reminders);
    }
}
