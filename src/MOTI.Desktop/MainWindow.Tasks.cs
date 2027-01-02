using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

/// <summary>
/// He asks one question at a time in his cloud. Nothing said here goes to the AI or leaves the PC.
/// </summary>
public partial class MainWindow
{
    private readonly List<(string Text, bool Mine)> _talk = [];
    private readonly DispatcherTimer _talkTimer = new() { Interval = TimeSpan.FromMinutes(2) };
    private bool _talking;
    private int _turn; // Changes with every question, so a late AI answer is dropped.
    private Action<string>? _answer; // What to do with typed words, if typing is expected.

    /// <summary>The task whose reminder comes next, if any.</summary>
    private Reminder? NextTask => _history.Reminders.OrderBy(r => r.Due).FirstOrDefault();

    /// <summary>Asks a question. It never takes the keyboard away from what you are typing.</summary>
    private void Talk(string question, Action<string>? onText, params (string Label, Action Do)[] choices)
    {
        if (_updating) return;
        SnapBack();
        HideBubble();
        var (move, words) = Performance.Read(question);
        question = words;
        if (!_talking) _talk.Clear();
        _talking = true;
        _talk.Add((question, false));
        _answer = onText;
        _turn++;

        _cloud.Choices.Children.Clear();
        foreach (var (label, action) in choices)
        {
            AddChoice(label, () =>
            {
                _talk.Add((label, true));
                _answer = null;
                _cloud.Choices.Children.Clear();
                action();
            });
        }

        _cloud.Show();
        if (move.Length > 0) Act(move);
        Expand(false);
        PlaceCloud();
        _talkTimer.Stop();
        _talkTimer.Start();
    }

    private void AddChoice(string label, Action action)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }, Background = Shade(255, 224, 178),
            Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 4, 10, 4),
        };
        button.Click += (_, _) => action();
        _cloud.Choices.Children.Add(button);
    }

    /// <summary>Ends the conversation, with an optional last word in a speech bubble.</summary>
    private void EndTalk(string lastWord = "")
    {
        CloseCloud();
        if (lastWord.Length > 0) Say(lastWord);
    }

    private void ResetTalk()
    {
        _talking = false;
        _answer = null;
        _turn++;
        _talkTimer.Stop();
        _cloud.Choices.Children.Clear();
        _cloud.Input.Text = "";
    }

    /// <summary>A question left unanswered does not sit on the screen for ever.</summary>
    private void TalkTimedOut(object? sender, EventArgs e)
    {
        if (_talking && !_cloud.IsActive && _cloud.Input.Text.Length == 0) CloseCloud();
    }

    private void Task_Click(object sender, RoutedEventArgs e)
    {
        Talk("What should I remind you about?", AskWhen, ("Never mind", () => EndTalk()));
        _cloud.Activate();
        _cloud.Input.Focus();
    }

    private void AskWhen(string task)
    {
        void Set(DateTime due)
        {
            _history.Reminders.Add(new Reminder { Text = task.Length > 80 ? task[..80] : task, Due = due });
            SaveHistory();
            EndTalk($"Got it. I'll remind you at {Reminder.When(due, DateTime.Now)}.");
            PlaySound("happy");
        }

        Talk("When? Type minutes (45), a time (15:30) or a date (2027-03-14 09:00).",
            text =>
            {
                if (Reminder.TryParseWhen(text, DateTime.Now, out var due)) Set(due);
                else AskWhen(task);
            },
            ("In 30 min", () => Set(DateTime.Now.AddMinutes(30))),
            ("In 1 hour", () => Set(DateTime.Now.AddHours(1))));
    }
}
