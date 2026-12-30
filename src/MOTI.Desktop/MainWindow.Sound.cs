using System.Media;
using System.Windows;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private readonly Dictionary<string, SoundPlayer> _sounds = [];
    private readonly SoundPolicy _soundPolicy = new();

    private void PlaySound(string name)
    {
        if (_history.Muted) return;
        if (!_sounds.TryGetValue(name, out var player))
        {
            var resource = Application.GetResourceStream(
                new Uri($"pack://application:,,,/Assets/{name}.wav"));
            player = new SoundPlayer(resource.Stream);
            player.Load();
            _sounds[name] = player;
        }
        player.Play(); // Plays in the background.
    }

    private void Mute_Click(object sender, RoutedEventArgs e)
    {
        _history.Muted = !_history.Muted;
        MuteItem.Header = _history.Muted ? "Unmute sounds" : "Mute sounds";
        SaveHistory();
    }
}
