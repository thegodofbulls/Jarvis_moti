using System.Windows;
using System.Windows.Controls;
using MOTI.Core.Activity;
using MOTI.Core.Companion;
using MOTI.Core.Experience;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private FocusSession? _session;
    private string _sessionName = "";
    private GrowthStage _stage = GrowthStage.Kit;

    private ExperienceProgress Progress => new(_history.Progress.TotalXp);

    private void Session_Click(object sender, RoutedEventArgs e)
    {
        if (_paused)
        {
            Say("Resume tracking first so I can count it.");
            return;
        }
        _sessionName = (string)((MenuItem)sender).Tag;
        _session = new FocusSession();
        _goalSession = false;
        Say($"{_sessionName} session: 30 minutes. Let's go!");
        PlaySound("happy");
    }

    private void StopSession_Click(object sender, RoutedEventArgs e)
    {
        if (_session is null) return;
        _session = null;
        Say("Session stopped. No worries.");
    }

    /// <summary>Adds session and goal time, and returns the mood to show.</summary>
    private Mood UpdateProgress(ActivityCategory category, TimeSpan idle, TimeSpan elapsed, Mood mood)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var levelBefore = Progress.Level;
        var earned = Rewards.Tick(_history.Progress, today, category, idle, elapsed);

        if (_session is not null)
        {
            _session.Tick(category, idle, elapsed);
            // Drifting changes his mood gradually, through the usual levels.
            if (FocusSession.Counts(category, idle)) mood = Mood.Focused;
            if (_session.IsComplete)
            {
                earned += Rewards.CompleteSession(_history.Progress, today);
                _session = null;
                mood = Mood.Excited;
            }
        }

        if (earned > 0)
        {
            var grew = Growth.For(Progress.Level) != Growth.For(levelBefore);
            Say(grew ? $"+{earned} XP. Look, I grew!"
                : Progress.Level > levelBefore ? $"+{earned} XP. Level {Progress.Level}!" : $"+{earned} XP. Nice work!");
            PlaySound("excited");
            SaveHistory();
        }

        _history.ProductiveByDay[_history.Progress.Day] = _history.Progress.ProductiveSeconds;
        RefreshStage();
        UpdateStatus(_session is null
            ? $"Today: {_history.Progress.ProductiveSeconds / 60:0}/{Rewards.DailyGoal.TotalMinutes:0} productive min. Streak: {_history.Progress.Streak}"
            : $"{_sessionName}: {Math.Ceiling((FocusSession.Length - _session.Done).TotalMinutes):0} min left");
        return mood;
    }

    private void RefreshStage()
    {
        var stage = Growth.For(Progress.Level);
        if (_held || stage == _stage) return;
        _stage = stage;
        Play(held: false);
    }

    private void Say(string text)
    {
        var (move, words) = Performance.Read(text);
        text = words;
        if (move.Length > 0) Act(move);
        if (_updating) return;
        if (_away)
        {
            _pendingWords = text;
            _ = ComeBack();
            return;
        }
        if (CloudOpen)
        {
            _cloud.MessageLabel.Text = text; // No bubble over the chat.
            return;
        }
        BubbleButtons.Children.Clear();
        _bubbleTimer.Interval = TimeSpan.FromSeconds(8);
        BubbleText.Text = text;
        Bubble.IsOpen = true;
        _bubbleTimer.Stop();
        _bubbleTimer.Start();
    }
}
