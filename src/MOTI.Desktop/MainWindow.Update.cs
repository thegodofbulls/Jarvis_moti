using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using MOTI.Core.Updates;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private const string LatestRelease =
        "https://api.github.com/repos/thegodofbulls/Jarvis_moti/releases/latest";
    private static readonly string KeyFile = Path.Combine(DataFolder, "update.key");
    private bool _updating;

    private static int CurrentBuild => typeof(MainWindow).Assembly.GetName().Version?.Build ?? 0;

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(KeyFile) && !AskForKey()) return;
        await CheckForUpdate(quiet: false);
    }

    private void ForgetKey_Click(object sender, RoutedEventArgs e)
    {
        File.Delete(KeyFile);
        MessageBox.Show("The update key was removed from this PC.", "Moti");
    }

    // The key is encrypted by Windows so only this Windows account can read it.
    private bool AskForKey()
    {
        var box = new PasswordBox { Margin = new Thickness(0, 8, 0, 8) };
        var save = new Button { Content = "Save", IsDefault = true, Padding = new Thickness(16, 4, 16, 4) };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = "Paste your read-only GitHub key for Jarvis_moti:",
            TextWrapping = TextWrapping.Wrap,
        });
        panel.Children.Add(box);
        panel.Children.Add(save);
        var dialog = new Window
        {
            Title = "Moti updates", Content = panel, Width = 360, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
            ResizeMode = ResizeMode.NoResize,
        };
        save.Click += (_, _) => dialog.DialogResult = true;
        if (dialog.ShowDialog() != true || box.Password.Trim().Length == 0) return false;

        Directory.CreateDirectory(DataFolder);
        File.WriteAllBytes(KeyFile, ProtectedData.Protect(
            System.Text.Encoding.UTF8.GetBytes(box.Password.Trim()), null, DataProtectionScope.CurrentUser));
        return true;
    }

    private async Task CheckForUpdate(bool quiet)
    {
        if (_updating || !File.Exists(KeyFile)) return;
        _updating = true;
        try
        {
            var key = System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(
                File.ReadAllBytes(KeyFile), null, DataProtectionScope.CurrentUser));

            // .NET drops the Authorization header when GitHub redirects the download.
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Jarvis-Updater");
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);

            using var release = JsonDocument.Parse(await http.GetStringAsync(LatestRelease));
            var tag = release.RootElement.GetProperty("tag_name").GetString();
            if (!BuildTag.IsNewer(tag, CurrentBuild))
            {
                if (!quiet) MessageBox.Show("You already have the newest Moti.", "Moti");
                return;
            }

            if (MessageBox.Show("A new version of me is ready. Update now?", "Moti",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            var asset = release.RootElement.GetProperty("assets").EnumerateArray()
                .First(a => a.GetProperty("name").GetString() == "Moti.exe");
            // The user said yes, so any failure from here on must be visible.
            quiet = false;
            await Install(http, asset);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
            or UnauthorizedAccessException or CryptographicException or JsonException
            or InvalidOperationException or KeyNotFoundException
            or System.ComponentModel.Win32Exception)
        {
            if (!quiet)
                MessageBox.Show("Update failed. Check your internet and your key " +
                    "(right-click, Forget update key, to enter it again).\n\n" + ex.Message, "Moti");
        }
        finally
        {
            HideBubble();
            _updating = false;
        }
    }

    private async Task Install(HttpClient http, JsonElement asset)
    {
        var current = Environment.ProcessPath ?? throw new InvalidOperationException("Unknown app location.");
        var download = current + ".new";
        var old = current + ".old";

        ShowProgress(0);
        using var request = new HttpRequestMessage(HttpMethod.Get, asset.GetProperty("url").GetString());
        request.Headers.Accept.ParseAdd("application/octet-stream");
        using (var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            await using var file = File.Create(download);
            await using var body = await response.Content.ReadAsStreamAsync();
            var total = asset.GetProperty("size").GetInt64();
            var buffer = new byte[81920];
            long received = 0;
            var shown = -1;
            while (true)
            {
                using var stall = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                var count = await body.ReadAsync(buffer, stall.Token);
                if (count == 0) break;
                await file.WriteAsync(buffer.AsMemory(0, count));
                received += count;
                var percent = (int)(received * 100 / total);
                if (percent != shown) ShowProgress(shown = percent);
            }
        }

        // Refuse a damaged download.
        await using (var check = File.OpenRead(download))
        {
            var hash = "sha256:" + Convert.ToHexString(await SHA256.HashDataAsync(check)).ToLowerInvariant();
            var expected = asset.TryGetProperty("digest", out var digest) ? digest.GetString() : null;
            if (check.Length != asset.GetProperty("size").GetInt64() || (expected is not null && expected != hash))
                throw new IOException("The download was incomplete.");
        }

        // Windows allows renaming a running program, but not overwriting it.
        SaveHistory();
        File.Delete(old);
        File.Move(current, old);
        try
        {
            File.Move(download, current);
            Process.Start(current);
        }
        catch
        {
            File.Move(old, current, overwrite: true);
            throw;
        }
        Close();
    }

    private void ShowProgress(int percent)
    {
        SnapBack();
        _bubbleTimer.Stop(); // Stays up until the download ends.
        BubbleButtons.Children.Clear();
        BubbleText.Text = $"Downloading update... {percent}%";
        Bubble.IsOpen = true;
    }

    private static void RemoveOldVersion()
    {
        try
        {
            if (Environment.ProcessPath is { } path) File.Delete(path + ".old");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Still closing; it is removed on a later start.
        }
    }
}
