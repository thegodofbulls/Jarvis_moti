namespace MOTI.Core.Companion;

public sealed record Coat(string Name, byte R, byte G, byte B, byte ShadeR, byte ShadeG, byte ShadeB);

public static class Coats
{
    /// <summary>The first coat is the one painted in the sprite sheet.</summary>
    public static IReadOnlyList<Coat> All { get; } =
    [
        new("Golden orange", 250, 162, 36, 206, 120, 20),
        new("Classic red", 218, 72, 38, 170, 45, 28),
        new("Bright orange", 245, 124, 32, 198, 88, 18),
        new("Soft coral", 240, 128, 104, 200, 92, 76),
        new("Deep crimson", 176, 34, 48, 128, 20, 36),
        new("Rust", 178, 86, 40, 134, 60, 28),
        new("Rose red", 224, 62, 92, 176, 38, 68),
        new("Auburn", 150, 58, 36, 108, 38, 26),
    ];

    public static Coat Find(string? name) => All.FirstOrDefault(c => c.Name == name) ?? All[0];
}
