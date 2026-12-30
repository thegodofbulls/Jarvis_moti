using System.Windows;
using System.Windows.Controls;
using MOTI.Core.Activity;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private readonly Chatter _chatter = new();

    private static string Pick(params string[] lines) => lines[Random.Shared.Next(lines.Length)];

    /// <summary>A speech bubble with answer buttons.</summary>
    private void Ask(string text, params (string Label, Action Do)[] answers)
    {
        if (_updating) return;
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
        if (_session is not null || Bubble.IsOpen) return;

        switch (nudge)
        {
            case Nudge.Kudos:
                Say(Pick("Kudos! You're on fire.", "Look at you go. I'm proud!", "20 solid minutes. High paw!"));
                PlaySound("excited");
                Act("cheer");
                break;
            case Nudge.Frown:
                Say(Pick(":(  I miss the focused you.", ":(  This scroll is long... back when you're ready?",
                         ":(  Five minutes drifted by. One small task?"));
                PlaySound("sad");
                Act("slump");
                break;
            case Nudge.Snack:
                PlaySound("happy");
                Act("hop");
                Ask("I'm peckish. Snack time?",
                    ("Feed me", () => { Say("Yum! You grab some water too."); PlaySound("excited"); Act("cheer"); }),
                    ("Later", () => { Say("Okay... I'll dream of berries."); Act("slump"); }));
                break;
            case Nudge.Question:
                PlaySound("click");
                Act("tilt");
                Ask(Pick("How's it going?", "How are you feeling?", "Still doing okay in there?"),
                    ("Great", () => { Say("Yes! Keep that energy."); Act("cheer"); }),
                    ("Okay", () => Say("Okay is fine. One step at a time.")),
                    ("Tired", () => Say("Take five minutes. Rest counts too.")));
                break;
        }
    }

    private void CheckReminders()
    {
        var due = _history.Reminders.FirstOrDefault(r => r.Due <= DateTime.Now);
        if (due is null || _updating || BubbleButtons.Children.Count > 0 && Bubble.IsOpen) return;

        PlaySound("excited");
        Act("cheer");
        Ask($"Reminder: {due.Text}",
            ("Done", () => { _history.Reminders.Remove(due); SaveHistory(); }),
            ("In 10 min", () => { due.Due = DateTime.Now.AddMinutes(10); SaveHistory(); }));
        _bubbleTimer.Stop(); // Stays until answered.
    }

    private void Reminder_Click(object sender, RoutedEventArgs e)
    {
        var what = new TextBox { MaxLength = 80 };
        var when = new TextBox { Text = "20" };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Remind me to" });
        panel.Children.Add(what);
        panel.Children.Add(new TextBlock { Text = "In how many minutes, or at what time (15:30)?", Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(when);
        var save = new Button { Content = "Save", IsDefault = true, Margin = new Thickness(0, 10, 0, 0) };
        panel.Children.Add(save);
        var dialog = new Window
        {
            Title = "New reminder", Content = panel, Width = 320, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        save.Click += (_, _) =>
        {
            if (what.Text.Trim().Length == 0 || !Core.Companion.Reminder.TryParseWhen(when.Text, DateTime.Now, out var due))
            {
                MessageBox.Show("Type what to remember, and minutes (20) or a time (15:30).", PetName);
                return;
            }
            _history.Reminders.Add(new Reminder { Text = what.Text.Trim(), Due = due });
            SaveHistory();
            dialog.Close();
            Say($"Got it. I'll remind you at {due:HH:mm}.");
        };
        dialog.Show();
        what.Focus();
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
