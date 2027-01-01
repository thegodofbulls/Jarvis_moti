using System.Globalization;

namespace MOTI.Core.Companion;

public sealed class Reminder
{
    public string Text { get; set; } = "";
    public DateTime Due { get; set; }

    /// <summary>"15:30" for today, with the day added for any other date.</summary>
    public static string When(DateTime due, DateTime now) =>
        due.ToString(due.Date == now.Date ? "HH:mm" : "ddd d MMM, HH:mm", CultureInfo.InvariantCulture);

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
        // A date, up to a year ahead ("2027-03-14 09:00").
        if (DateTime.TryParseExact(input, ["yyyy-MM-dd HH:mm", "yyyy-MM-dd H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) &&
            date > now && date <= now.AddDays(366))
        {
            due = date;
            return true;
        }
        due = default;
        return false;
    }
}
