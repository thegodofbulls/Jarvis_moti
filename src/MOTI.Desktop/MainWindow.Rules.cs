using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MOTI.Core.Activity;

namespace MOTI.Desktop;

public partial class MainWindow
{
    private Window? _rulesWindow;

    private static SolidColorBrush Shade(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

    private void Rules_Click(object sender, RoutedEventArgs e)
    {
        if (_rulesWindow is not null)
        {
            _rulesWindow.Activate();
            return;
        }

        ReloadRules();
        var entries = _rules.Entries.ToList();
        var list = new StackPanel();
        var search = new TextBox { Padding = new Thickness(4), Margin = new Thickness(0, 4, 0, 8) };

        void Save()
        {
            try
            {
                File.WriteAllText(RulesFile, ActivityRules.Format(entries));
                _rules = ActivityRules.Parse(ActivityRules.Format(entries));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show("Could not save the list: " + ex.Message, PetName);
            }
        }

        ComboBox CategoryBox(ActivityCategory selected) => new()
        {
            ItemsSource = Enum.GetValues<ActivityCategory>(), SelectedItem = selected, Width = 110,
        };

        void Fill()
        {
            list.Children.Clear();
            foreach (var entry in entries.Where(x => x.Word.Contains(search.Text, StringComparison.OrdinalIgnoreCase)))
            {
                var row = new DockPanel { Margin = new Thickness(8, 5, 8, 5) };
                var remove = new Button { Content = "✕", Width = 26, Margin = new Thickness(8, 0, 0, 0), ToolTip = "Remove" };
                remove.Click += (_, _) => { entries.Remove(entry); Save(); Fill(); };
                var kind = CategoryBox(entry.Category);
                kind.SelectionChanged += (_, _) =>
                {
                    var index = entries.IndexOf(entry);
                    if (index < 0) return;
                    entries[index] = entry with { Category = (ActivityCategory)kind.SelectedItem };
                    Save();
                    Fill();
                };
                DockPanel.SetDock(remove, Dock.Right);
                DockPanel.SetDock(kind, Dock.Right);
                row.Children.Add(remove);
                row.Children.Add(kind);
                row.Children.Add(new TextBlock
                {
                    Text = (entry.IsSite ? "🌐  " : "💻  ") + entry.Word, VerticalAlignment = VerticalAlignment.Center,
                });

                // A colour stripe shows at a glance how each one counts.
                var colour = entry.Category switch
                {
                    ActivityCategory.Productive => Shade(72, 180, 110),
                    ActivityCategory.Distracting => Shade(230, 100, 80),
                    _ => Shade(160, 170, 185),
                };
                list.Children.Add(new Border
                {
                    Child = row, Background = Brushes.White, BorderBrush = colour,
                    BorderThickness = new Thickness(5, 0, 0, 0), CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 6, 6),
                });
            }
        }

        // Add row: pick a recently used app, or type a website word.
        var recent = _history.Seconds.Values.SelectMany(d => d.Keys).Distinct().Order().ToList();
        var word = new ComboBox { IsEditable = true, ItemsSource = recent, Width = 160 };
        var type = new ComboBox { ItemsSource = new[] { "App", "Website" }, SelectedIndex = 0, Width = 90, Margin = new Thickness(6, 0, 0, 0) };
        var category = CategoryBox(ActivityCategory.Productive);
        category.Margin = new Thickness(6, 0, 0, 0);
        var add = new Button { Content = "Add", Width = 60, Margin = new Thickness(6, 0, 0, 0), IsDefault = true };
        add.Click += (_, _) =>
        {
            var text = word.Text.Trim();
            if (text.Length == 0) return;
            var site = type.SelectedIndex == 1;
            entries.RemoveAll(x => x.IsSite == site && x.Word.Equals(text, StringComparison.OrdinalIgnoreCase));
            entries.Insert(0, new RuleEntry(site, (ActivityCategory)category.SelectedItem, text)); // Yours win.
            Save();
            word.Text = "";
            Fill();
        };
        var addRow = new WrapPanel();
        foreach (var control in new FrameworkElement[] { word, type, category, add }) addRow.Children.Add(control);

        var top = new StackPanel();
        top.Children.Add(new TextBlock { Text = "Add an app or website", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        top.Children.Add(addRow);
        top.Children.Add(new TextBlock { Text = "Search", Margin = new Thickness(0, 10, 0, 0) });
        top.Children.Add(search);
        search.TextChanged += (_, _) => Fill();

        var layout = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(top, Dock.Top);
        layout.Children.Add(top);
        layout.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Fill();

        _rulesWindow = new Window
        {
            Title = $"{PetName}: what counts as productive?", Width = 480, Height = 560,
            Background = Shade(242, 244, 248), Content = layout,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        _rulesWindow.Closed += (_, _) => _rulesWindow = null;
        _rulesWindow.Show();
    }
}
