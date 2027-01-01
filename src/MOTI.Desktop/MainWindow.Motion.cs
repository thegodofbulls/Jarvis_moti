using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

/// <summary>Body language on top of the sprite frames: hops, wiggles, tilts and short walks.</summary>
public partial class MainWindow
{
    private readonly TranslateTransform _lift = new();
    private readonly RotateTransform _lean = new();
    private readonly ScaleTransform _squash = new(1, 1);
    private readonly DispatcherTimer _motionTimer = new();
    private bool _walking;

    private void StartMotion()
    {
        Sprite.RenderTransformOrigin = new Point(0.5, 1);
        Sprite.RenderTransform = new TransformGroup { Children = { _squash, _lean, _lift } };
        _motionTimer.Tick += (_, _) =>
        {
            _motionTimer.Interval = TimeSpan.FromSeconds(Random.Shared.Next(2, 6));
            if (_held || _paused || _away) return;
            Act(_mood switch
            {
                Mood.Excited => Pick("cheer", "hop", "wiggle", "walk"),
                // Each good stage moves a bit more than the one before.
                Mood.Happy => _engine.Level switch
                {
                    6 => Pick("hop", "wiggle", "walk", "cheer"),
                    5 => Pick("hop", "tilt", "walk"),
                    _ => Pick("tilt", "stretch", "breathe"),
                },
                Mood.Focused => Pick("tilt", "stretch"),
                Mood.Bored => Pick("stretch", "tilt", "walk"),
                Mood.Sad => "slump",
                _ => "breathe",
            });
        };
        _motionTimer.Interval = TimeSpan.FromSeconds(2);
        _motionTimer.Start();
    }

    private static DoubleAnimation Swing(double to, int ms, int times = 1) => new(to, TimeSpan.FromMilliseconds(ms))
    {
        AutoReverse = true,
        RepeatBehavior = new RepeatBehavior(times),
        EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        FillBehavior = FillBehavior.Stop,
    };

    private void Act(string move)
    {
        if (_held || _away) return;
        switch (move)
        {
            case "hop":
                _lift.BeginAnimation(TranslateTransform.YProperty, Swing(-20, 180));
                _squash.BeginAnimation(ScaleTransform.ScaleYProperty, Swing(1.1, 180));
                break;
            case "cheer":
                _lift.BeginAnimation(TranslateTransform.YProperty, Swing(-22, 160, 3));
                _lean.BeginAnimation(RotateTransform.AngleProperty, Swing(8, 160, 3));
                break;
            case "wiggle":
                _lean.BeginAnimation(RotateTransform.AngleProperty, Swing(9, 110, 4));
                break;
            case "tilt":
                _lean.BeginAnimation(RotateTransform.AngleProperty, Swing(Random.Shared.Next(2) == 0 ? 12 : -12, 600));
                break;
            case "stretch":
                _squash.BeginAnimation(ScaleTransform.ScaleYProperty, Swing(1.14, 500));
                break;
            case "slump":
                _squash.BeginAnimation(ScaleTransform.ScaleYProperty, Swing(0.86, 900));
                break;
            case "breathe":
                _squash.BeginAnimation(ScaleTransform.ScaleYProperty, Swing(1.05, 1500));
                break;
            case "walk":
                _ = Walk();
                break;
        }
    }

    private async Task Walk()
    {
        if (_walking || Bubble.IsOpen || StatusPopup.IsOpen) return;
        _walking = true;
        var step = Random.Shared.Next(2) == 0 ? 4 : -4;
        for (var i = 0; i < 14 && !_held && !_away; i++)
        {
            Left += step;
            _lift.Y = i % 2 == 0 ? -6 : 0;
            await Task.Delay(70);
        }
        _lift.Y = 0;
        if (!_held && !_away) KeepOnScreen();
        _walking = false;
    }
}
