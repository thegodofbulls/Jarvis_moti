namespace MOTI.Core.Layout;

public readonly record struct ScreenArea(double Left, double Top, double Width, double Height);

public readonly record struct ScreenPoint(double Left, double Top);

public static class WindowPlacement
{
    public static ScreenPoint BottomRight(ScreenArea area, double width, double height, double margin) =>
        KeepInside(area, area.Left + area.Width - width - margin,
                   area.Top + area.Height - height - margin, width, height);

    public static ScreenPoint KeepInside(ScreenArea area, double left, double top, double width, double height) =>
        new(Math.Max(area.Left, Math.Min(left, area.Left + area.Width - width)),
            Math.Max(area.Top, Math.Min(top, area.Top + area.Height - height)));
}
