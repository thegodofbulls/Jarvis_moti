using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private const string ChatUrl = "https://iuqptbbblzbzxcndemoo.supabase.co/functions/v1/chat";
    private static readonly string InviteFile = Path.Combine(DataFolder, "ai.key");
    private readonly List<(string Role, string Content)> _chat = []; // Memory only, gone on exit.
    private Window? _chatWindow;

    private void AiChat_Click(object sender, RoutedEventArgs e)
    {
        if (_chatWindow is not null)
        {
            _chatWindow.Activate();
            return;
        }

        var lines = new StackPanel();
        var scroll = new ScrollViewer { Content = lines, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        void Show(string text, bool mine)
        {
            lines.Children.Add(new Border
            {
                Background = mine ? Shade(210, 230, 255) : Shade(255, 236, 204),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(8), MaxWidth = 280,
                Margin = new Thickness(0, 0, 0, 6),
                HorizontalAlignment = mine ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Child = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            });
            scroll.ScrollToEnd();
        }

        var hasCode = File.Exists(InviteFile);
        var input = new TextBox { MaxLength = 1000, Padding = new Thickness(4) };
        var send = new Button { Content = "Send", IsDefault = true, Width = 64, Margin = new Thickness(6, 0, 0, 0) };
        var bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(send, Dock.Right);
        bottom.Children.Add(send);
        bottom.Children.Add(input);

        var note = new TextBlock
        {
            Text = "What you type, your name, today's productive minutes and your next task are sent to Google's free Gemini AI. Google may keep them and use them to improve its products, so don't type anything private. Window titles are not sent.",
            TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray, FontSize = 10, Margin = new Thickness(0, 0, 0, 8),
        };
        var layout = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(note, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        layout.Children.Add(note);
        layout.Children.Add(bottom);
        layout.Children.Add(scroll);

        foreach (var (role, content) in _chat) Show(content, role == "user");
        if (!hasCode) Show("Type your invite code and press Send.", false);
        else if (_chat.Count == 0) Show("Hi! What's on your mind?", false);

        send.Click += async (_, _) =>
        {
            var text = input.Text.Trim();
            if (text.Length == 0) return;
            input.Text = "";

            if (!File.Exists(InviteFile))
            {
                Directory.CreateDirectory(DataFolder);
                File.WriteAllBytes(InviteFile, ProtectedData.Protect(
                    Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
                Show("Code saved. Say hello!", false);
                return;
            }

            send.IsEnabled = false;
            Show(text, true);
            _chat.Add(("user", text));
            var (ok, answer) = await SendChat();
            if (ok)
            {
                var (words, reminders) = ChatReply.Read(answer, DateTime.Now);
                foreach (var reminder in reminders)
                {
                    _history.Reminders.Add(reminder);
                    words += $"\n(Reminder set: {reminder.Text}, {reminder.Due:ddd HH:mm})";
                }
                if (reminders.Count > 0) SaveHistory();
                answer = words.Trim();
            }
            Show(answer, false);
            if (ok)
            {
                _chat.Add(("assistant", answer));
                Act("hop");
            }
            else _chat.RemoveAt(_chat.Count - 1);
            send.IsEnabled = true;
        };

        _chatWindow = new Window
        {
            Title = $"Chat with {PetName}", Width = 360, Height = 480, Content = layout,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        _chatWindow.Closed += (_, _) => _chatWindow = null;
        _chatWindow.Show();
        input.Focus();
    }

    private async Task<(bool Ok, string Text)> SendChat()
    {
        try
        {
            var code = Encoding.UTF8.GetString(ProtectedData.Unprotect(
                File.ReadAllBytes(InviteFile), null, DataProtectionScope.CurrentUser));
            var body = JsonSerializer.Serialize(new
            {
                messages = _chat.TakeLast(7).Select(m => new { role = m.Role, content = m.Content }),
                context = new
                {
                    pet = PetName,
                    now = DateTime.Now.ToString("HH:mm"),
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
}
