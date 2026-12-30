namespace MOTI.Core.Updates;

public static class BuildTag
{
    /// <summary>Release tags look like "build-7".</summary>
    public static bool IsNewer(string? tag, int currentBuild) =>
        tag is not null && tag.StartsWith("build-", StringComparison.Ordinal) &&
        int.TryParse(tag.AsSpan(6), out var build) && build > currentBuild;
}
