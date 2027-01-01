using System.IO;
using System.Windows;

namespace MOTI.Desktop;

public partial class App : Application
{
    // A crash is written down and shown, so it never just silently fails to appear.
    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Report(args.ExceptionObject);
        base.OnStartup(e);
    }

    private static void Report(object error)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Moti");
            Directory.CreateDirectory(folder);
            var log = Path.Combine(folder, "crash.log");
            File.WriteAllText(log, $"{DateTime.Now:O}\n{error}");
            if (Environment.GetEnvironmentVariable("CI") is null)
                MessageBox.Show($"I crashed. Please send a screenshot of this.\n\n{(error as Exception)?.GetBaseException().Message}\n\nDetails: {log}", "Moti");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nothing more can be done while crashing.
        }
    }
}
