namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsUltimaAlliance => Definition.Key is "A34UltimaP1" or "A35UltimaP2";
    internal bool IsUltimaCataclysm => Definition.Key == "A35UltimaP2";
    internal bool UsesStayBomb => IsOzma || IsUltimaCataclysm;
    internal bool HasUltimaDrawing => IsUltimaAlliance && Primary != null && !Completed;
}
