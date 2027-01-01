using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

/// <summary>Everything he is keeping for you, each with a way to delete it.</summary>
public partial class MainWindow
{
    private Window? _listWindow;

    private void List_Click(object sender, RoutedEventArgs e)
    {
        _listWindow?.Close();
        var panel = new StackPanel { Margin = new Thickness(16) };
        _listWindow = new Window
        {
            Title = $"{PetName}: my list", Width = 380, Height = 440,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
        };
        FillList(panel);
        _listWindow.Closed += (sender, _) => { if (ReferenceEquals(sender, _listWindow)) _listWindow = null; };
        _listWindow.Show();
    }

    private void FillList(StackPanel panel)
    {
        panel.Children.Clear();
        void Heading(string text) => panel.Children.Add(new TextBlock
        {
            Text = text, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 6),
        });
        void Row(string text, Action delete)
        {
            var button = new Button { Content = "Delete", Padding = new Thickness(8, 1, 8, 1), VerticalAlignment = VerticalAlignment.Top };
            button.Click += (_, _) => { delete(); SaveHistory(); FillList(panel); };
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(button, Dock.Right);
            row.Children.Add(button);
            row.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 0) });
            panel.Children.Add(row);
        }
        void Empty(string text) => panel.Children.Add(new TextBlock { Text = text, Foreground = Brushes.Gray });

        Heading("Reminders");
        foreach (var reminder in _history.Reminders.OrderBy(r => r.Due).ToList())
            Row($"{Reminder.When(reminder.Due, DateTime.Now)}  {reminder.Text}", () => _history.Reminders.Remove(reminder));
        if (_history.Reminders.Count == 0) Empty("Nothing waiting.");

        Heading("What I remember about you");
        foreach (var fact in _history.Facts.ToList()) Row(fact, () => _history.Facts.Remove(fact));
        if (_history.Facts.Count == 0) Empty("Nothing yet. Tell me in the chat.");

        Heading("Chat");
        Empty($"{_chat.Count} messages saved on this PC.");
        var forget = new Button { Content = "Delete the saved chat", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 2, 8, 2) };
        forget.Click += (_, _) =>
        {
            if (_sending) return;
            _chat.Clear();
            try
            {
                File.Delete(ChatFile);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show("I couldn't delete it. Try again.", PetName);
            }
            ShowChat();
            FillList(panel);
        };
        panel.Children.Add(forget);
    }
}
