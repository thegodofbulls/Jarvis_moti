using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly DispatcherTimer _bubbleTimer = new() { Interval = TimeSpan.FromSeconds(7) };

    private static bool StartsWithWindows
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue("Moti") is not null || key?.GetValue("Jarvis") is not null;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            key.DeleteValue("Jarvis", throwOnMissingValue: false); // The old name.
            if (value) key.SetValue("Moti", $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue("Moti", throwOnMissingValue: false);
        }
    }

    private void SetUpStartup()
    {
        if (!_history.AskedAutoStart)
        {
            _history.AskedAutoStart = true;
            StartsWithWindows = MessageBox.Show(
                "Should I be here every time you turn on your laptop?",
                "Moti", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            SaveHistory();
        }
        else if (StartsWithWindows)
        {
            StartsWithWindows = true; // Keeps the path right if the file was moved.
        }
        _bubbleTimer.Tick += (_, _) => HideBubble();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        Closed += (_, _) =>
        {
            // These are static events, so they must be released.
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
        };
        if (Environment.GetEnvironmentVariable("MOTI_SMOKE") != "1") Greet();
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) Dispatcher.BeginInvoke(Greet);
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionUnlock) Dispatcher.BeginInvoke(Greet);
    }

    private async void Greet()
    {
        if (_updating) return;
        SnapBack();
        KeepOnScreen();
        Topmost = false;
        Topmost = true;
        CloseCloud();
        BubbleButtons.Children.Clear();
        BubbleText.Text = Performance.Read(Greeting.For(DateTime.Now, _history.UserName)).Words;
        Act("wiggle");
        Bubble.IsOpen = true;
        _bubbleTimer.Stop();
        _bubbleTimer.Start();
        PlaySound("happy"); // The signature yip-yip.

        // Let the hello be read, then ask. A task already waiting is mentioned instead.
        await Task.Delay(TimeSpan.FromSeconds(4));
        if (_updating) return;
        if (!PlannedToday) StartPlan();
        else if (_history.Goals.FirstOrDefault(g => !g.Done) is { } goal)
            Ask($"Ready for '{goal.Text}'?", ("Start", () => StartGoal(goal)), ("Later", () => { }));
        else if (NextTask is { } task) Say($"Still on your list: {task.Text} ({Reminder.When(task.Due, DateTime.Now)})");

        // The network is often not ready the moment the laptop wakes.
        await Task.Delay(TimeSpan.FromSeconds(15));
        await CheckForUpdate(quiet: true);
    }

    private void HideBubble()
    {
        _bubbleTimer.Stop();
        Bubble.IsOpen = false;
    }
}
