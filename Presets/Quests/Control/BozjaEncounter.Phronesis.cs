using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsPhronesis => Definition.Key == "Phronesis";
    internal List<BozjaActor> PhronesisBalls { get; } = [];
    internal Vector3? PhronesisOrigin { get; private set; }
    internal BozjaCast? PhronesisSight { get; private set; }
    private readonly List<(Vector3 Position, float Radius)> phronesisVisibility = [];

    private void ClearPhronesis()
    {
        PhronesisBalls.Clear();
        PhronesisOrigin = null;
        PhronesisSight = null;
        phronesisVisibility.Clear();
    }

    private void PhronesisTether(BozjaActor actor, (uint Id, ulong Target) tether)
    {
        if (Active && IsPhronesis && tether.Id == 6) PhronesisBalls.Add(actor);
    }

    private void UpdatePhronesis()
    {
        if (!Active || !IsPhronesis) return;
        var playerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0;
        if (Actors.GetValueOrDefault(playerId) is not { } player) return;
        PhronesisBalls.RemoveAll(b => b.Actor.Dead);
        // Stable OrderBy and the original actor references are observable when
        // two balls tie or an actor is destroyed and its ID is reused.
        var closest = PhronesisBalls.OrderBy(b =>
            MathF.Sqrt(DistanceSquared(player.Actor.Position, b.Actor.Position)) - b.Actor.HitboxRadius
                - player.Actor.HitboxRadius).FirstOrDefault();
        PhronesisOrigin = closest == null ? null : closest.Actor.Position with { Y = 0 };
        PhronesisSight = null;
        phronesisVisibility.Clear();
        if (PhronesisOrigin is not { } origin) return;
        var hollows = ControlEnemies(0x29C6);
        phronesisVisibility.AddRange(hollows.Select(h => (h.Actor.Position with { Y = 0 }, h.Actor.HitboxRadius)));
        if (hollows.Count == 0) return;
        var rule = Definition.Rules.Single(r => r.Component == "LightningGlobe");
        PhronesisSight = new(1, rule, closest!, Center, 0, default)
        {
            ShapeOverride = new BozjaMeteorTemplate(new(Center, origin, hollows, 100,
                excludeHitboxes: false, sourceIndexedDistance: true)),
        };
    }

    private IEnumerable<BozjaAoe> PhronesisVisible(BozjaRule rule)
    {
        if (!IsPhronesis) yield break;
        if (rule.Component == "Hollow")
            foreach (var actor in ControlEnemies(0x29C6))
                yield return new(new(actor.BirthOrder, rule, actor, actor.Actor.Position with { Y = 0 },
                    actor.Actor.Rotation, default), false, true);
        if (rule.Component == "LightningGlobe" && PhronesisSight is { } sight)
            yield return new(sight, false, true, true);
    }

    private IEnumerable<BozjaZone> PhronesisHollowNavigation(BozjaRule rule)
    {
        if (!IsPhronesis || rule.Component != "Hollow") yield break;
        foreach (var actor in ControlEnemies(0x29C6))
            yield return new($"phronesis/hollow/{actor.BirthOrder}", rule.Component, default,
                rule.Shape, actor.Actor.Position, 0, Obstacle: true);
    }

    private IEnumerable<BozjaZone> PhronesisFlareNavigation(BozjaRule rule)
    {
        if (!IsPhronesis || rule.Component != "SanctifiedFlare") yield break;
        var first = Stacks(rule).FirstOrDefault();
        if (first == null) yield break;
        var cerigg = Actors.Values.First(a => a.Actor.Oid == 0x29C3);
        yield return new("phronesis/flare", rule.Component, first.Activation,
            null, default, 0, [cerigg.Actor.Position], 6);
    }

    private IEnumerable<BozjaHint> PhronesisHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsPhronesis || rule.Component != "LightningGlobe" || PhronesisOrigin is not { } origin
            || DistanceSquared(viewer.Actor.Position, origin) > 10000) yield break;
        var point = viewer.Actor.Position;
        var sheltered = phronesisVisibility.Any(h =>
        {
            var delta = h.Position - origin;
            var distance = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (DistanceSquared(point, origin) <= distance * distance) return false;
            var half = h.Radius < distance ? (float)Math.Asin(h.Radius / distance) : 90f * (MathF.PI / 180f);
            return DungeonSourceGeometry.Contains(new FanTemplate(10000, 2 * half),
                origin, MathF.Atan2(delta.X, delta.Z), point);
        });
        if (!sheltered) yield return new("Pull lightning orb into black hole!");
    }
}
