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
    private readonly BitmapImage _original =
        new(new Uri("pack://application:,,,/Assets/moti-sprites.png"));
    private BitmapSource _sheet = null!;
    private readonly BitmapImage _curlOriginal =
        new(new Uri("pack://application:,,,/Assets/moti-curl.png"));
    private BitmapSource _curlSheet = null!;
    private readonly DispatcherTimer _animationTimer = new();

    private IReadOnlyList<SpriteFrame> _frames = [];
    private int _frameIndex;
    private Mood _mood = Mood.Happy;
    private Point? _pressPoint;
    private bool _held;

    public MainWindow()
    {
        InitializeComponent();
        SetUpCloud();

        var area = SystemParameters.WorkArea;
        MoveTo(WindowPlacement.BottomRight(
            new ScreenArea(area.Left, area.Top, area.Width, area.Height), Width, Height, 24));

        _sheet = _original;
        _curlSheet = _curlOriginal;
        StartMotion();
        _animationTimer.Tick += (_, _) => ShowFrame(_frameIndex + 1);
        Play(held: false);
        UpdateStatus("Drag me anywhere. Right-click for options.");
        Loaded += (_, _) =>
        {
            StartTracking();
            // Used by the build to open the cloud and photograph it.
            if (Environment.GetEnvironmentVariable("MOTI_SMOKE") != "1") return;
            OpenPlan(activate: false);
            _ = Leave(TimeSpan.FromMinutes(5));
        };
        Closed += (_, _) => SaveHistory();
    }

    private void Play(bool held)
    {
        _held = held;
        if (_away) return; // The leaving and peeking moves pick their own frames.
        _frames = SpriteAnimation.For(_mood, held, _stage);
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
        if (_away) return;
        if (e.ClickCount == 2)
        {
            _pressPoint = null;
            OpenCloud(expanded: true);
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
        CloseCloud();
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
        if (CloudOpen) CloseCloud();
        else OpenCloud(expanded: false);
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

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        CloseCloud();
        Close();
    }

    private void UpdateStatus(string message)
    {
        _cloud.LevelLabel.Text = $"{PetName}  •  LVL {Progress.Level} {_stage}";
        _cloud.MoodLabel.Text = $"Mood: {_mood}";
        _cloud.XpBar.Value = Progress.XpIntoLevel;
        _cloud.XpLabel.Text = $"{Progress.XpIntoLevel}/{ExperienceProgress.XpPerLevel} XP";
        _cloud.MessageLabel.Text = message;
    }
}
