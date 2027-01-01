using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

/// <summary>
/// Now and then the fox leaves so he is not distracting: he walks to the side of the screen,
/// curls up under his tail and fades away. Later he peeks in and walks back.
/// A little head stays at the edge to call him back, and the tracking dot stays visible.
/// </summary>
public partial class MainWindow
{
    private bool _away;        // From the moment he starts leaving until he is fully back.
    private bool _returning;
    private int _trip;         // Changing it cancels any move still running.
    private double _homeLeft;
    private double _side = 1;  // 1 = right edge, -1 = left edge.
    private string? _pendingWords;
    private DateTime _backAt;
    private DateTime _nextTrip = NextTripTime();

    private static DateTime NextTripTime() => DateTime.UtcNow.AddMinutes(Random.Shared.Next(12, 26));

    private void CheckWander()
    {
        if (_away)
        {
            if (DateTime.UtcNow >= _backAt) _ = ComeBack();
            return;
        }
        if (_history.StayPut || DateTime.UtcNow < _nextTrip) return;
        if (_held || _walking || _updating || Bubble.IsOpen || CloudOpen) return;
        _ = Leave(TimeSpan.FromMinutes(Random.Shared.Next(3, 7)));
    }

    private void Hide_Click(object sender, RoutedEventArgs e)
    {
        if (!_away) _ = Leave(TimeSpan.FromMinutes(5));
    }

    private void Head_Click(object sender, MouseButtonEventArgs e)
    {
        if (_away) _ = ComeBack();
    }

    private async Task Leave(TimeSpan howLong)
    {
        _away = true;
        var trip = ++_trip;
        _backAt = DateTime.UtcNow + howLong;
        HideBubble();
        CloseCloud();

        _homeLeft = Left;
        var leftEdge = SystemParameters.VirtualScreenLeft;
        var rightEdge = leftEdge + SystemParameters.VirtualScreenWidth - Width;
        _side = Left - leftEdge < rightEdge - Left ? -1 : 1;
        Frames(Mood.Happy);
        if (!await Stroll(_side < 0 ? leftEdge : rightEdge, trip)) return;

        _animationTimer.Stop();
        var stageRow = (int)_stage;
        for (var pose = 0; pose < 3; pose++)
        {
            Sprite.Source = new CroppedBitmap(_curlSheet, new Int32Rect(pose * 32, stageRow * 32, 32, 32));
            if (!await Wait(pose == 2 ? 900 : 500, trip)) return;
        }
        for (var i = 9; i >= 0; i--)
        {
            Sprite.Opacity = i / 10.0;
            if (!await Wait(80, trip)) return;
        }

        Sprite.Visibility = Visibility.Hidden;
        ShowHead();
    }

    private async Task ComeBack()
    {
        if (!_away || _returning) return;
        _returning = true;
        var trip = ++_trip;
        Head.Visibility = Visibility.Collapsed;

        var hidden = _side * Sprite.Width;
        _lift.X = hidden;
        _lift.Y = 0;
        Sprite.Opacity = 1;
        Sprite.Visibility = Visibility.Visible;
        Frames(Mood.Happy);

        // Peek, duck back out, peek further, then step in.
        if (!await Slide(_side * 84, trip) || !await Wait(900, trip) ||
            !await Slide(hidden, trip) || !await Wait(500, trip) ||
            !await Slide(_side * 60, trip) || !await Wait(700, trip) ||
            !await Slide(0, trip)) return;

        PlaySound("happy");
        if (!await Stroll(_homeLeft, trip)) return;
        SnapBack();
    }

    private void ShowHead()
    {
        var frame = SpriteAnimation.For(Mood.Happy, false, _stage)[0];
        const int size = SpriteAnimation.FrameSize;
        Head.Source = new CroppedBitmap(_sheet, new Int32Rect(frame.Column * size, frame.Row * size + 1, size, 22));
        Head.HorizontalAlignment = _side < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        Head.Visibility = Visibility.Visible;
    }

    /// <summary>Puts him back straight away, ending whatever part of a trip is running.</summary>
    private void SnapBack()
    {
        if (!_away) return;
        _trip++;
        _away = false;
        _returning = false;
        _lift.X = 0;
        _lift.Y = 0;
        Sprite.Opacity = 1;
        Sprite.Visibility = Visibility.Visible;
        Head.Visibility = Visibility.Collapsed;
        Left = _homeLeft;
        KeepOnScreen();
        _nextTrip = NextTripTime();
        Play(held: false);

        if (_pendingWords is not { } words) return;
        _pendingWords = null;
        Say(words);
    }

    /// <summary>Animates a standing mood while Play is switched off.</summary>
    private void Frames(Mood mood)
    {
        _frames = SpriteAnimation.For(mood, false, _stage);
        ShowFrame(0);
    }

    private async Task<bool> Wait(int milliseconds, int trip)
    {
        await Task.Delay(milliseconds);
        return trip == _trip;
    }

    private async Task<bool> Stroll(double target, int trip)
    {
        var from = Left;
        var steps = (int)Math.Clamp(Math.Abs(target - from) / 10, 1, 60);
        for (var i = 1; i <= steps; i++)
        {
            Left = from + (target - from) * i / steps;
            _lift.Y = i % 2 == 0 ? -6 : 0;
            if (!await Wait(60, trip)) return false;
        }
        _lift.Y = 0;
        return true;
    }

    private async Task<bool> Slide(double target, int trip)
    {
        var from = _lift.X;
        for (var i = 1; i <= 12; i++)
        {
            _lift.X = from + (target - from) * i / 12;
            if (!await Wait(30, trip)) return false;
        }
        return true;
    }
}
