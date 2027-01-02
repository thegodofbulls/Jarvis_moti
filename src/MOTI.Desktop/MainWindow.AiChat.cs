using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private const string ChatUrl = "https://iuqptbbblzbzxcndemoo.supabase.co/functions/v1/chat";
    private static string InviteFile => Path.Combine(DataFolder, "ai.key");
    private readonly List<(string Role, string Content)> _chat = []; // Saved encrypted on this PC.
    private const string ChatNote = "Your chat, reminders and what I remember go to Google's free AI, which may keep them. Web searches go to Tavily. Don't type private things.";
    private static string ChatFile => Path.Combine(DataFolder, "chat.dat");
    private CloudWindow _cloud = null!;
    private bool _expanded;
    private bool _sending;
    private string _notice = ""; // A hint or error from the app itself, never sent to the AI.

    private bool CloudOpen => _cloud.IsVisible;

    private void SetUpCloud()
    {
        _cloud = new CloudWindow();
        LoadChat();
        _cloud.CloseButton.Click += (_, _) => CloseCloud();
        _cloud.ExpandButton.Click += (_, _) => Expand(!_expanded);
        _cloud.SendButton.Click += async (_, _) => await SendFromCloud();
        _talkTimer.Tick += TalkTimedOut;
        _cloud.SizeChanged += (_, _) => PlaceCloud();
    }

    private void AiChat_Click(object sender, RoutedEventArgs e) => OpenCloud(expanded: true);

    private void OpenCloud(bool expanded)
    {
        HideBubble();
        ResetTalk();
        _notice = File.Exists(InviteFile)
            ? _chat.Count == 0 ? "*ears up* What's on your mind?" : ""
            : "Type your invite code and press Enter.";
        _cloud.Show();
        Expand(expanded);
        PlaceCloud();
        _cloud.Activate();
        _cloud.Input.Focus();
    }

    private void CloseCloud()
    {
        ResetTalk();
        _cloud.Hide();
    }

    private void Expand(bool expanded)
    {
        _expanded = expanded;
        _cloud.Cloud.Width = expanded ? 340 : 250;
        _cloud.Scroll.MaxHeight = expanded ? 300 : _talking ? 240 : 110;
        _cloud.Scroll.MinHeight = expanded ? 300 : 0;
        _cloud.TrackingLabel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        _cloud.ExpandButton.Content = expanded ? "⤡" : "⤢";
        _cloud.ExpandButton.ToolTip = expanded ? "Make small" : "Expand";
        ShowChat();
    }

    /// <summary>Keeps the cloud just above the fox and on the screen.</summary>
    private void PlaceCloud()
    {
        var left = SystemParameters.VirtualScreenLeft;
        var top = SystemParameters.VirtualScreenTop;
        var right = left + SystemParameters.VirtualScreenWidth;
        _cloud.Left = Math.Clamp(Left + Width / 2 - _cloud.ActualWidth / 2, left, Math.Max(left, right - _cloud.ActualWidth));
        var above = Top + Height - Sprite.Height - _cloud.ActualHeight;
        _cloud.Top = above >= top ? above : Top + Height;
    }

    /// <summary>The small cloud shows the latest message; the big one shows them all.</summary>
    private void ShowChat()
    {
        _cloud.Lines.Children.Clear();
        _cloud.InputBox.Visibility = !_talking || _answer is not null ? Visibility.Visible : Visibility.Collapsed;
        _cloud.NoteLabel.Text = !_talking ? ChatNote : AiReady ? "Your goals go to Google's AI so I can help." : "This stays on your PC.";
        if (_talking)
        {
            // The last exchange is enough; the question is at the bottom.
            foreach (var (text, mine) in _talk.TakeLast(_expanded ? 20 : 2)) AddLine(text, mine);
        }
        else
        {
            foreach (var (role, content) in _expanded ? _chat : _chat.TakeLast(1).ToList()) AddLine(content, role == "user");
            if (_notice.Length > 0) AddLine(Performance.Read(_notice).Words, false);
        }
        _cloud.Scroll.ScrollToEnd();
    }

    private void AddLine(string text, bool mine) => _cloud.Lines.Children.Add(new Border
    {
        Background = mine ? Shade(255, 224, 178) : Shade(246, 238, 226),
        CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 6, 10, 6),
        Margin = new Thickness(mine ? 30 : 0, 0, mine ? 0 : 30, 6),
        HorizontalAlignment = mine ? HorizontalAlignment.Right : HorizontalAlignment.Left,
        Child = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 12 },
    });

    private static void SaveCode(string code)
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllBytes(InviteFile, ProtectedData.Protect(
            Encoding.UTF8.GetBytes(code.Trim()), null, DataProtectionScope.CurrentUser));
    }

    private async Task SendFromCloud()
    {
        var text = _cloud.Input.Text.Trim();
        if (text.Length == 0 || _sending) return;
        _cloud.Input.Text = "";

        if (_talking)
        {
            if (_answer is not { } answerWith) return;
            _talk.Add((_talk[^1].Text.Contains("invite code") ? "••••••" : text, true));
            _answer = null;
            _cloud.Choices.Children.Clear();
            answerWith(text);
            return;
        }

        if (!File.Exists(InviteFile))
        {
            SaveCode(text);
            _notice = "Code saved. Say hello!";
            ShowChat();
            return;
        }

        _sending = true;
        _cloud.Choices.Children.Clear();
        _cloud.SendButton.IsEnabled = false;
        _chat.Add(("user", text));
        _notice = "...";
        ShowChat();
        var (ok, answer) = await SendChat();
        if (ok)
        {
            var (unplanned, suggested) = ChatReply.Goal(answer);
            var (words, reminders, facts) = ChatReply.Read(unplanned, DateTime.Now);
            foreach (var reminder in reminders)
            {
                _history.Reminders.Add(reminder);
                words += $"\n(Reminder set: {reminder.Text}, {Reminder.When(reminder.Due, DateTime.Now)})";
            }
            foreach (var fact in facts.Where(f => !_history.Facts.Contains(f)))
            {
                _history.Facts.Add(fact);
                words += $"\n(I'll remember: {fact})";
            }
            if (_history.Facts.Count > 30) _history.Facts.RemoveRange(0, _history.Facts.Count - 30);
            if (reminders.Count > 0 || facts.Count > 0) SaveHistory();
            var (move, spoken) = Performance.Read(words.Trim());
            _chat.Add(("assistant", spoken));
            _notice = "";
            SaveChat();
            Act(move.Length > 0 ? move : "hop");
            OfferGoal(suggested);
        }
        else
        {
            _chat.RemoveAt(_chat.Count - 1);
            _cloud.Input.Text = text; // Nothing typed is lost.
            _notice = answer;
        }
        _sending = false;
        _cloud.SendButton.IsEnabled = true;
        ShowChat();
    }

    private async Task<(bool Ok, string Text)> SendChat(string? coachPrompt = null)
    {
        try
        {
            var code = Encoding.UTF8.GetString(ProtectedData.Unprotect(
                File.ReadAllBytes(InviteFile), null, DataProtectionScope.CurrentUser));
            var body = JsonSerializer.Serialize(new
            {
                mode = coachPrompt is null ? "chat" : "coach",
                messages = (coachPrompt is null ? _chat.TakeLast(15) : [("user", coachPrompt)])
                    .Select(m => new { role = m.Item1, content = m.Item2 }),
                context = new
                {
                    pet = PetName,
                    now = DateTime.Now.ToString("yyyy-MM-dd HH:mm dddd", CultureInfo.InvariantCulture),
                    memory = _history.Facts,
                    goals = AiReady && PlannedToday
                        ? _history.Goals.Select(g => (g.Done ? "done: " : "open: ") + g.Text)
                        : [],
                    reminders = _history.Reminders.OrderBy(r => r.Due).Take(10)
                        .Select(r => $"{r.Due.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} {r.Text}"),
                    user = _history.UserName,
                    minutes = (int)(_history.Progress.ProductiveSeconds / 60),
                    task = NextTask?.Text ?? "",
                },
            });

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            using var request = new HttpRequestMessage(HttpMethod.Post, ChatUrl)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("x-invite-code", code);
            using var response = await http.SendAsync(request);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (response.IsSuccessStatusCode) return (true, json.RootElement.GetProperty("reply").GetString() ?? "");

            // A wrong code is forgotten so it can be typed again.
            if ((int)response.StatusCode == 401) File.Delete(InviteFile);
            return (false, json.RootElement.GetProperty("error").GetString() ?? "Something went wrong.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
            or JsonException or CryptographicException or KeyNotFoundException or FormatException
            or UnauthorizedAccessException or InvalidOperationException)
        {
            return (false, "I couldn't reach the chat server. Check your internet and try again.");
        }
    }

    private void SaveChat()
    {
        try
        {
            if (_chat.Count > 40) _chat.RemoveRange(0, _chat.Count - 40);
            var json = JsonSerializer.Serialize(_chat.Select(m => new[] { m.Role, m.Content }));
            Directory.CreateDirectory(DataFolder);
            File.WriteAllBytes(ChatFile, ProtectedData.Protect(
                Encoding.UTF8.GetBytes(json), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            // Saved again after the next message.
        }
    }

    private void LoadChat()
    {
        try
        {
            if (!File.Exists(ChatFile)) return;
            var json = Encoding.UTF8.GetString(ProtectedData.Unprotect(
                File.ReadAllBytes(ChatFile), null, DataProtectionScope.CurrentUser));
            foreach (var m in JsonSerializer.Deserialize<string[][]>(json) ?? [])
                if (m.Length == 2) _chat.Add((m[0], m[1]));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            _chat.Clear(); // A damaged file only loses the old chat.
        }
    }
}
