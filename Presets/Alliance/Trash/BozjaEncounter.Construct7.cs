namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsConstruct7 => Definition.Key == "A23Construct7";

    private void ClearConstruct7()
    {
        if (IsConstruct7) ridoranaEnemies.Clear();
    }
}
