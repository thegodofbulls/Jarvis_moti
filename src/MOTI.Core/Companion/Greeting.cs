namespace MOTI.Core.Companion;

public static class Greeting
{
    public static string For(DateTime time, string? name = null)
    {
        var text = Base(time);
        return string.IsNullOrWhiteSpace(name) ? text : $"Hey {name.Trim()}, welcome back! *tail wags*";
    }

    private static string Base(DateTime time) => time.Hour switch
    {
        >= 5 and < 12 => "Good morning! Welcome back.",
        >= 12 and < 17 => "Good afternoon! Welcome back.",
        >= 17 and < 22 => "Good evening! Welcome back.",
        _ => "Welcome back, night owl!",
    };
}
