using System.Windows;
using System.Windows.Controls;
using MOTI.Core.Activity;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private readonly Chatter _chatter = new();
    private readonly Reactor _reactor = new();
    private DateTime _reactionUntil;

    private void React(ActivitySample sample, ActivityCategory category)
    {
        // The title is only compared in memory to notice a new tab.
        var reaction = _reactor.Update($"{sample.ProcessName}|{sample.WindowTitle}", category, sample.Timestamp);
        if (reaction is null || _away || _held || _updating || sample.IdleTime >= HappinessEngine.SleepAfter) return;
        if (_session is not null && category != ActivityCategory.Distracting) return;
        if (Bubble.IsOpen && BubbleButtons.Children.Count > 0) return; // A question is waiting.

        _reactionUntil = DateTime.UtcNow.AddSeconds(7);
        _mood = reaction.Face;
        Play(held: false);
        _cloud.MoodLabel.Text = $"Mood: {_mood}";
        Say(reaction.Line);
        if (reaction.CategoryChanged)
        {
            var good = category == ActivityCategory.Productive;
            Act(good ? "cheer" : category == ActivityCategory.Distracting ? "slump" : "tilt");
            if (category != ActivityCategory.Neutral) PlaySound(good ? "happy" : "bored");
        }
        else Act("hop");
    }

    private static string Pick(params string[] lines) => lines[Random.Shared.Next(lines.Length)];

    /// <summary>A speech bubble with answer buttons.</summary>
    private void Ask(string text, params (string Label, Action Do)[] answers)
    {
        if (_updating) return;
        SnapBack(); // A question needs him on screen.
        CloseCloud();
        Say(text);
        foreach (var (label, action) in answers)
        {
            var button = new Button { Content = label, Margin = new Thickness(2, 6, 2, 0), Padding = new Thickness(8, 2, 8, 2) };
            button.Click += (_, _) => { HideBubble(); action(); };
            BubbleButtons.Children.Add(button);
        }
        _bubbleTimer.Stop();
        _bubbleTimer.Interval = TimeSpan.FromSeconds(30);
        _bubbleTimer.Start();
    }

    private void Chat(ActivityCategory category, TimeSpan idle, TimeSpan elapsed)
    {
        var nudge = _chatter.Update(category, idle, elapsed);
        // Never interrupt a focus session, or replace a bubble that is waiting for an answer.
        if (_session is not null || _goal is not null || Bubble.IsOpen || CloudOpen || _away) return;

        switch (nudge)
        {
            case Nudge.Kudos:
                Say(Pick("*happy tail* You're on fire!", "Look at you go. Proud fox here.", "20 solid minutes. High paw!"));
                PlaySound("excited");
                Act("cheer");
                break;
            case Nudge.Frown:
                Say(NextTask is { } todo ? $":(  You were going to: {todo.Text}. 10 minutes on it?" : Pick(":(  I miss the focused you.", ":(  This scroll is long... back when you're ready?",
                         ":(  Five minutes drifted by. One small task?"));
                PlaySound("sad");
                Act("slump");
                break;
            case Nudge.Snack:
                PlaySound("happy");
                Act("hop");
                Ask("*tummy rumbles* Snack time?",
                    ("Feed me", () => { Say("*munch* Yum! You grab some water too."); PlaySound("excited"); Act("cheer"); }),
                    ("Later", () => { Say("Okay... I'll dream of berries."); Act("slump"); }));
                break;
            case Nudge.Question:
                PlaySound("click");
                Act("tilt");
                Ask(Pick("How's it going?", "How are you feeling?", "Still doing okay in there?"),
                    ("Great", () => { Say("*tail swish* Keep that energy."); Act("cheer"); }),
                    ("Okay", () => Say("Okay is fine. One paw in front of the other.")),
                    ("Tired", () => Say("Curl up for five. Rest counts too.")));
                break;
        }
    }

    private void CheckReminders()
    {
        var due = _history.Reminders.FirstOrDefault(r => r.Due <= DateTime.Now);
        if (due is null || _updating || BubbleButtons.Children.Count > 0 && Bubble.IsOpen) return;
        if (_away)
        {
            _ = ComeBack(); // Asked once he has arrived.
            return;
        }

        PlaySound("excited");
        Act("cheer");
        Ask($"*ears up* Time for: {due.Text}. Done?",
            ("Done", () => { _history.Reminders.Remove(due); SaveHistory(); Say("*pounce* One less thing!"); PlaySound("excited"); Act("cheer"); }),
            ("In 10 min", () => { due.Due = DateTime.Now.AddMinutes(10); SaveHistory(); }));
        _bubbleTimer.Stop(); // Stays until answered.
    }

    private void Week_Click(object sender, RoutedEventArgs e)
    {
        var lines = Enumerable.Range(0, 7).Select(i => DateTime.Now.AddDays(-i)).Select(day =>
        {
            var seconds = _history.ProductiveByDay.GetValueOrDefault(day.ToString("yyyy-MM-dd"));
            return $"{day:ddd dd MMM}: {seconds / 60:0} productive minutes";
        });
        MessageBox.Show(string.Join("\n", lines), $"{PetName}: your week");
    }
}
