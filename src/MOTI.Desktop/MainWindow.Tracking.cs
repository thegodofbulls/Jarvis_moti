using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using MOTI.Core.Activity;
using MOTI.Core.Companion;
using MOTI.Desktop.Tracking;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private sealed class History
    {
        public MOTI.Core.Experience.ProgressState Progress { get; set; } = new();
        public string UserName { get; set; } = "";
        public string PetName { get; set; } = "";
        public List<MOTI.Core.Companion.Reminder> Reminders { get; set; } = [];
        public Dictionary<string, double> ProductiveByDay { get; set; } = [];
        public string Coat { get; set; } = "";
        public List<MOTI.Core.Companion.Goal> Goals { get; set; } = [];
        public string GoalsDay { get; set; } = "";
        public string ReviewedDay { get; set; } = "";
        public bool AiOff { get; set; }   // The fox thinks with AI unless switched off,
        public bool AiTold { get; set; }  // and only after saying where the words go.
        public bool AiApps { get; set; }  // So does the name of the app in front.
        public string CoachStyle { get; set; } = "Coach";
        public List<string> Facts { get; set; } = []; // Things he was told to remember.
        public bool Consented { get; set; }
        public bool Muted { get; set; }
        public bool StayPut { get; set; }
        public bool AskedAutoStart { get; set; }
        public string Day { get; set; } = "";
        public double MoodPoints { get; set; }
        // Day -> program name -> seconds. Window titles are never stored.
        public Dictionary<string, Dictionary<string, double>> Seconds { get; set; } = [];
    }

    private static readonly string DataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Moti");
    private static string HistoryFile => Path.Combine(DataFolder, "history.json");
    private static string RulesFile => Path.Combine(DataFolder, "rules.txt");

    private readonly IActivitySource _source = new WindowsActivitySource();
    private readonly DispatcherTimer _trackingTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch _clock = new();
    private History _history = new();
    private HappinessEngine _engine = new();
    private ActivityRules _rules = ActivityRules.Parse(ActivityRules.DefaultText);
    private DateTime _rulesRead;
    private DateTime _lastSave = DateTime.UtcNow;
    private bool _paused;

    private static string Today => DateTime.Now.ToString("yyyy-MM-dd");

    private void StartTracking()
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            if (!File.Exists(RulesFile)) File.WriteAllText(RulesFile, ActivityRules.DefaultText);
            if (File.Exists(HistoryFile))
                _history = JsonSerializer.Deserialize<History>(File.ReadAllText(HistoryFile)) ?? new History();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _history = new History();
        }

        if (!_history.Consented)
        {
            var answer = MessageBox.Show(
                "To react to your day, Moti reads which program is in front, its window title " +
                "(to tell websites apart) and how long you have been idle.\n\n" +
                "Titles are never saved. No keystrokes or screenshots. Everything stays on this PC.\n\n" +
                "Start tracking?",
                "Moti", MessageBoxButton.YesNo, MessageBoxImage.Question);
            _history.Consented = answer == MessageBoxResult.Yes;
            SetPaused(!_history.Consented);
        }

        ApplyProfile();
        _engine = new HappinessEngine(_history.Day == Today ? _history.MoodPoints : 0);
        _trackingTimer.Tick += (_, _) => Track();
        _clock.Start();
        _trackingTimer.Start();
        RefreshStage();
        Track();

        RemoveOldVersion();
        SetUpStartup();
    }

    private void Track()
    {
        // Capped so that waking from sleep does not count hours of activity.
        var elapsed = TimeSpan.FromSeconds(Math.Min(_clock.Elapsed.TotalSeconds, 5));
        _clock.Restart();
        CheckReminders();
        CheckWander();

        if (_paused)
        {
            ShowMood(Mood.Sleepy);
            ShowTracking("Tracking: paused", false);
            return;
        }

        var sample = _source.Sample();
        // Clicking Jarvis himself should not count as activity.
        if (sample is null) return;

        ReloadRules();
        if (_history.Day != Today)
        {
            _history.Day = Today;
            _engine = new HappinessEngine();
        }

        var category = _rules.Classify(sample.ProcessName, sample.WindowTitle);
        var levelBefore = _engine.Level;
        var mood = _engine.Update(category, sample.IdleTime, elapsed);
        _history.MoodPoints = _engine.Points;

        if (sample.IdleTime < HappinessEngine.SleepAfter)
        {
            if (!_history.Seconds.TryGetValue(Today, out var apps)) _history.Seconds[Today] = apps = [];
            apps[sample.ProcessName] = apps.GetValueOrDefault(sample.ProcessName) + elapsed.TotalSeconds;
        }

        mood = UpdateProgress(category, sample.IdleTime, elapsed, mood);
        ShowMood(mood);
        if (_engine.Level != levelBefore && _session is null && !_away && !(Bubble.IsOpen && BubbleButtons.Children.Count > 0))
        {
            Say(HappinessEngine.Explain(_engine.Level, _engine.Level > levelBefore));
            Act(_engine.Level > levelBefore ? "hop" : "slump");
        }
        React(sample, category);
        CoachTick(sample, category, elapsed);
        Chat(category, sample.IdleTime, elapsed);
        ShowTracking($"Tracking: on\n{sample.ProcessName} ({category.ToString().ToLowerInvariant()})\n" +
                     $"{_engine.StageName} (stage {_engine.Level} of 7)", true);

        if (DateTime.UtcNow - _lastSave > TimeSpan.FromMinutes(1)) SaveHistory();
    }

    private void ShowMood(Mood mood)
    {
        if (_held || mood == _mood || DateTime.UtcNow < _reactionUntil) return;
        if (!_away && _soundPolicy.ShouldPlay(_mood, mood, DateTimeOffset.Now))
            PlaySound(mood.ToString().ToLowerInvariant() is var cue && cue == "focused" ? "happy" : cue);
        _mood = mood;
        Play(held: false);
        _cloud.MoodLabel.Text = $"Mood: {_mood}";
    }

    private void ShowTracking(string text, bool on)
    {
        _cloud.TrackingLabel.Text = text;
        TrackingDot.Fill = on ? Brushes.LimeGreen : Brushes.Gray;
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        PauseItem.Header = paused ? "Resume tracking" : "Pause tracking";
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        SetPaused(!_paused);
        if (!_paused) _history.Consented = true;
        Track();
        SaveHistory();
    }

    private void ReloadRules()
    {
        try
        {
            var written = File.GetLastWriteTimeUtc(RulesFile);
            if (written == _rulesRead || !File.Exists(RulesFile)) return;
            _rules = ActivityRules.Parse(File.ReadAllText(RulesFile));
            _rulesRead = written;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Keep the previous rules; try again on the next tick.
        }
    }

    private void DeleteHistory_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Delete all saved activity history?", "Moti",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        _history.Seconds.Clear();
        _history.ProductiveByDay.Clear();
        _engine = new HappinessEngine();
        _history.MoodPoints = 0;
        SaveHistory();
    }

    private void SaveHistory()
    {
        try
        {
            File.WriteAllText(HistoryFile, JsonSerializer.Serialize(_history));
            _lastSave = DateTime.UtcNow;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Saving is retried on the next tick.
        }
    }
}
