using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMerchantObjects => Definition == MerchantObjectsCatalog.Puppet || Definition == MerchantObjectsCatalog.Maw;
    internal bool IsMerchantPuppet => Definition == MerchantObjectsCatalog.Puppet;
    internal List<BozjaActor> MerchantObjects { get; } = [];
    internal BozjaActor? MerchantMagneticTarget { get; private set; }
    internal bool MerchantRocksCharged { get; private set; }
    internal bool MerchantInhaling { get; private set; }
    private readonly List<BozjaRush> merchantMagneticBaits = [];

    private void ClearMerchantObjects()
    {
        MerchantObjects.Clear();
        merchantMagneticBaits.Clear();
        MerchantMagneticTarget = null;
        MerchantRocksCharged = MerchantInhaling = false;
    }

    private void MerchantObjectCreated(BozjaActor actor)
    {
        if (IsMerchantObjects && Active && actor.Actor.Oid == 0x4ACD && !MerchantObjects.Contains(actor))
            MerchantObjects.Add(actor);
    }

    private void MerchantObjectDestroyed(BozjaActor actor)
    {
        if (IsMerchantObjects) MerchantObjects.Remove(actor);
    }

    private void MerchantObjectIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsMerchantPuppet || !Active || icon != 315 || Primary == null) return;
        // RockHints keeps the callback actor; BaitAwayIcon resolves targetID.
        MerchantMagneticTarget = actor;
        merchantMagneticBaits.Add(new(++serial, Definition.Rules[0], Primary,
            Actors.GetValueOrDefault(targetId) ?? actor, 0, Now.AddSeconds(5.1d)));
    }

    private void MerchantObjectEffect(uint action)
    {
        if (!IsMerchantPuppet || !Active || action != 45721) return;
        MerchantMagneticTarget = null;
        if (merchantMagneticBaits.Count > 0) merchantMagneticBaits.RemoveAt(0);
    }

    private void MerchantObjectMap(byte index, uint state)
    {
        if (!IsMerchantObjects || !Active || state != 0x20001) return;
        if (IsMerchantPuppet && index == 0x29) MerchantRocksCharged = true;
        var position = IsMerchantPuppet ? index switch
        {
            0x26 => new Vector3(129, 0, -638),
            0x27 => new Vector3(150, 0, -632),
            0x28 => new Vector3(179, 0, -649),
            _ => default,
        } : index switch
        {
            0x36 => new Vector3(295, 0, 692),
            0x37 => new Vector3(287, 0, 684),
            0x38 => new Vector3(297, 0, 670),
            0x39 => new Vector3(313, 0, 679),
            _ => default,
        };
        if (position == default) return;
        var first = MerchantObjects.FindIndex(a => MathF.Abs(a.Actor.Position.X - position.X) <= 2
            && MathF.Abs(a.Actor.Position.Z - position.Z) <= 2);
        if (first >= 0) MerchantObjects.RemoveAt(first);
    }

    private void UpdateMerchantObjects()
    {
        if (IsMerchantObjects && Active) merchantMagneticBaits.RemoveAll(b => b.Target.Actor.Dead);
    }

    internal BozjaActor? MerchantClosestObject(BozjaActor viewer)
        => MerchantObjects.MinBy(a => MathF.Sqrt(DistanceSquared(a.Actor.Position, viewer.Actor.Position))
            - a.Actor.HitboxRadius - viewer.Actor.HitboxRadius);

    internal int? MerchantObjectTargetPriority(ReplayActorState actor)
    {
        if (!IsMerchantObjects || !Active || actor.Oid != Definition.PrimaryOid) return null;
        var invincible = IsMerchantPuppet ? !MerchantRocksCharged : MerchantObjects.Count != 0;
        return invincible ? -2 : null;
    }

    internal BozjaCast MerchantMagneticView(BozjaRush bait)
        => new(bait.Generation, bait.Rule, bait.Source, bait.Target.Actor.Position, 0, bait.Activation)
        { Target = bait.Target, ShapeOverride = new CircleTemplate(5) };

    internal IEnumerable<(BozjaCast Cast, bool Outline)> MerchantMagneticViews(BozjaActor viewer)
    {
        if (!IsMerchantPuppet || !Active) yield break;
        foreach (var bait in merchantMagneticBaits.Where(b => !b.Source.Actor.Dead))
            yield return (MerchantMagneticView(bait), bait.Target.Actor.Id == viewer.Actor.Id);
    }

    private IEnumerable<BozjaZone> MerchantObjectNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantObjects || !Active) yield break;
        if (rule.Component == "MagneticRock")
        {
            foreach (var bait in merchantMagneticBaits.Where(b => !b.Source.Actor.Dead))
                if (!ReferenceEquals(bait.Target, viewer))
                    yield return new($"merchant/objects/bait/{bait.Generation}", rule.Component, bait.Activation,
                        new CircleTemplate(5), bait.Target.Actor.Position, 0);
                else if (!ReferenceEquals(bait.Source, bait.Target))
                    foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                        if (Actors.GetValueOrDefault(member.EntityId) is { Actor.Dead: false } actor && !ReferenceEquals(actor, viewer))
                            yield return new($"merchant/objects/bait/{bait.Generation}/{member.Slot}", rule.Component, bait.Activation,
                                new CircleTemplate(5), actor.Actor.Position, 0);
        }
        if (rule.Component is not ("RockHints" or "GemHints") || MerchantObjects.Count == 0) yield break;
        if ((IsMerchantPuppet ? ReferenceEquals(viewer, MerchantMagneticTarget) : !MerchantInhaling)
            && MerchantClosestObject(viewer) is { } closest)
            yield return new("merchant/objects/closest", rule.Component, default, null, default, 0,
                Join: [closest.Actor.Position], JoinRadius: 4);
        if (!IsMerchantPuppet) yield break;
        var (angle, front, back, halfWidth) = MerchantObjects.Count switch
        {
            1 => (-90f, 40f, 20f, 40f),
            2 => (90f, 40f, 0f, 40f),
            3 => (-50f, 40f, 40f, 12f),
            _ => (0f, 0f, 0f, 0f),
        };
        if (front != 0)
        {
            var radians = angle * (MathF.PI / 180);
            yield return new("merchant/objects/strip", rule.Component, default,
                new MerchantObjectsStripTemplate(Center, radians, front, back, halfWidth), Center, 0);
        }
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> MerchantObjectPriorityPlayers()
    {
        if (!IsMerchantPuppet || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { } actor
                && merchantMagneticBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor)))
                yield return (member.Slot, actor);
    }

    private IEnumerable<BozjaHint> MerchantObjectHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsMerchantObjects && Active && rule.Component is "ForbiddenGolem" or "ForbiddenGoobue"
            && Actors.GetValueOrDefault(viewer.Actor.TargetId) is { Destroyed: false } target
            && MerchantObjectTargetPriority(target.Actor) == -2)
            yield return new("Attacking invincible target!");
        if (!IsMerchantPuppet || !Active || rule.Component != "MagneticRock") yield break;
        var baits = merchantMagneticBaits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (baits.Any(b => b.Target.Actor.Id == viewer.Actor.Id && Party.Any(p => p.Slot is >= 0 and < 64
            && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } member && member.Actor.Id != b.Target.Actor.Id
            && MerchantMagneticView(b).Contains(member.Actor.Position))))
            yield return new("Bait away from raid!");
        if (baits.Any(b => b.Target.Actor.Id != viewer.Actor.Id && MerchantMagneticView(b).Contains(viewer.Actor.Position)))
            yield return new("GTFO from baited aoe!");
    }

    private IEnumerable<BozjaDamage> MerchantObjectDamage(BozjaRule rule)
    {
        if (!IsMerchantPuppet || !Active || rule.Component != "MagneticRock") yield break;
        ulong mask = 0;
        foreach (var bait in merchantMagneticBaits.Where(b => !b.Source.Actor.Dead))
        {
            var slot = ViewerSlot(bait.Target);
            if ((uint)slot < 64) mask |= 1UL << slot;
        }
        if (mask != 0) yield return new(mask, merchantMagneticBaits[0].Activation, "Raidwide");
    }
}
