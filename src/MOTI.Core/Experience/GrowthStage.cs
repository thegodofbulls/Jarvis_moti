namespace MOTI.Core.Experience;

/// <summary>The order matches the blocks of rows in the sprite sheet.</summary>
public enum GrowthStage
{
    Kit = 0,
    Fox = 1,
    ManyTailed = 2,
}

public static class Growth
{
    public static GrowthStage For(int level) =>
        level >= 5 ? GrowthStage.ManyTailed : level >= 3 ? GrowthStage.Fox : GrowthStage.Kit;
}
