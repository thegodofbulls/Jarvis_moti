using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using MOTI.Core.Activity;

namespace MOTI.Desktop.Tracking;

/// <summary>Reads the front program, its title and the idle time. Nothing else.</summary>
public sealed class WindowsActivitySource : IActivitySource
{
    public ActivitySample? Sample()
    {
        var window = GetForegroundWindow();
        if (window == IntPtr.Zero) return null;
        _ = GetWindowThreadProcessId(window, out var processId);

        // Clicking Jarvis himself should not count as activity.
        if (processId == Environment.ProcessId) return null;

        string name;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            name = process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return null; // The program closed while we were looking.
        }

        var title = new StringBuilder(512);
        _ = GetWindowText(window, title, title.Capacity);

        var input = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        var idle = GetLastInputInfo(ref input)
            ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - input.Time))
            : TimeSpan.Zero;

        return new ActivitySample(DateTimeOffset.Now, name, title.ToString(), idle);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);
}
