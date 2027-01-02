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
int Run(ActivityCategory kind, int minutes)
{
    for (int i = 0; i < minutes; i++) engine.Update(kind, TimeSpan.Zero, minute);
    return engine.Level;
}
Check("starts okay", engine.Level == 4);
Check("happy after 5 minutes", Run(ActivityCategory.Productive, 5) == 5);
Check("cheerful after 20", Run(ActivityCategory.Productive, 15) == 6);
Check("not excited before 45", Run(ActivityCategory.Productive, 24) == 6);
Check("excited at 45", Run(ActivityCategory.Productive, 1) == 7 && engine.Mood == Mood.Excited);
Check("a short dip costs one stage", Run(ActivityCategory.Distracting, 2) == 6);
var seen = new List<int> { engine.Level };
for (int i = 0; i < 80; i++) seen.Add(Run(ActivityCategory.Distracting, 1));
Check("falls through every stage to sad", seen[^1] == 1 && seen.Zip(seen.Skip(1)).All(p => p.First - p.Second is 0 or 1));
var reactor = new Reactor();
var t0 = DateTimeOffset.UnixEpoch;
Reaction? Look(string window, ActivityCategory kind, int second)
{
    reactor.Update(window, kind, t0.AddSeconds(second));
    return reactor.Update(window, kind, t0.AddSeconds(second + 1));
}
Check("reacts to the first window", Look("code", ActivityCategory.Productive, 0) is not null);
Check("reacts at once to drifting", Look("youtube", ActivityCategory.Distracting, 3) is { Face: Mood.Bored });
Check("cheers the return to work", Look("code", ActivityCategory.Productive, 6) is { Face: Mood.Excited });
Check("does not chatter between work windows", Look("excel", ActivityCategory.Productive, 9) is null);
Check("sleeps at 90 seconds idle", engine.Update(ActivityCategory.Productive, TimeSpan.FromSeconds(90), minute) == Mood.Sleepy);
var edited = ActivityRules.Parse(ActivityRules.Format([new RuleEntry(false, ActivityCategory.Distracting, "My Game")]));
Check("saved rules load again", edited.Classify("My Game", "") == ActivityCategory.Distracting);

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

var day = new DateOnly(2027, 1, 1);
var state = new ProgressState();
var hour = TimeSpan.FromHours(1);
Check("an app left open earns nothing", Rewards.Tick(state, day, ActivityCategory.Productive, TimeSpan.FromHours(8), hour) == 0 && state.ProductiveSeconds == 0);
Rewards.Tick(state, day, ActivityCategory.Productive, TimeSpan.Zero, hour);
Check("daily goal pays once", Rewards.Tick(state, day, ActivityCategory.Productive, TimeSpan.Zero, hour) == 25 &&
    Rewards.Tick(state, day, ActivityCategory.Productive, TimeSpan.Zero, hour) == 0);
Check("a second day in a row adds the streak", Rewards.Tick(state, day.AddDays(1), ActivityCategory.Productive, TimeSpan.Zero, hour * 2) == 35);
Check("third session has a bonus", Rewards.CompleteSession(state, day) == 10 && Rewards.CompleteSession(state, day) == 10 && Rewards.CompleteSession(state, day) == 25);
var session = new FocusSession();
session.Tick(ActivityCategory.Distracting, TimeSpan.Zero, hour);
session.Tick(ActivityCategory.Neutral, hour, hour);
Check("drifting or leaving does not count", session.Done == TimeSpan.Zero);
session.Tick(ActivityCategory.Neutral, TimeSpan.FromMinutes(5), FocusSession.Length);
Check("quiet reading does count", session.IsComplete);
Check("kit grows into fox then many-tailed", Growth.For(1) == GrowthStage.Kit && Growth.For(3) == GrowthStage.Fox && Growth.For(5) == GrowthStage.ManyTailed);
foreach (var stage in Enum.GetValues<GrowthStage>())
    Check($"{stage}: every row is inside the sheet", Enum.GetValues<Mood>().All(m =>
        SpriteAnimation.For(m, true, stage).All(f => f.Row < SpriteAnimation.Rows)));

