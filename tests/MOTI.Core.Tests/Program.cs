using MOTI.Core.Companion;
using MOTI.Core.Experience;
using MOTI.Core.Layout;

int failures = 0;

void Check(string name, bool passed)
{
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")}  {name}");
    if (!passed) failures++;
}

bool Throws(Action action)
{
    try { action(); return false; }
    catch (ArgumentOutOfRangeException) { return true; }
}

Check("new companion starts at level 1", new ExperienceProgress(0).Level == 1);
Check("99 XP is still level 1", new ExperienceProgress(99).Level == 1);
Check("100 XP is level 2 with 0 into it", new ExperienceProgress(100) is { Level: 2, XpIntoLevel: 0 });
Check("one large award can cross several levels", new ExperienceProgress(90).Add(230) is { Level: 4, XpIntoLevel: 20 });
Check("XP cannot be subtracted", Throws(() => new ExperienceProgress(50).Add(-10)));
Check("stored XP cannot be negative", Throws(() => _ = new ExperienceProgress(-1)));

foreach (var mood in Enum.GetValues<Mood>())
{
    foreach (var held in new[] { false, true })
    {
        var frames = SpriteAnimation.For(mood, held);
        Check($"{mood} held={held}: frames are inside the sheet", frames.Count > 0 && frames.All(f =>
            f.Column is >= 0 and < SpriteAnimation.Columns &&
            f.Row >= 0 && f.Row < SpriteAnimation.Rows &&
            f.Milliseconds > 0));
    }
    Check($"{mood}: idle animation blinks", SpriteAnimation.For(mood, false).Any(f => f.Column == 3));
}

var laptop = new ScreenArea(0, 0, 1280, 680); // 1080p at 150% scaling
var start = WindowPlacement.BottomRight(laptop, 128, 128, 24);
Check("starts visible on a small scaled screen", start == new ScreenPoint(1128, 528));
Check("dragged off the right/bottom is pulled back",
    WindowPlacement.KeepInside(laptop, 5000, 5000, 128, 128) == new ScreenPoint(1152, 552));
var twoMonitors = new ScreenArea(-1920, 0, 3840, 1080);
Check("a monitor to the left is allowed",
    WindowPlacement.KeepInside(twoMonitors, -1500, 100, 128, 128) == new ScreenPoint(-1500, 100));

Console.WriteLine(failures == 0 ? "All tests passed." : $"{failures} test(s) failed.");
return failures == 0 ? 0 : 1;
