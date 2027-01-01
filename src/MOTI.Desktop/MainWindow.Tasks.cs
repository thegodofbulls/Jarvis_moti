using System.Windows;
using System.Windows.Controls;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private Window? _taskWindow;

    /// <summary>The task whose reminder comes next, if any.</summary>
    private Reminder? NextTask => _history.Reminders.OrderBy(r => r.Due).FirstOrDefault();

    private void Task_Click(object sender, RoutedEventArgs e) => AskForTask("What do you want to get done?", activate: true);

    private void AskForTask(string heading, bool activate)
    {
        if (_taskWindow is not null)
        {
            _taskWindow.Activate();
            return;
        }

        var panel = new StackPanel { Margin = new Thickness(16) };
        void Label(string text) => panel.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 3),
        });
        TextBox Input(string text, int max)
        {
            var box = new TextBox { Text = text, MaxLength = max, Padding = new Thickness(4) };
            panel.Children.Add(box);
            return box;
        }

        var needsName = string.IsNullOrWhiteSpace(_history.UserName);
        TextBox? name = null;
        if (needsName)
        {
            Label("First, what should I call you?");
            name = Input("", 24);
        }
        Label(heading);
        var task = Input("", 80);
        Label("When should I remind you? Minutes (30), a time (15:30) or a date (2027-03-14 09:00)");
        var when = Input("30", 16);

        var save = new Button { Content = "Remind me", IsDefault = true, Padding = new Thickness(12, 4, 12, 4) };
        var later = new Button { Content = "Not now", IsCancel = true, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(8, 0, 0, 0) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(save);
        buttons.Children.Add(later);
        panel.Children.Add(buttons);

        var area = SystemParameters.WorkArea;
        var dialog = new Window
        {
            Title = PetName, Content = panel, Width = 320, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, Topmost = true,
            ShowActivated = activate, // Never steals your typing when he asks on his own.
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        // Opens beside the pet's corner.
        dialog.Loaded += (_, _) =>
        {
            dialog.Left = Math.Max(area.Left, area.Right - dialog.ActualWidth - 170);
            dialog.Top = Math.Max(area.Top, area.Bottom - dialog.ActualHeight - 30);
        };
        save.Click += (_, _) =>
        {
            if (task.Text.Trim().Length == 0 || !Reminder.TryParseWhen(when.Text, DateTime.Now, out var due))
            {
                MessageBox.Show("Type your task, and minutes (30) a time (15:30) or a date (2027-03-14 09:00).", PetName);
                return;
            }
            if (name is not null) _history.UserName = name.Text.Trim();
            _history.Reminders.Add(new Reminder { Text = task.Text.Trim(), Due = due });
            SaveHistory();
            dialog.Close();
            Say($"Got it. I'll remind you at {Reminder.When(due, DateTime.Now)}.");
            PlaySound("happy");
        };
        later.Click += (_, _) => dialog.Close();
        dialog.Closed += (_, _) => _taskWindow = null;
        _taskWindow = dialog;
        dialog.Show();
        if (activate) (name ?? task).Focus();
    }
}
