namespace MOTI.Core.Activity;

/// <summary>
/// User-editable rules, one per line: "kind category word".
/// kind is "app" (program name) or "site" (word in a browser tab title).
/// </summary>
public sealed class ActivityRules
{
    private static readonly string[] Browsers = ["chrome", "msedge", "firefox", "brave", "opera"];

    private readonly List<(bool Site, ActivityCategory Category, string Word)> _rules;

    private ActivityRules(List<(bool, ActivityCategory, string)> rules) => _rules = rules;

    public static ActivityRules Parse(string text)
    {
        var rules = new List<(bool, ActivityCategory, string)>();
        foreach (var line in text.Split('\n'))
        {
            var parts = line.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3 && parts[0] is "app" or "site" &&
                Enum.TryParse<ActivityCategory>(parts[1], ignoreCase: true, out var category))
            {
                rules.Add((parts[0] == "site", category, parts[2].Trim()));
            }
        }
        return new ActivityRules(rules);
    }

    /// <summary>For browsers the first matching site line wins; otherwise the app line.</summary>
    public ActivityCategory Classify(string processName, string windowTitle)
    {
        if (Browsers.Contains(processName, StringComparer.OrdinalIgnoreCase))
        {
            foreach (var rule in _rules)
            {
                if (rule.Site && windowTitle.Contains(rule.Word, StringComparison.OrdinalIgnoreCase))
                    return rule.Category;
            }
        }

        foreach (var rule in _rules)
        {
            if (!rule.Site && processName.Equals(rule.Word, StringComparison.OrdinalIgnoreCase))
                return rule.Category;
        }
        return ActivityCategory.Neutral;
    }

    public static string DefaultText { get; } = string.Join('\n',
    [
        "# One rule per line: app|site  productive|neutral|distracting  word",
        "# Site lines are checked from the top, so keep learning words first.",
        .. Lines("site productive", "tutorial,course,lecture,GitHub,Stack Overflow,Google Docs,Google Sheets,Google Slides,Claude,ChatGPT,Figma,Notion,Coursera,Udemy,Vercel,Supabase"),
        .. Lines("site distracting", "YouTube,Instagram,TikTok,Facebook,Netflix,Snapchat,Reddit,/ X"),
        .. Lines("site neutral", "LinkedIn"),
        .. Lines("app productive", "Code,devenv,EXCEL,WINWORD,POWERPNT,ONENOTE,rider64,pycharm64,Figma,Notion,WindowsTerminal"),
        .. Lines("app distracting", "steam,steamwebhelper,EpicGamesLauncher,RobloxPlayerBeta,FortniteClient-Win64-Shipping,GTA5,FC25,Minecraft.Windows"),
    ]);

    private static IEnumerable<string> Lines(string prefix, string words) =>
        words.Split(',').Select(word => $"{prefix} {word}");
}
