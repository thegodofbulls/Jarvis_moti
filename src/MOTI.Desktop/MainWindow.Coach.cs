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
    private Window? _planWindow;

    private CoachStyle Style => Enum.TryParse<CoachStyle>(_history.CoachStyle, out var style) ? style : CoachStyle.Coach;
    private bool PlannedToday => _history.GoalsDay == Today;

    private void Plan_Click(object sender, RoutedEventArgs e) => OpenPlan(activate: true);

    private void OpenPlan(bool activate)
    {
        if (_planWindow is not null)
        {
            _planWindow.Activate();
            return;
        }

        // A new day keeps only what was not finished.
        if (!PlannedToday) _history.Goals.RemoveAll(g => g.Done);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = "What are the 1 to 3 things that matter today?",
            FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap,
        });
        var rows = new List<(Goal Goal, TextBox Text, TextBox Step, CheckBox Done)>();
        var window = new Window
        {
            Title = $"{PetName}: today", Width = 360, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, ShowActivated = activate,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = panel,
        };

        void Save()
        {
            foreach (var (goal, text, step, done) in rows)
            {
                goal.Text = text.Text.Trim();
                goal.FirstStep = step.Text.Trim();
                goal.Done = done.IsChecked == true && goal.Text.Length > 0;
            }
            _history.Goals = rows.Select(r => r.Goal).Where(g => g.Text.Length > 0).ToList();
            if (_goal is not null && (_goal.Done || !_history.Goals.Contains(_goal))) _goal = null;
            if (_history.Goals.Count > 0) _history.GoalsDay = Today;
            SaveHistory();
        }

        for (var i = 0; i < 3; i++)
        {
            var goal = i < _history.Goals.Count ? _history.Goals[i] : new Goal();
            var text = new TextBox { Text = goal.Text, MaxLength = 80, Padding = new Thickness(4) };
            var step = new TextBox { Text = goal.FirstStep, MaxLength = 100, Padding = new Thickness(4), FontSize = 11 };
            var done = new CheckBox { Content = "Done", IsChecked = goal.Done, VerticalAlignment = VerticalAlignment.Center };
            var start = new Button { Content = "Start", Padding = new Thickness(12, 2, 12, 2), Margin = new Thickness(0, 0, 12, 0) };
            start.Click += (_, _) =>
            {
                if (text.Text.Trim().Length == 0) return;
                done.IsChecked = false;
                Save();
                window.Close();
                StartGoal(goal);
            };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            actions.Children.Add(start);
            actions.Children.Add(done);

            panel.Children.Add(new TextBlock { Text = $"{i + 1}.", Margin = new Thickness(0, 10, 0, 2) });
            panel.Children.Add(text);
            panel.Children.Add(new TextBlock { Text = "First 10-minute step (optional)", FontSize = 10, Foreground = Brushes.Gray, Margin = new Thickness(0, 3, 0, 1) });
            panel.Children.Add(step);
            panel.Children.Add(actions);
            rows.Add((goal, text, step, done));
        }

        var save = new Button { Content = "Save plan", IsDefault = true, Margin = new Thickness(0, 14, 0, 0), Padding = new Thickness(8, 4, 8, 4) };
        save.Click += (_, _) => { Save(); window.Close(); };
        panel.Children.Add(save);
        window.Closed += (_, _) => _planWindow = null;
        _planWindow = window;
        window.Show();
    }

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
        Say(goal.FirstStep.Length > 0 ? $"Let's go! First: {goal.FirstStep}" : $"Let's go: {goal.Text}. 30 minutes.");
        PlaySound("happy");
    }

    private void CoachTick(ActivitySample sample, ActivityCategory category, TimeSpan elapsed)
    {
        var busy = _held || _updating || CloudOpen || _planWindow is not null || (Bubble.IsOpen && BubbleButtons.Children.Count > 0);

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
                AskAbout(goal, $"You're on {sample.ProcessName} and '{goal.Text}' isn't done. What's up?");
                break;
            case CoachNudge.CheckIn:
                PlaySound("click");
                Act("hop");
                AskAbout(goal, $"Still on '{goal.Text}'? How's it going?");
                break;
        }
    }

    private void AskAbout(Goal goal, string question) => Ask(question,
        ("On it", () => Say("Good. I'll stay quiet.")),
        ("Stuck", () => Stuck(goal)),
        ("Break", () => { _coach.Rest(TimeSpan.FromMinutes(10)); Say("Ten minutes. Stretch, drink water."); }),
        ("Done!", () => Finish(goal)));

    private void Stuck(Goal goal) => Ask("What's in the way?",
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
        if (next is null) Say("That's everything you planned. Well done!");
        else Ask($"Done! Start '{next.Text}' next?", ("Start", () => StartGoal(next)), ("Later", () => { }));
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
        MessageBox.Show(
            $"{goals}\n\nProductive time: {productive:0} min\n\nWhere your time went:\n{string.Join("\n", apps)}\n\n" +
            "Anything unfinished will be waiting in tomorrow's plan.",
            $"{PetName}: your day");
    }
}
