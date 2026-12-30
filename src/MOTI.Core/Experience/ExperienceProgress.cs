namespace MOTI.Core.Experience;

/// <summary>Total XP is the single stored value; level is always derived from it.</summary>
public readonly record struct ExperienceProgress
{
    public const int XpPerLevel = 100;

    public ExperienceProgress(int totalXp)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalXp);
        TotalXp = totalXp;
    }

    public int TotalXp { get; }
    public int Level => TotalXp / XpPerLevel + 1;
    public int XpIntoLevel => TotalXp % XpPerLevel;

    /// <summary>XP is only ever added. Rest never subtracts it.</summary>
    public ExperienceProgress Add(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        return new ExperienceProgress(checked(TotalXp + amount));
    }
}
