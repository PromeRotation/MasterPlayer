namespace MasterPlayer.Mechanics.Shared;

/// <summary>FFXIV class/job row IDs grouped by the role sets used identically across the migrated fights.</summary>
internal static class JobRoleHelper
{
    /// <summary>PLD, WAR, DRK, GNB and their base classes GLA and MRD.</summary>
    internal static bool IsTank(uint job) => job is 1 or 3 or 19 or 21 or 32 or 37;

    /// <summary>CNJ, WHM, SCH, AST, SGE.</summary>
    internal static bool IsHealer(uint job) => job is 6 or 24 or 28 or 33 or 40;
}
