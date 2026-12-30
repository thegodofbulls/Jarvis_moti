using MOTI.Core.Activity;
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

var rules = ActivityRules.Parse(ActivityRules.DefaultText);
ActivityCategory Kind(string app, string title = "") => rules.Classify(app, title);
Check("VS Code is productive", Kind("Code") == ActivityCategory.Productive);
Check("a YouTube tutorial is productive", Kind("chrome", "C# tutorial - YouTube - Google Chrome") == ActivityCategory.Productive);
Check("other YouTube is distracting", Kind("chrome", "Funny cats - YouTube") == ActivityCategory.Distracting);
Check("title words only apply to browsers", Kind("Code", "youtube.cs") == ActivityCategory.Productive);
Check("unknown apps are neutral", Kind("mystery") == ActivityCategory.Neutral);

var minute = TimeSpan.FromMinutes(1);
var engine = new HappinessEngine();
Check("productive makes him smile", engine.Update(ActivityCategory.Productive, TimeSpan.Zero, minute) == Mood.Happy);
for (int i = 0; i < 10; i++) engine.Update(ActivityCategory.Productive, TimeSpan.Zero, minute);
Check("more productive work makes him excited", engine.Mood == Mood.Excited && engine.Happiness == 94);
Check("sleeps at 90 seconds idle", engine.Update(ActivityCategory.Productive, TimeSpan.FromSeconds(90), minute) == Mood.Sleepy);
Check("sleeping does not change happiness", engine.Happiness == 94);
Check("distraction makes him bored first", engine.Update(ActivityCategory.Distracting, TimeSpan.Zero, minute) == Mood.Bored);
for (int i = 0; i < 30; i++) engine.Update(ActivityCategory.Distracting, TimeSpan.Zero, minute);
Check("long distraction makes him sad, never below 0", engine.Mood == Mood.Sad && engine.Happiness == 0);

var sounds = new SoundPolicy();
var now = DateTimeOffset.UnixEpoch;
Check("a mood change makes a sound", sounds.ShouldPlay(Mood.Happy, Mood.Bored, now));
Check("no sound without a change", !sounds.ShouldPlay(Mood.Bored, Mood.Bored, now));
Check("the same cue does not spam", !sounds.ShouldPlay(Mood.Happy, Mood.Bored, now.AddSeconds(10)));
Check("it can play again after a minute", sounds.ShouldPlay(Mood.Happy, Mood.Bored, now.AddSeconds(61)));
Check("newer build is detected", MOTI.Core.Updates.BuildTag.IsNewer("build-4", 3));
Check("same or odd tags are ignored", !MOTI.Core.Updates.BuildTag.IsNewer("build-3", 3) && !MOTI.Core.Updates.BuildTag.IsNewer("v9", 3));

Check("greets by time of day", Greeting.For(new DateTime(2027, 1, 1, 8, 0, 0)).StartsWith("Good morning") &&
    Greeting.For(new DateTime(2027, 1, 1, 23, 0, 0)).Contains("night owl"));

Console.WriteLine(failures == 0 ? "All tests passed." : $"{failures} test(s) failed.");
return failures == 0 ? 0 : 1;
