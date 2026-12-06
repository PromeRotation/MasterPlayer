using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMerchantSword => Definition.PrimaryOid == 0x4B12;
    internal MerchantSwordDebuffs SwordDebuffs { get; } = new();
    private readonly List<BozjaCast> swordCasts = [], swordTides = [], swordFloor = [], swordRocksAoes = [];
    private readonly List<(BozjaCast Cast, float Distance, bool Pull)> swordKb = [];
    private DateTime swordRockFinish;
    private readonly List<BozjaActor> swordRocks = [];
    private readonly List<BozjaRush> swordBaits = [], swordIcons = [];
    private readonly Dictionary<BozjaActor, (BozjaActor Source, BozjaActor Intermediate)> swordChains = [];

    private void ClearMerchantSword()
    {
        SwordDebuffs.Clear();
        swordCasts.Clear();
        swordTides.Clear();
        swordFloor.Clear();
        swordRocksAoes.Clear();
        swordKb.Clear();
        swordRocks.Clear();
        swordBaits.Clear();
        swordIcons.Clear();
        swordChains.Clear();
        swordRockFinish = default;
    }

    private void SwordStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsMerchantSword || !Active) return;
        SwordDebuffs.Status(ViewerSlot(actor), status.Id, gain);
        if (gain && actor.Actor.Oid == 0x4B15 && status.Id is 4966 or 4967) swordRocks.Add(actor);
    }

    private bool StartMerchantSword(BozjaActor actor, BozjaRule rule)
    {
        if (!IsMerchantSword) return false;
        var spell = actor.Cast!;
        var position = actor.Actor.Position with { Y = 0 };
        var cast = new BozjaCast(++serial, rule, actor, position, spell.Rotation ?? actor.Actor.Rotation, Activation(actor));
        switch (rule.Component)
        {
            case "WillOfTheUnderworld":
            case "CrusherOfLions":
                swordCasts.Add(cast with { Origin = spell.Location with { Y = 0 } });
                return true;
            case "HeavensConfluence":
                if (spell.ActionId is 46625 or 46626)
                {
                    GeometryTemplate circle = new CircleTemplate(8), donut = new DonutTemplate(8, 60);
                    swordTides.Add(cast with { Rotation = 0, ShapeOverride = spell.ActionId == 46625 ? circle : donut });
                    swordTides.Add(cast with { Generation = ++serial, Rotation = 0, Activation = cast.Activation.AddSeconds(2d),
                        ShapeOverride = spell.ActionId == 46625 ? donut : circle });
                }
                return true;
            case "ConcentrativityKnockback":
                swordKb.Add((cast with { Origin = spell.Location with { Y = 0 } }, 0, false));
                return true;
            case "ConcentravityMagnetFloor":
                var player = Actors[Party.First(p => p.Slot == 0).EntityId];
                var negative = SwordDebuffs.Magnet[ViewerSlot(player)] == 4822;
                swordFloor.Add(cast with { Origin = Center + new Vector3(-10, 0, negative ? 10 : -10), Rotation = 0,
                    Activation = default, ShapeOverride = new RectangleTemplate(20, 20) });
                swordFloor.Add(cast with { Generation = ++serial, Origin = Center + new Vector3(10, 0, negative ? -10 : 10),
                    Rotation = 0, Activation = default, ShapeOverride = new RectangleTemplate(20, 20) });
                return true;
            case "ConcentrativityRocks":
                if (spell.TargetId == Party.FirstOrDefault(p => p.Slot == 0)?.EntityId)
                {
                    swordRockFinish = cast.Activation;
                    swordKb.Add((cast, 20, spell.ActionId == 46636));
                    swordKb.Add((cast with { Generation = ++serial, Origin = Center, Activation = cast.Activation.AddSeconds(4d) }, 17, false));
                }
                return true;
            case "WillOfTheUnderworldRocks":
                cast = cast with { Rotation = actor.Actor.Rotation };
                void Add(float length) => swordRocksAoes.Add(cast with { Generation = ++serial,
                    ShapeOverride = RayRectangleTemplate.Symmetric(10, length) });
                if (swordRocks.Count == 0) Add(40);
                foreach (var rock in swordRocks)
                {
                    if (Math.Abs(position.Z - rock.Actor.Position.Z) >= 1d) continue;
                    var status = rock.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 4966)
                        ?? rock.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 4967);
                    if (status == null) { Add(40); return true; }
                    var angle = (status.Id == 4966 ? 89.999f : -90.004f) * (MathF.PI / 180f);
                    Add(SwordAngleEqual(actor.Actor.Rotation, angle, .02f) ? MathF.Sqrt(DistanceSquared(position, rock.Actor.Position)) : 40);
                }
                return true;
            case "DebuffTracker":
            case "HeavensConfluenceIcon":
            case "UnyieldingWill":
                return true;
            default:
                return false;
        }
    }

    private bool FinishMerchantSword(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsMerchantSword) return false;
        switch (rule.Component)
        {
            case "WillOfTheUnderworld":
            case "CrusherOfLions":
                var index = swordCasts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                if (index >= 0) swordCasts.RemoveAt(index);
                return true;
            case "ConcentrativityKnockback":
                swordKb.RemoveAll(c => c.Cast.Rule == rule);
                return true;
            case "ConcentravityMagnetFloor":
                swordFloor.Clear();
                return true;
            case "WillOfTheUnderworldRocks":
                swordRocksAoes.Clear();
                swordRocks.Clear();
                return true;
            default:
                return rule.Kind == BozjaRuleKind.CastCounter;
        }
    }

    private void SwordEffect(uint action)
    {
        if (!IsMerchantSword || !Active) return;
        if (action is >= 46625 and <= 46628 && swordTides.Count > 0) swordTides.RemoveAt(0);
        if (action == 0 && swordIcons.Count > 0) swordIcons.RemoveAt(0);
        if (action is 46623 or 46624 && swordIcons.Count > 0) swordIcons.RemoveAt(0);
        if (action is 46635 or 46636) swordKb.RemoveAll(c => c.Cast.Rule.Component == "ConcentrativityRocks");
        if (action == 46630) { swordBaits.Clear(); swordChains.Clear(); }
    }

    private void SwordIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsMerchantSword || !Active || icon != 376 || Primary == null) return;
        swordIcons.Add(new(++serial, Definition.Rules.Single(r => r.Component == "HeavensConfluenceIcon"),
            Primary, Actors.GetValueOrDefault(target) ?? actor, 0, Now.AddSeconds(5.1d)));
    }

    private void SwordTether(BozjaActor actor, uint id)
    {
        if (!IsMerchantSword || !Active || id != 371 || Actors.GetValueOrDefault(actor.ObservedTether.Target) is not { } target) return;
        swordBaits.Add(new(++serial, Definition.Rules.Single(r => r.Component == "UnyieldingWill"), actor, target, 0, default));
        if (target.Actor.Dead || !Party.Any(p => p.Slot is >= 0 and < 64 && p.EntityId == target.Actor.Id)) return;
        var previous = swordBaits.FirstOrDefault(b => ReferenceEquals(b.Target, actor));
        if (previous != null) swordChains[target] = (previous.Source, previous.Target);
    }

    private void UpdateMerchantSword()
    {
        if (!IsMerchantSword || !Active) return;
        foreach (var bait in swordBaits) bait.Length = MathF.Sqrt(DistanceSquared(bait.Source.Actor.Position, bait.Target.Actor.Position));
        swordIcons.RemoveAll(b => b.Target.Actor.Dead);
    }

    private static bool SwordAngleEqual(float a, float b, float tolerance)
        => MathF.Abs(MathF.IEEERemainder(a - b, 2 * MathF.PI)) <= tolerance;

    private BozjaCast SwordBaitView(BozjaRush bait, bool icon = false)
    {
        var from = bait.Source.Actor.Position with { Y = 0 };
        var to = bait.Target.Actor.Position with { Y = 0 };
        return new(bait.Generation, bait.Rule, bait.Source, icon ? to : from,
            ReferenceEquals(bait.Source, bait.Target) ? bait.Source.Actor.Rotation : MathF.Atan2(to.X - from.X, to.Z - from.Z), bait.Activation)
            { ShapeOverride = icon ? new CircleTemplate(5) : RayRectangleTemplate.Symmetric(4, bait.Length) };
    }

    private IEnumerable<BozjaAoe> SwordVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsMerchantSword || !Active) yield break;
        if (rule.Component is "WillOfTheUnderworld" or "CrusherOfLions" && viewer != null)
            foreach (var cast in swordCasts.Where(c => c.Rule == rule))
                foreach (var angle in SwordDebuffs.Angles(ViewerSlot(viewer), true))
                    if (SwordAngleEqual(cast.Rotation, angle, .02f)) yield return new(cast, false);
        foreach (var cast in rule.Component switch
        {
            "HeavensConfluence" => swordTides.Take(1),
            "ConcentravityMagnetFloor" => swordFloor,
            "WillOfTheUnderworldRocks" => swordRocksAoes,
            _ => Enumerable.Empty<BozjaCast>(),
        }) yield return new(cast, false);
        if (rule.Component == "HeavensConfluenceIcon")
            foreach (var bait in swordIcons.Where(b => !b.Source.Actor.Dead))
                yield return new(SwordBaitView(bait, true), false, viewer == null || bait.Target.Actor.Id != viewer.Actor.Id);
        if (rule.Component != "UnyieldingWill") yield break;
        foreach (var bait in swordBaits.Where(b => !b.Source.Actor.Dead))
        {
            var own = viewer != null && (bait.Target.Actor.Id == viewer.Actor.Id
                || swordChains.TryGetValue(viewer, out var chain) && ReferenceEquals(bait.Source, chain.Source));
            yield return new(SwordBaitView(bait), false, !own);
        }
    }

    private IEnumerable<BozjaZone> SwordNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantSword || !Active) yield break;
        if (rule.Component == "UnyieldingWill")
        {
            if (!swordBaits.Any(b => !b.Source.Actor.Dead) || SwordDebuffs.Angles(ViewerSlot(viewer)).Length == 0
                || !swordChains.TryGetValue(viewer, out var chain)) yield break;
            var source = chain.Source.Actor;
            var sourceSafe = !SwordDebuffs.Angles(ViewerSlot(viewer), true).Any(a => SwordAngleEqual(source.Rotation, a, .02f));
            var rect = RayRectangleTemplate.Symmetric(4, 40);
            yield return new("sword/chain/source", rule.Component, default,
                sourceSafe ? new MerchantSwordInvertedTemplate(rect, source.Position, source.Rotation) : rect, source.Position, source.Rotation);
            if (sourceSafe)
                yield return new("sword/chain/goal", rule.Component, default, new CircleTemplate(2 + source.HitboxRadius), source.Position, 0, Goal: true);
            else if (SwordDebuffs.UnyieldingAngle(ViewerSlot(viewer), source.Position.Z is -795f or -835f) is { } angle)
                yield return new("sword/chain/intermediate", rule.Component, default, rect, chain.Intermediate.Actor.Position, angle);
            yield break;
        }
        if (rule.Component == "ConcentrativityRocks")
        {
            if (swordKb.FirstOrDefault(c => c.Cast.Rule == rule) is { Cast: not null } kb)
                yield return new("sword/rocks/kb", rule.Component, swordRockFinish,
                    new MerchantSwordRockTemplate(Center, kb.Cast.Origin, kb.Pull), Center, 0);
            yield break;
        }
        if (rule.Component == "ConcentrativityKnockback") yield break;
        if (rule.Component == "HeavensConfluenceIcon")
        {
            foreach (var bait in swordIcons.Where(b => !b.Source.Actor.Dead))
            {
                if (!ReferenceEquals(bait.Target, viewer))
                {
                    var cast = SwordBaitView(bait, true);
                    yield return new($"sword/icon/{bait.Generation}", rule.Component, bait.Activation, cast.Shape, cast.Origin, cast.Rotation);
                }
                else if (!ReferenceEquals(bait.Source, bait.Target))
                    foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                        if (Actors.GetValueOrDefault(member.EntityId) is { Actor.Dead: false } actor && !ReferenceEquals(actor, viewer))
                            yield return new($"sword/icon/{bait.Generation}/{member.Slot}", rule.Component, bait.Activation,
                                new CircleTemplate(5), actor.Actor.Position, 0);
            }
            yield break;
        }
        foreach (var aoe in SwordVisible(viewer, rule).Where(a => a.Risky))
            yield return new($"sword/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "ConcentravityMagnetFloor" && swordFloor.Count > 0)
            yield return new("sword/floor/center", rule.Component, default,
                new MerchantSwordInvertedTemplate(new RectangleTemplate(32, 32), Center, 0), Center, 0);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> SwordMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantSword || !Active) yield break;
        var casts = swordKb.Where(c => c.Cast.Rule == rule);
        if (rule.Component == "ConcentrativityKnockback") casts = casts.Take(1);
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var kb in casts)
        {
            var cast = kb.Cast;
            if (WindImmune(viewer, cast.Activation)) continue;
            var delta = from - cast.Origin;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (!(length > 0)) continue;
            var slot = ViewerSlot(viewer);
            var distance = kb.Distance;
            if (rule.Component == "ConcentrativityKnockback")
                distance = (uint)slot < 64 && (SwordDebuffs.Floating & (1UL << slot)) != 0 ? 36f : 5f;
            if (kb.Pull) distance = -MathF.Min(length, distance);
            var to = from + distance * new Vector3(delta.X * (1f / length), 0, delta.Z * (1f / length));
            yield return (from, to, viewer.Actor.Rotation);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> SwordHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantSword || !Active) yield break;
        if (SwordMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
        if (rule.Component == "ConcentravityMagnetFloor" && swordFloor.Any(c => c.Contains(viewer.Actor.Position)))
            yield return new("Move to safe square!");
        if (rule.Component == "WillOfTheUnderworldRocks" && swordRocksAoes.Any(c => c.Contains(viewer.Actor.Position)))
            yield return new("Move behind safe rock!");
        var list = rule.Component == "UnyieldingWill" ? swordBaits : rule.Component == "HeavensConfluenceIcon" ? swordIcons : null;
        if (list == null || !list.Any(b => !b.Source.Actor.Dead)) yield break;
        var icon = ReferenceEquals(list, swordIcons);
        if (!icon && swordChains.TryGetValue(viewer, out var chain))
        {
            var delta = viewer.Actor.Position - chain.Intermediate.Actor.Position;
            var angle = MathF.Atan2(delta.X, delta.Z);
            var safe = SwordDebuffs.Angles(ViewerSlot(viewer));
            if (safe.Length > 0 && !safe.Any(a => SwordAngleEqual(angle, a, MathF.PI / 4)))
                yield return new("Face safe side to AOE!");
        }
        bool Clipped(BozjaRush bait) => Party.Where(p => p.Slot is >= 0 and < 64)
            .Any(p => p.EntityId != bait.Target.Actor.Id && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } actor
                && SwordBaitView(bait, icon).Contains(actor.Actor.Position));
        if (list.Any(b => !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id && Clipped(b)))
            yield return new("Bait away from raid!");
        if (list.Any(b => !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id && SwordBaitView(b, icon).Contains(viewer.Actor.Position)))
            yield return new("GTFO from baited aoe!");
        if (!icon && list.Any(b => b.Target.Actor.Id == viewer.Actor.Id && Clipped(b)))
            yield return new("Bait away from raid!");
    }

    private IEnumerable<BozjaDamage> SwordDamage(BozjaRule rule)
    {
        if (!IsMerchantSword || rule.Component != "HeavensConfluenceIcon") yield break;
        ulong mask = 0;
        foreach (var bait in swordIcons.Where(b => !b.Source.Actor.Dead))
        {
            var slot = ViewerSlot(bait.Target);
            if ((uint)slot < 64) mask |= 1UL << slot;
        }
        if (mask != 0) yield return new(mask, swordIcons[0].Activation, "Raidwide");
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> SwordBaitViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantSword || !Active) yield break;
        if (rule.Component == "HeavensConfluenceIcon")
            foreach (var bait in swordIcons.Where(b => !b.Source.Actor.Dead))
                yield return (SwordBaitView(bait, true), bait.Target.Actor.Id == viewer.Actor.Id);
        if (rule.Component != "UnyieldingWill") yield break;
        var hasChain = swordChains.TryGetValue(viewer, out var chain);
        foreach (var bait in swordBaits.Where(b => !b.Source.Actor.Dead))
        {
            var cast = SwordBaitView(bait);
            if (!hasChain || bait.Target.Actor.Id != viewer.Actor.Id && !ReferenceEquals(bait.Source, chain.Source))
                yield return (cast, false);
            if (bait.Target.Actor.Id == viewer.Actor.Id || hasChain && ReferenceEquals(bait.Source, chain.Source))
                yield return (cast, true);
        }
    }
}