Check("greets by name", Greeting.For(DateTime.Now, "Ada").StartsWith("Hey Ada, welcome back"));
Check("unknown coat falls back to the default", Coats.Find("nope") == Coats.All[0]);

var chat = new Chatter();
var five = TimeSpan.FromMinutes(5);
Check("drifting gets a gentle frown", chat.Update(ActivityCategory.Distracting, TimeSpan.Zero, five) == Nudge.Frown);
Check("he does not nag straight away", chat.Update(ActivityCategory.Distracting, TimeSpan.Zero, TimeSpan.FromMinutes(1)) == Nudge.None);
var good = new Chatter();
Check("20 productive minutes earns kudos", good.Update(ActivityCategory.Productive, TimeSpan.Zero, TimeSpan.FromMinutes(20)) == Nudge.Kudos);
Check("silent when you are away", good.Update(ActivityCategory.Productive, TimeSpan.FromHours(1), TimeSpan.FromHours(1)) == Nudge.None);
var noon = new DateTime(2027, 1, 1, 12, 0, 0);
Check("reminder in minutes", Reminder.TryParseWhen("20", noon, out var at) && at == noon.AddMinutes(20));
Check("past clock time means tomorrow", Reminder.TryParseWhen("9:00", noon, out at) && at == noon.Date.AddDays(1).AddHours(9));
Check("nonsense is refused", !Reminder.TryParseWhen("soon", noon, out _));

var (said, asked, _) = ChatReply.Read("On it!\r\nREMIND|20|Stretch", noon);
Check("chat can set a reminder", said == "On it!" && asked is [{ Text: "Stretch" }] && asked[0].Due == noon.AddMinutes(20));
Check("a broken reminder line is dropped", ChatReply.Read("Hi\nREMIND|soon|x", noon) is { Text: "Hi", Reminders.Count: 0 });

Check("reminder on a date", Reminder.TryParseWhen("2027-03-14 09:00", noon, out at) && at == new DateTime(2027, 3, 14, 9, 0, 0));
Check("a past date is refused", !Reminder.TryParseWhen("2026-03-14 09:00", noon, out _));
Check("chat can remember a fact", ChatReply.Read("Noted.\nREMEMBER|Likes tea", noon) is { Text: "Noted.", Facts: ["Likes tea"] });

var coach = new Coach();
var min = TimeSpan.FromMinutes(1);
Check("short drifting is let go", coach.Update(CoachStyle.Coach, ActivityCategory.Distracting, TimeSpan.Zero, min, true) == CoachNudge.None);
Check("long drifting gets a question", coach.Update(CoachStyle.Coach, ActivityCategory.Distracting, TimeSpan.Zero, min * 3, true) == CoachNudge.Drift);
Check("check-in while working", coach.Update(CoachStyle.Coach, ActivityCategory.Productive, TimeSpan.Zero, min * 30, true) == CoachNudge.CheckIn);
coach.Rest(min * 10);
Check("quiet during a break", coach.Update(CoachStyle.Strict, ActivityCategory.Distracting, TimeSpan.Zero, min * 5, true) == CoachNudge.None);

Check("coach steps are read", ChatReply.Coaching("Here:\nSTEP|Open the file\nSTEP|List jobs") is { Say: "Here:", Steps.Count: 2, Question: "" });
Check("coach can ask back", ChatReply.Coaching("ASK|Which CV?").Question == "Which CV?");
Check("a goal is only suggested", ChatReply.Goal("Sure.\nGOAL|Finish CV") is ("Sure.", "Finish CV"));

Check("stage directions become moves", Performance.Read("*ears shoot up* A friend!") is ("hop", "A friend!"));
Check("plain words are left alone", Performance.Read("2 * 3") is ("", "2 * 3"));

Console.WriteLine(failures == 0 ? "All tests passed." : $"{failures} test(s) failed.");
return failures == 0 ? 0 : 1;
