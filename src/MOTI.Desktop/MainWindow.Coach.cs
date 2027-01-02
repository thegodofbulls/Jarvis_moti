using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MOTI.Core.Activity;
using MOTI.Core.Companion;
using MOTI.Core.Experience;

namespace MOTI.Desktop;

/// <summary>Plan up to three things, work on one, get asked about it, and look back in the evening.</summary>
public partial class MainWindow
{
    private readonly Coach _coach = new();
    private Goal? _goal; // The one being worked on.
    private bool _goalSession;

    private CoachStyle Style => Enum.TryParse<CoachStyle>(_history.CoachStyle, out var style) ? style : CoachStyle.Coach;
    private bool PlannedToday => _history.GoalsDay == Today;

    private void Plan_Click(object sender, RoutedEventArgs e)
    {
        StartPlan();
        _cloud.Activate();
        _cloud.Input.Focus();
    }

    private void StartPlan()
    {
        // A new day keeps only what was not finished.
        if (!PlannedToday) _history.Goals.RemoveAll(g => g.Done);
        WakeUp(AskName);
    }

    private void AskName()
    {
        if (string.IsNullOrWhiteSpace(_history.UserName))
            Talk("*stretches* Hi there! What should I call you?", name =>
            {
                _history.UserName = name.Length > 24 ? name[..24] : name;
                SaveHistory();
                PlanGoals();
            }, ("Skip", () => PlanGoals()));
        else PlanGoals();
    }

    private void PlanGoals()
    {
        if (_history.Goals.Count == 0) AskGoal("*ears up* What are we hunting today? The one big thing.");
        else ShowPlan();
    }

    private void AskGoal(string question) => Talk(question, AddGoal, ("Not today", () => EndTalk("Okay. I'll be here when you're ready.")));

    private void AddGoal(string text)
    {
        if (AiReady) _ = Understand(text, "");
        else AskStepMyself(KeepGoal(text), "Ooh, nice. What's the first 10-minute bite?", AskMore);
    }

    private Goal KeepGoal(string text)
    {
        var goal = new Goal { Text = text.Length > 80 ? text[..80] : text };
        if (_history.Goals.Count >= 3) _history.Goals.RemoveAt(2);
        _history.Goals.Add(goal);
        _history.GoalsDay = Today;
        SaveHistory();
        return goal;
    }

    private void AskStepMyself(Goal goal, string question, Action next) =>
        Talk(question,
            step =>
            {
                goal.FirstStep = step.Length > 100 ? step[..100] : step;
                SaveHistory();
                next();
            },
            ("Skip", next));

    private void AskMore()
    {
        var first = _history.Goals.FirstOrDefault(g => !g.Done);
        if (first is null) return;
        var start = ("Let's start", (Action)(() => { Begin(first); }));
        var later = ("Later", (Action)(() => EndTalk("I'll keep it warm for you.")));
        if (_history.Goals.Count < 3) Talk("Anything else to chase today? Tell me, or we start.", AddGoal, start, later);
        else Talk($"That's three. Start with '{first.Text}'?", null, start, later);
    }

    private void ShowPlan()
    {
        _history.GoalsDay = Today;
        var list = string.Join("\n", _history.Goals.Select(g => $"{(g.Done ? "✔" : "○")} {g.Text}"));
        var choices = _history.Goals.Where(g => !g.Done)
            .Select(g => (g.Text.Length > 24 ? g.Text[..24] + "…" : g.Text, (Action)(() => AboutGoal(g))))
            .ToList();
        if (_history.Goals.Count < 3) choices.Add(("Add another", () => AskGoal("What else matters today?")));
        choices.Add(("New plan", () =>
        {
            _history.Goals.Clear();
            _goal = null;
            PlanGoals();
        }));
        Talk($"Here's today:\n{list}\nPick one.", null, choices.ToArray());
    }

    private void AboutGoal(Goal goal) => Talk($"'{goal.Text}': what shall we do?", null,
        ("Start", () => Begin(goal)),
        ("It's done", () => { EndTalk(); Finish(goal); }),
        ("Remove it", () =>
        {
            _history.Goals.Remove(goal);
            if (_goal == goal) _goal = null;
            SaveHistory();
            PlanGoals();
        }));

    private void StartGoal(Goal goal)
    {
        if (_paused)
        {
            Say("Resume tracking first so I can follow along.");
            return;
        }
        _goal = goal;
        _coach.Reset();
        _sessionName = goal.Text;
        _session = new FocusSession();
        _goalSession = true;
        Say(goal.FirstStep.Length > 0 ? $"*pounces* Let's go! First: {goal.FirstStep}" : $"*pounces* Let's go: {goal.Text}. 30 minutes.");
        PlaySound("happy");
    }

