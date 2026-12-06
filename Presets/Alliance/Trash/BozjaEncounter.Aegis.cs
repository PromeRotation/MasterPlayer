using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAegis => Definition.Key == "A21AegisUnit";
    internal bool HasAegisDrawing => IsAegis && Primary != null && !Completed;
    internal AegisCannons AegisCannons { get; } = new();
    internal int AegisStackCounter { get; private set; }
    internal int AegisFinishedStacks { get; private set; }
    private List<BozjaActor>? aegisFlightUnits;
    private readonly Dictionary<AegisCannonAoe, BozjaCast> aegisViews = new(ReferenceEqualityComparer.Instance);

    private void ClearAegis()
    {
        AegisCannons.Clear();
        aegisViews.Clear();
        aegisFlightUnits = null;
        AegisStackCounter = AegisFinishedStacks = 0;
    }

    private bool StartAegis(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAegis) return false;
        if (rule.Kind == BozjaRuleKind.AegisCannon)
        {
            AegisCannons.Start(actor.Cast!.ActionId, actor.Cast.Location, actor.Cast.Rotation ?? 0,
                Now, BurnRawTotal(actor.RawCast!) + .3f - actor.RawElapsed);
            return true;
        }
        // These three components only consume icons/effects, including cold
        // activation with a current cast and no preceding icon history.
        return rule.Component is "SurfaceLaserSpread" or "HighPoweredLaser" or "AntiPersonnelLaser";
    }

    private void AegisIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsAegis || !Active || Primary == null) return;
        var component = icon switch { 23 => "SurfaceLaserSpread", 62 => "HighPoweredLaser", 198 => "AntiPersonnelLaser", _ => null };
        if (component == null) return;
        var rule = Definition.Rules.Single(r => r.Component == component);
        var recipient = icon == 198 ? Actors.GetValueOrDefault(target) ?? actor : actor;
        Casts.Add(new(++serial, rule, Primary, default, 0, Now.AddSeconds(icon == 198 ? 4d : 5.1d)) { Target = recipient });
    }

    private void AegisEffect(BozjaActor actor, uint action, ulong target)
    {
        if (!IsAegis) return;
        AegisCannons.Effect(action, actor.Actor.Position);
        if (action == 20625) Casts.RemoveAll(c => c.Rule.Component == "SurfaceLaserSpread");
        if (action == 20624)
        {
            var first = Casts.FindIndex(c => c.Rule.Component == "AntiPersonnelLaser");
            if (first >= 0) Casts.RemoveAt(first);
        }
        if (action == 20627 && ++AegisStackCounter == 1)
        {
            var index = Casts.FindIndex(c => c.Rule.Component == "HighPoweredLaser" && c.Target?.Actor.Id == target);
            if (index < 0) index = Casts.FindIndex(c => c.Rule.Component == "HighPoweredLaser");
            if (index >= 0)
            {
                Casts.RemoveAt(index);
                AegisStackCounter = 0;
                ++AegisFinishedStacks;
            }
        }
    }

    private void UpdateAegis()
    {
        if (IsAegis && Active)
            Casts.RemoveAll(c => c.Rule.Component == "AntiPersonnelLaser" && c.Target?.Actor.Dead == true);
    }

    private IEnumerable<BozjaAoe> AegisAoes(BozjaRule rule)
    {
        if (!IsAegis || rule.Kind != BozjaRuleKind.AegisCannon) yield break;
        var list = rule.Component switch
        {
            "BeamCannons" => AegisCannons.Beam,
            "ColliderCannons" => AegisCannons.Collider,
            "RefractionCannons" => AegisCannons.Refraction,
            _ => AegisCannons.Surface,
        };
        foreach (var aoe in list)
        {
            if (!aegisViews.TryGetValue(aoe, out var view))
                aegisViews.Add(aoe, view = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape });
            yield return new(view, false, true);
        }
    }

    internal IEnumerable<BozjaActor> AegisEnemies()
    {
        if (!HasAegisDrawing) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }) yield return Primary;
        aegisFlightUnits ??= Actors.Values.Where(a => a.Actor.Oid == 0x2ECB).ToList();
        foreach (var actor in aegisFlightUnits.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable)) yield return actor;
    }

    internal Vector3 AegisMarkerPoint(Vector3 position) => ((AllianceArenaGeometry)Arena).MarkerPoint(position);

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> AegisPriorityPlayers(BozjaActor viewer)
    {
        if (!IsAegis || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var spread = Casts.Any(c => c.Rule.Component == "SurfaceLaserSpread" && ReferenceEquals(c.Target, actor));
            var stack = Casts.Any(c => c.Rule.Component == "HighPoweredLaser" && ReferenceEquals(c.Target, actor));
            var bait = Casts.Any(c => c.Rule.Component == "AntiPersonnelLaser" && !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor));
            // Stack/spread components make otherwise unmarked players Normal;
            // only Interesting and Danger need an additional MP point marker.
            if (spread || stack || bait) yield return (member.Slot, actor, spread);
        }
    }

    private IEnumerable<BozjaDamage> AegisStackSpreadDamage(BozjaRule rule)
    {
        // CastStackSpread forwards alwaysShowSpreads (false here) into the
        // source's raidwideOnResolve parameter. A24's cast spreads do not predict damage.
        if (!(IsAegis && rule.Component == "SurfaceLaserSpread")) yield break;
        var spreads = Spreads(rule).ToArray();
        ulong mask = 0;
        foreach (var spread in spreads)
        {
            var slot = Party.FirstOrDefault(p => p.EntityId == spread.Target!.Actor.Id)?.Slot;
            if (slot is >= 0 and < 64) mask |= 1UL << slot.Value;
        }
        if (mask != 0) yield return new(mask, spreads.Min(c => c.Activation), "Raidwide");
        // Source suppresses Shared prediction when the unrestricted stack mask
        // equals all 64 bits. Do not invent a HighPoweredLaser prediction.
    }

    private bool AegisStackSafe(BozjaCast stack, BozjaActor viewer, int maximum = 8)
    {
        if (ReferenceEquals(stack.Target, viewer)) return true;
        var center = StackCenter(stack);
        var radius = ((CircleTemplate)stack.Shape).Radius;
        var count = Members().Count(a => DistanceSquared(a.Actor.Position, center) <= radius * radius);
        var inside = DistanceSquared(viewer.Actor.Position, center) <= radius * radius;
        return (inside ? count <= maximum : count < maximum)
            && !Casts.Any(c => c.Rule == stack.Rule && ReferenceEquals(c.Target, viewer));
    }

    private IEnumerable<BozjaZone> AegisStackNavigation(BozjaActor viewer, BozjaRule rule, int maximum = 8)
    {
        var stacks = Stacks(rule);
        var members = Members();
        if (stacks.Length == 0 || members.Length < 2) yield break;
        var radius = ((CircleTemplate)rule.Shape!).Radius;
        foreach (var own in stacks.Where(s => ReferenceEquals(s.Target, viewer)))
        {
            var buddies = members.Where(a => !ReferenceEquals(a, viewer) && !stacks.Any(s => ReferenceEquals(s.Target, a)))
                .Select(a => a.Actor.Position).ToArray();
            if (buddies.Length > 0)
                yield return new($"aegis/stack/{own.Generation}/buddy", rule.Component, own.Activation,
                    null, default, 0, buddies, JoinRadius: radius * .5f);
        }
        var join = new List<Vector3>();
        foreach (var stack in stacks.Where(s => !ReferenceEquals(s.Target, viewer)))
        {
            var center = StackCenter(stack);
            var count = members.Count(a => DistanceSquared(a.Actor.Position, center) <= radius * radius);
            var inside = DistanceSquared(viewer.Actor.Position, center) <= radius * radius;
            if ((!inside && count < maximum) || (inside && count <= maximum)) join.Add(center);
            else yield return new($"aegis/stack/{stack.Generation}/avoid", rule.Component, stack.Activation,
                new CircleTemplate(stacks.Any(s => ReferenceEquals(s.Target, viewer)) ? 2 * radius : radius), center, 0);
        }
        if (join.Count > 0)
            yield return new("aegis/stack/join", rule.Component, stacks[0].Activation, null, default, 0,
                join.ToArray(), JoinRadius: radius, ExclusiveJoin: true);
    }
}
