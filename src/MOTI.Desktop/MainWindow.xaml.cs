using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MOTI.Core.Companion;
using MOTI.Core.Experience;
using MOTI.Core.Layout;

namespace MOTI.Desktop;

public partial class MainWindow : Window
{
    private readonly BitmapImage _sheet =
        new(new Uri("pack://application:,,,/Assets/moti-sprites.png"));
    private readonly DispatcherTimer _animationTimer = new();

    private IReadOnlyList<SpriteFrame> _frames = [];
    private int _frameIndex;
    private Mood _mood = Mood.Happy;
    private ExperienceProgress _progress = new(0);
    private Point? _pressPoint;
    private bool _held;

    public MainWindow()
    {
        InitializeComponent();

        var area = SystemParameters.WorkArea;
        MoveTo(WindowPlacement.BottomRight(
            new ScreenArea(area.Left, area.Top, area.Width, area.Height), Width, Height, 24));

        _animationTimer.Tick += (_, _) => ShowFrame(_frameIndex + 1);
        Play(held: false);
        UpdateStatus("Drag me anywhere. Right-click for options.");
        Loaded += (_, _) => StartTracking();
        Closed += (_, _) => SaveHistory();
    }

    private void Play(bool held)
    {
        _held = held;
        _frames = SpriteAnimation.For(_mood, held);
        ShowFrame(0);
    }

    private void ShowFrame(int index)
    {
        _frameIndex = index % _frames.Count;
        var frame = _frames[_frameIndex];
        const int size = SpriteAnimation.FrameSize;
        Sprite.Source = new CroppedBitmap(_sheet,
            new Int32Rect(frame.Column * size, frame.Row * size, size, size));

        _animationTimer.Stop();
        _animationTimer.Interval = TimeSpan.FromMilliseconds(frame.Milliseconds);
        _animationTimer.Start();
    }

    private void Sprite_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            _pressPoint = null;
            AwardDemoXp(10);
            StatusPopup.IsOpen = true;
            return;
        }

        _pressPoint = e.GetPosition(this);
        Sprite.CaptureMouse();
    }

    private void Sprite_MouseMove(object sender, MouseEventArgs e)
    {
        if (_pressPoint is not { } start || e.LeftButton != MouseButtonState.Pressed) return;

        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        _pressPoint = null;
        Sprite.ReleaseMouseCapture();
        StatusPopup.IsOpen = false;
        Bubble.IsOpen = false;
        Play(held: true);
        try
        {
            DragMove(); // Returns when the mouse button is released.
        }
        catch (InvalidOperationException)
        {
            // The button was released before the drag could start.
        }
        finally
        {
            KeepOnScreen();
            Play(held: false);
        }
    }

    private void Sprite_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        Sprite.ReleaseMouseCapture();
        if (_pressPoint is null) return;

        _pressPoint = null;
        StatusPopup.IsOpen = !StatusPopup.IsOpen;
        PlaySound("click");
    }

    private void KeepOnScreen()
    {
        var desktop = new ScreenArea(
            SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        MoveTo(WindowPlacement.KeepInside(desktop, Left, Top, Width, Height));
    }

    private void MoveTo(ScreenPoint point)
    {
        Left = point.Left;
        Top = point.Top;
    }

    private void ToggleStatus_Click(object sender, RoutedEventArgs e) =>
        StatusPopup.IsOpen = !StatusPopup.IsOpen;

    private void Mood_Click(object sender, RoutedEventArgs e)
    {
        _mood = Enum.Parse<Mood>((string)((MenuItem)sender).Tag);
        _previewUntil = DateTime.UtcNow.AddSeconds(8);
        Play(held: false);
        PlaySound(_mood == Mood.Focused ? "happy" : _mood.ToString().ToLowerInvariant());
        UpdateStatus("Mood preview.");
    }

    private void EarnXp_Click(object sender, RoutedEventArgs e)
    {
        AwardDemoXp(25);
        StatusPopup.IsOpen = true;
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        _progress = new ExperienceProgress(0);
        UpdateStatus("Demo progress reset.");
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        StatusPopup.IsOpen = false;
        Close();
    }

    private void AwardDemoXp(int amount)
    {
        var before = _progress.Level;
        _progress = _progress.Add(amount);
        UpdateStatus(_progress.Level > before ? "Level up!" : $"+{amount} demo XP");
    }

    private void UpdateStatus(string message)
    {
        LevelLabel.Text = $"JARVIS  •  LVL {_progress.Level}";
        MoodLabel.Text = $"Mood: {_mood}";
        XpBar.Value = _progress.XpIntoLevel;
        XpLabel.Text = $"{_progress.XpIntoLevel}/{ExperienceProgress.XpPerLevel} XP (demo, not saved)";
        MessageLabel.Text = message;
    }
}
