using System.Globalization;

namespace MOTI.Core.Companion;

public sealed class Reminder
{
    public string Text { get; set; } = "";
    public DateTime Due { get; set; }

    /// <summary>Accepts minutes from now ("20") or a 24-hour clock time ("15:30").</summary>
    public static bool TryParseWhen(string input, DateTime now, out DateTime due)
    {
        input = input.Trim();
        if (int.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) && minutes is > 0 and <= 10080)
        {
            due = now.AddMinutes(minutes);
            return true;
        }
        if (TimeOnly.TryParseExact(input, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            due = now.Date + time.ToTimeSpan();
            if (due <= now) due = due.AddDays(1);
            return true;
        }
        due = default;
        return false;
    }
}
