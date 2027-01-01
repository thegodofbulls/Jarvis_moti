using System.ComponentModel;
using System.Windows;

namespace MOTI.Desktop;

/// <summary>The little cloud above the fox: level, XP and chat. It can be expanded.</summary>
public partial class CloudWindow : Window
{
    public CloudWindow() => InitializeComponent();

    // Alt+F4 only hides it, so it can be opened again.
    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
