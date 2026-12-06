namespace MasterPlayer.Mechanics.Bozja;

internal static class DawntrailQuestAngles
{
    internal static bool AlmostEqual(float a, float b, float epsilon)
    {
        var delta = a - b;
        while (delta < -MathF.PI) delta += MathF.Tau;
        while (delta > MathF.PI) delta -= MathF.Tau;
        return Math.Abs(delta) <= epsilon;
    }
}
