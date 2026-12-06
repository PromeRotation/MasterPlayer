using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsQuestActorBatch => Definition.Key is "LostSophrosyne" or "Soroban";
    internal bool IsSoroban => Definition.Key == "Soroban";
    internal List<BozjaActor> SorobanBalls { get; } = [];
    internal BozjaActor? SorobanTataru { get; private set; }
    internal BozjaActor? SorobanShield { get; private set; }

    private void ClearQuestActors()
    {
        SorobanBalls.Clear();
        SorobanTataru = SorobanShield = null;
    }

    private void SorobanTether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        if (!Active || !IsSoroban || tether.Id != 3) return;
        SorobanBalls.Add(source);
        SorobanTataru ??= Actors.GetValueOrDefault(tether.Target);
    }

    private void SorobanStart(BozjaActor caster)
    {
        if (!IsSoroban || caster.Cast?.ActionId != 11706) return;
        SorobanBalls.Remove(caster);
        if (SorobanBalls.Count == 0) SorobanTataru = null;
    }

    internal Vector3 QuestControlMarkerPoint(Vector3 point)
    {
        if (Arena is AllianceArenaGeometry polygon) return polygon.MarkerPoint(point);
        if (Arena is RectangleGeometry rectangle)
            return new(Math.Clamp(point.X, Center.X - rectangle.Width * .5f, Center.X + rectangle.Width * .5f),
                point.Y, Math.Clamp(point.Z, Center.Z - rectangle.Length * .5f, Center.Z + rectangle.Length * .5f));
        var offset = new Vector2(point.X - Center.X, point.Z - Center.Z);
        var lengthSquared = offset.LengthSquared();
        var radius = ((CircleGeometry)Arena).Radius;
        if (lengthSquared <= radius * radius) return point;
        offset *= radius / MathF.Sqrt(lengthSquared);
        return new(Center.X + offset.X, point.Y, Center.Z + offset.Y);
    }

    private IEnumerable<BozjaZone> QuestActorNavigation(BozjaRule rule)
    {
        if (!IsSoroban) yield break;
        if (rule.Component == "ExplosiveTataru" && SorobanTataru is { } tataru)
            yield return new("control/tataru", rule.Component, default, new CircleTemplate(6),
                tataru.Actor.Position with { Y = 0 }, 0);
        if (rule.Component == "ShieldHint" && SorobanShield is { } shield)
        {
            var activation = Primary is { RawCast: not null } primary
                ? Now.AddSeconds(BurnRawTotal(primary.RawCast) + .3f - primary.RawElapsed) : default;
            yield return new("control/soroban-shield", rule.Component, activation, null, default, 0,
                [shield.Actor.Position with { Y = 0 }], 7);
        }
    }
}