    private void CoachTick(ActivitySample sample, ActivityCategory category, TimeSpan elapsed)
    {
        var busy = _held || _updating || CloudOpen || (Bubble.IsOpen && BubbleButtons.Children.Count > 0);

        if (DateTime.Now.Hour >= 18 && PlannedToday && _history.ReviewedDay != Today && !busy)
        {
            _history.ReviewedDay = Today;
            Ask("Shall we look back at your day?", ("Show me", Review), ("Not now", () => { }));
            return;
        }
        if (_goal is not { Done: false } goal) return;

        if (_goalSession && _session is null)
        {
            if (busy) return;
            _goalSession = false;
            AskAbout(goal, $"That's the session. Did you finish '{goal.Text}'?");
            return;
        }

        var idle = sample.IdleTime;
        switch (_coach.Update(Style, category, idle, elapsed, !busy))
        {
            case CoachNudge.Drift:
                PlaySound("bored");
                Act("tilt");
                _ = CoachSays(goal, $"The user has drifted to something distracting{App(sample)} instead of the goal \"{goal.Text}\". In one sentence, kindly ask what's up and mention the next step \"{goal.FirstStep}\" if there is one.",
                    $"You're on {sample.ProcessName} and '{goal.Text}' isn't done. What's up?");
                break;
            case CoachNudge.CheckIn:
                PlaySound("click");
                Act("hop");
                _ = CoachSays(goal, $"Check in, in one short question, on how the goal \"{goal.Text}\" is going{App(sample)}.",
                    $"Still on '{goal.Text}'? How's it going?");
                break;
        }
    }

    private void AskAbout(Goal goal, string question) => Ask(question,
        ("On it", () => Say("*nods* Quiet paws. Go.")),
        ("Stuck", () => Stuck(goal)),
        ("Break", () => { _coach.Rest(TimeSpan.FromMinutes(10)); Say("*curls up* Ten minutes. Stretch, drink some water."); }),
        ("Done!", () => Finish(goal)));

    private void Stuck(Goal goal)
    {
        if (!AiReady)
        {
            StuckScript(goal);
            return;
        }
        Talk($"What's making '{goal.Text}' hard? Tell me, or tap one.", why => _ = Unstick(goal, why),
            ("Too big", () => _ = Unstick(goal, "it feels too big")),
            ("Don't know how", () => _ = Unstick(goal, "I don't know how to do it")),
            ("No energy", () => _ = Unstick(goal, "I have no energy")));
        _cloud.Activate();
        _cloud.Input.Focus();
    }

    private void StuckScript(Goal goal) => Ask("What's in the way?",
        ("Too big", () => Say("Pick the smallest piece you can do in 10 minutes. Only that one.")),
        ("Don't know how", () => AskAi($"I'm stuck on \"{goal.Text}\". I don't know how to do it. Give me the first small step.")),
        ("No energy", () => Say("Do just 5 minutes, then decide. Water first.")),
        ("Something else", () => AskAi($"I'm stuck on \"{goal.Text}\" because ")));

    /// <summary>Puts the question in the chat box. Nothing is sent until the user presses send.</summary>
    private void AskAi(string draft)
    {
        OpenCloud(expanded: true);
        _cloud.Input.Text = draft;
        _cloud.Input.CaretIndex = draft.Length;
    }

    private void Finish(Goal goal)
    {
        goal.Done = true;
        _goal = null;
        _session = null;
        _goalSession = false;
        SaveHistory();
        PlaySound("excited");
        Act("cheer");
        var next = _history.Goals.FirstOrDefault(g => !g.Done);
        if (next is null) Say("*happy tail* You caught everything you hunted. Well done!");
        else Ask($"*happy tail* Caught it! '{next.Text}' next?", ("Start", () => StartGoal(next)), ("Later", () => { }));
    }

    private void Review_Click(object sender, RoutedEventArgs e) => Review();

    private void Review()
    {
        var goals = !PlannedToday ? "No plan today." : string.Join("\n",
            _history.Goals.Select(g => $"{(g.Done ? "✔" : "○")}  {g.Text}"));
        var apps = _history.Seconds.GetValueOrDefault(Today)?
            .OrderByDescending(a => a.Value).Take(4)
            .Select(a => $"{a.Key}: {a.Value / 60:0} min") ?? [];
        var productive = _history.ProductiveByDay.GetValueOrDefault(Today) / 60;
        Talk(
            $"{goals}\n\nProductive time: {productive:0} min\n\nWhere your time went:\n{string.Join("\n", apps)}\n\n" +
            "Anything unfinished will be waiting in tomorrow's plan.",
            null, ("Thanks", () => EndTalk("See you. Rest well.")));
        if (AiReady) _ = Reflect(goals, productive, _history.AiApps ? string.Join(", ", apps) : "");
    }
}
