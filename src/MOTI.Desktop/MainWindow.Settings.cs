using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private Window? _settings;

    private string PetName => string.IsNullOrWhiteSpace(_history.PetName) ? "Moti" : _history.PetName.Trim();

    /// <summary>Applies the saved name and coat colour.</summary>
    private void ApplyProfile()
    {
        _sheet = Recolour(_original);
        _curlSheet = Recolour(_curlOriginal);
        ExitItem.Header = $"Exit {PetName}";
        Play(_held);
    }

    private BitmapSource Recolour(BitmapImage image)
    {
        var coat = Coats.Find(_history.Coat);
        var original = Coats.All[0];
        var source = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            byte b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
            if (r == original.R && g == original.G && b == original.B)
                (pixels[i + 2], pixels[i + 1], pixels[i]) = (coat.R, coat.G, coat.B);
            else if (r == original.ShadeR && g == original.ShadeG && b == original.ShadeB)
                (pixels[i + 2], pixels[i + 1], pixels[i]) = (coat.ShadeR, coat.ShadeG, coat.ShadeB);
        }
        return BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96,
            PixelFormats.Bgra32, null, pixels, stride);
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (_settings is not null)
        {
            _settings.Activate();
            return;
        }

        var panel = new StackPanel { Margin = new Thickness(16) };
        void Heading(string text) => panel.Children.Add(new TextBlock
        {
            Text = text, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 4),
        });
        T Add<T>(T control) where T : FrameworkElement
        {
            control.Margin = new Thickness(0, 2, 0, 2);
            panel.Children.Add(control);
            return control;
        }
        void Button(string text, RoutedEventHandler click) =>
            Add(new Button { Content = text, Padding = new Thickness(8, 3, 8, 3) }).Click += click;

        Heading("My account (saved on this PC only)");
        Add(new TextBlock { Text = "Your name" });
        var userName = Add(new TextBox { Text = _history.UserName, MaxLength = 24 });
        Heading("My pet");
        Add(new TextBlock { Text = "Pet name" });
        var petName = Add(new TextBox { Text = PetName, MaxLength = 16 });
        Add(new TextBlock { Text = "Coat colour" });
        var coat = Add(new ComboBox
        {
            ItemsSource = Coats.All.Select(c => c.Name).ToList(),
            SelectedItem = Coats.Find(_history.Coat).Name,
        });
        Add(new TextBlock
        {
            Text = $"Level {Progress.Level}, {_stage}. The form changes only as you level up.",
            TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray,
        });

        Heading("General");
        var startup = Add(new CheckBox { Content = "Start with Windows", IsChecked = StartsWithWindows });
        var sounds = Add(new CheckBox { Content = "Sounds", IsChecked = !_history.Muted });
        Add(new TextBlock { Text = "How pushy about your goals" });
        var pushy = Add(new ComboBox { ItemsSource = new[] { "Gentle", "Coach", "Strict" }, SelectedItem = Style.ToString() });
        var aiCoach = Add(new CheckBox { Content = "Use AI to guide me (what I type goes to Google)", IsChecked = !_history.AiOff });
        var aiApps = Add(new CheckBox { Content = "Let the AI see app names too", IsChecked = _history.AiApps });
        var wander = Add(new CheckBox { Content = "Let him wander off now and then", IsChecked = !_history.StayPut });
        Button("Save", (_, _) =>
        {
            _history.UserName = userName.Text.Trim();
            _history.PetName = petName.Text.Trim();
            _history.Coat = (string)coat.SelectedItem;
            _history.Muted = sounds.IsChecked != true;
            _history.StayPut = wander.IsChecked != true;
            _history.AiOff = aiCoach.IsChecked != true;
            // Ticking it here, next to that label, is being told.
            _history.AiTold |= !_history.AiOff;
            _history.AiApps = aiApps.IsChecked == true;
            _history.CoachStyle = (string)pushy.SelectedItem;
            StartsWithWindows = startup.IsChecked == true;
            SaveHistory();
            ApplyProfile();
            _settings?.Close();
        });

        Heading("Privacy");
        Button("Productive and distracting apps...", Rules_Click);
        Button("Delete activity history", DeleteHistory_Click);
        Heading("Updates");
        Button("Check for updates", Update_Click);
        Button("Forget update key", ForgetKey_Click);

        _settings = new Window
        {
            Title = $"{PetName} settings", Width = 320, SizeToContent = SizeToContent.Height,
            MaxHeight = SystemParameters.WorkArea.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
        };
        _settings.Closed += (_, _) => _settings = null;
        _settings.Show();
    }
}
