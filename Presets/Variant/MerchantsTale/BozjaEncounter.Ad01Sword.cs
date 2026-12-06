using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAd01Sword => Definition.PrimaryOid == 0x4B17;

    private static readonly GeometryTemplate Ad01SwordInnerCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate Ad01SwordOuterDonut = new DonutTemplate(8f, 60f);
    private static readonly GeometryTemplate Ad01SwordNearFarSpreadNav = new CircleTemplate(6f);
    private static readonly GeometryTemplate Ad01SwordWillRect = RayRectangleTemplate.Symmetric(4f, 40f);
    private static readonly GeometryTemplate Ad01SwordArenaEdgeRect = RayRectangleTemplate.Symmetric(10f, 20f);
    private static readonly GeometryTemplate Ad01SwordChainCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Ad01SwordSilentCircle = new CircleTemplate(8f);

    private static float Ad01SwordExtraCastTime(uint action) => action switch
    {
        46672 => 1f,
        46679 => 1.6f,
        _ => 0f,
    };

    private static readonly float[] Ad01SwordCardinals =
    [
        -90.004f * MathConstants.DegToRad,
        -0.003f * MathConstants.DegToRad,
        180f * MathConstants.DegToRad,
        89.999f * MathConstants.DegToRad,
    ];

    private readonly uint[] ad01SwordMalefic = new uint[4];

    // MaleficPortent (tether 357..360)
    private readonly Dictionary<BozjaActor, uint> ad01SwordPortentTethers = [];
    private ulong ad01SwordPortentMask;

    // UnyieldingWill (tether 371)
    private readonly List<BozjaRush> ad01SwordWillBaits = [];
    private readonly List<(BozjaActor Source, BozjaActor Target)> ad01SwordWillTethers = [];
    private readonly Dictionary<BozjaActor, (BozjaActor Source, BozjaActor Intermediate)> ad01SwordWillChains = [];

    // HeavensConfluence
    private readonly List<BozjaCast> ad01SwordConfluence = [];

    // NearFarFromHeaven (icon 648 + cast + effect)
    private BozjaActor? ad01SwordNearFarTarget;
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01SwordNearFarStacks = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01SwordNearFarSpreads = [];

    // Filtered casts (MaleficAlignment, WillOfTheUnderworld, WillOfTheUnderworld1)
    private readonly List<BozjaCast> ad01SwordFilteredCasts = [];

    // SilentEight (icon 499 + effect 46678)
    private readonly List<BozjaRush> ad01SwordSilentBaits = [];

    // SteelsbreathReleaseArena (EAnim 0x1EBF72)
    private readonly List<BozjaCast> ad01SwordArenaAoes = [];

    // ChainTether (StretchTetherDuo 163 / 1)
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> ad01SwordChainBaits = [];
    private readonly List<(BozjaActor Actor, uint TetherId)> ad01SwordChainTethers = [];
    private readonly List<(BozjaActor Actor, DateTime Activation)> ad01SwordChainDelays = [];

    private void ClearAd01Sword()
    {
        Array.Clear(ad01SwordMalefic);
        ad01SwordPortentTethers.Clear();
        ad01SwordPortentMask = 0;
        ad01SwordWillBaits.Clear();
        ad01SwordWillTethers.Clear();
        ad01SwordWillChains.Clear();
        ad01SwordConfluence.Clear();
        ad01SwordNearFarTarget = null;
        ad01SwordNearFarStacks.Clear();
        ad01SwordNearFarSpreads.Clear();
        ad01SwordFilteredCasts.Clear();
        ad01SwordSilentBaits.Clear();
        ad01SwordArenaAoes.Clear();
        ad01SwordChainBaits.Clear();
        ad01SwordChainTethers.Clear();
        ad01SwordChainDelays.Clear();
    }

    private void BeginAd01SwordRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "DebuffTracker")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                Ad01SwordStatus(actor, status, true, rule);
        if (actor.ObservedTether.Target != 0 && rule.Component is "MaleficPortent" or "UnyieldingWill" or "ChainTether")
            Ad01SwordTether(actor, actor.ObservedTether, false, rule);
        if (actor.Cast != null)
            Start(actor, rule);
    }

    private void Ad01SwordStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Sword || !Active || (onlyRule != null && onlyRule.Component != "DebuffTracker"))
            return;
        if (status.Id is >= 4773 and <= 4787)
        {
            var slot = ViewerSlot(actor);
            if ((uint)slot < 4)
            {
                if (gain) ad01SwordMalefic[slot] = status.Id;
                else if ((status.ExpiresAt - Now).TotalSeconds < 2d) ad01SwordMalefic[slot] = 0;
            }
        }
    }

    private bool StartAd01Sword(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAd01Sword)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "HeavensConfluence":
                if (aid is 46662 or 46663)
                {
                    var pos = actor.Actor.Position with { Y = 0 };
                    var act = Activation(actor);
                    ad01SwordConfluence.Add(new(++serial, rule, actor, pos, 0f, act)
                    { ShapeOverride = aid == 46662 ? Ad01SwordInnerCircle : Ad01SwordOuterDonut });
                    ad01SwordConfluence.Add(new(++serial, rule, actor, pos, 0f, act.AddSeconds(2d))
                    { ShapeOverride = aid == 46662 ? Ad01SwordOuterDonut : Ad01SwordInnerCircle });
                }
                return true;
            case "NearFarFromHeaven":
                if (ad01SwordNearFarTarget != null)
                {
                    if (aid is 47562 or 47563)
                        ad01SwordNearFarSpreads.Add((ad01SwordNearFarTarget, Activation(actor)));
                    else if (aid is 47564 or 47565)
                        ad01SwordNearFarStacks.Add((ad01SwordNearFarTarget, Activation(actor)));
                }
                return true;
            case "MaleficAlignment":
            case "WillOfTheUnderworld":
            case "WillOfTheUnderworld1":
                ad01SwordFilteredCasts.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor)) { Action = aid });
                return true;
            case "DebuffTracker":
            case "MaleficPortent":
            case "UnyieldingWill":
            case "EchoingHushPuddle":
            case "SilentEight":
            case "SteelsbreathReleaseArena":
            case "ChainTether":
                return true;
            default:
                return false;
        }
    }

    private bool FinishAd01Sword(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsAd01Sword)
            return false;
        switch (rule.Component)
        {
            case "MaleficAlignment":
            case "WillOfTheUnderworld":
            case "WillOfTheUnderworld1":
            {
                var idx = ad01SwordFilteredCasts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                if (idx >= 0) ad01SwordFilteredCasts.RemoveAt(idx);
                return true;
            }
            case "DebuffTracker":
            case "MaleficPortent":
            case "UnyieldingWill":
            case "HeavensConfluence":
            case "NearFarFromHeaven":
            case "EchoingHushPuddle":
            case "SilentEight":
            case "SteelsbreathReleaseArena":
            case "ChainTether":
                return true;
            default:
                return false;
        }
    }

    private void Ad01SwordEffect(uint action)
    {
        if (!IsAd01Sword || !Active)
            return;
        if (action == 46653)
        {
            ad01SwordPortentTethers.Clear();
            ad01SwordPortentMask = 0;
        }
        if (action == 46656)
        {
            ad01SwordWillBaits.Clear();
            ad01SwordWillChains.Clear();
            ad01SwordWillTethers.Clear();
        }
        if (action is 46662 or 46663 or 46664 or 46665 && ad01SwordConfluence.Count > 0)
            ad01SwordConfluence.RemoveAt(0);
        if (action is 46658 or 46659 or 46660 or 46661)
        {
            ad01SwordNearFarTarget = null;
            ad01SwordNearFarStacks.Clear();
            ad01SwordNearFarSpreads.Clear();
        }
        if (action == 46678)
            ad01SwordSilentBaits.Clear();
    }

    private void Ad01SwordIcon(BozjaActor actor, uint icon)
    {
        if (!IsAd01Sword || !Active)
            return;
        if (icon == 648)
            ad01SwordNearFarTarget = actor;
        if (icon == 499)
            ad01SwordSilentBaits.Add(new(++serial, Definition.Rules.Single(r => r.Component == "SilentEight"),
                actor, actor, 0, Now.AddSeconds(5d)));
    }

    private void Ad01SwordAnimation(ulong source, uint state)
    {
        if (!IsAd01Sword || !Active || !Actors.TryGetValue(source, out var actor) || actor.Actor.Oid != 0x1EBF72)
            return;
        if (state == 0x00010002)
        {
            var rule = Definition.Rules.Single(r => r.Component == "SteelsbreathReleaseArena");
            ad01SwordArenaAoes.Add(new(++serial, rule, actor, Center + new Vector3(0f, 0f, -15f), 90f * MathConstants.DegToRad, default) { ShapeOverride = Ad01SwordArenaEdgeRect });
            ad01SwordArenaAoes.Add(new(++serial, rule, actor, Center + new Vector3(15f, 0f, 0f), 0f, default) { ShapeOverride = Ad01SwordArenaEdgeRect });
            ad01SwordArenaAoes.Add(new(++serial, rule, actor, Center + new Vector3(0f, 0f, 15f), -90f * MathConstants.DegToRad, default) { ShapeOverride = Ad01SwordArenaEdgeRect });
            ad01SwordArenaAoes.Add(new(++serial, rule, actor, Center + new Vector3(-15f, 0f, 0f), 180f * MathConstants.DegToRad, default) { ShapeOverride = Ad01SwordArenaEdgeRect });
        }
        else if (state == 0x00040008)
        {
            ad01SwordArenaAoes.Clear();
        }
    }

    private void Ad01SwordTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Sword || !Active)
            return;

        if (tether.Id is >= 357 and <= 360 && (onlyRule == null || onlyRule.Component == "MaleficPortent"))
        {
            var slot = ViewerSlot(source);
            if (slot != -1)
            {
                if (remove)
                {
                    if (ad01SwordPortentTethers.Remove(source) && (uint)slot < 64)
                        ad01SwordPortentMask &= ~(1UL << slot);
                }
                else
                {
                    ad01SwordPortentTethers[source] = tether.Id;
                    if ((uint)slot < 64)
                        ad01SwordPortentMask |= 1UL << slot;
                }
            }
        }

        if (tether.Id == 371 && (onlyRule == null || onlyRule.Component == "UnyieldingWill")
            && Actors.TryGetValue(tether.Target, out var willTarget))
        {
            if (!remove)
            {
                ad01SwordWillTethers.Add((source, willTarget));
                ad01SwordWillBaits.Add(new(++serial, Definition.Rules.Single(r => r.Component == "UnyieldingWill"),
                    source, willTarget, 0, default));
                if (Party.Any(p => p.Slot is >= 0 and < 64 && p.EntityId == willTarget.Actor.Id))
                {
                    for (var i = 0; i < ad01SwordWillTethers.Count; ++i)
                        if (ReferenceEquals(ad01SwordWillTethers[i].Target, source))
                        {
                            ad01SwordWillChains[willTarget] = (ad01SwordWillTethers[i].Source, ad01SwordWillTethers[i].Target);
                            break;
                        }
                }
            }
        }

        if (tether.Id is 163 or 1 && (onlyRule == null || onlyRule.Component == "ChainTether")
            && Actors.TryGetValue(tether.Target, out var chainTarget))
        {
            var sourceInRaid = Party.Any(p => p.Slot is >= 0 and < 64 && p.EntityId == source.Actor.Id);
            var (player, enemy) = sourceInRaid ? (source, chainTarget) : (chainTarget, source);
            if (remove)
            {
                ad01SwordChainBaits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
                ad01SwordChainTethers.Remove((chainTarget, tether.Id));
            }
            else
            {
                var idx = ad01SwordChainDelays.FindIndex(d => ReferenceEquals(d.Actor, player));
                if (idx < 0)
                {
                    ad01SwordChainDelays.Add((player, Now.AddSeconds(30d)));
                    idx = ad01SwordChainDelays.Count - 1;
                }
                var act = ad01SwordChainDelays[idx].Activation;
                ad01SwordChainBaits.Add((enemy, player, act));
                ad01SwordChainTethers.Add((player, tether.Id));
            }
        }
    }

    private void UpdateAd01Sword()
    {
        if (!IsAd01Sword || !Active)
            return;
        foreach (var bait in ad01SwordWillBaits)
            bait.Length = MathF.Sqrt(DistanceSquared(bait.Source.Actor.Position, bait.Target.Actor.Position));
        for (var i = ad01SwordChainDelays.Count - 1; i >= 0; --i)
            if (ad01SwordChainDelays[i].Activation.AddSeconds(1d) <= Now)
                ad01SwordChainDelays.RemoveAt(i);
    }

    private float[] Ad01SwordAngles(int slot, bool unsafeSide)
    {
        if ((uint)slot >= 4 || ad01SwordMalefic[slot] == 0)
            return [];
        int[] indices = ad01SwordMalefic[slot] switch
        {
            4773 => unsafeSide ? [0] : [3],
            4774 => unsafeSide ? [3] : [0],
            4775 => unsafeSide ? [0, 3] : [3, 0],
            4776 => unsafeSide ? [2] : [1],
            4777 => unsafeSide ? [2, 0] : [1, 3],
            4778 => unsafeSide ? [2, 3] : [1, 0],
            4779 => unsafeSide ? [2, 0, 3] : [1, 3, 0],
            4780 => unsafeSide ? [1] : [2],
            4781 => unsafeSide ? [1, 0] : [2, 3],
            4782 => unsafeSide ? [1, 3] : [2, 0],
            4783 => unsafeSide ? [1, 0, 3] : [2, 3, 0],
            4784 => unsafeSide ? [1, 2] : [2, 1],
            4785 => unsafeSide ? [1, 2, 0] : [2, 1, 3],
            4786 => unsafeSide ? [1, 2, 3] : [2, 1, 0],
            4787 => unsafeSide ? [1, 2, 0, 3] : [2, 1, 3, 0],
            _ => [],
        };
        var result = new float[indices.Length];
        for (var i = 0; i < indices.Length; ++i)
            result[i] = Ad01SwordCardinals[indices[i]];
        return result;
    }

    private float? Ad01SwordUnyieldingAngle(int slot, bool sourceNorthSouth)
    {
        if ((uint)slot >= 4 || ad01SwordMalefic[slot] == 0)
            return null;
        var index = ad01SwordMalefic[slot] switch
        {
            4777 => sourceNorthSouth ? 0 : 2,
            4781 => sourceNorthSouth ? 0 : 1,
            4778 => sourceNorthSouth ? 3 : 2,
            4782 => sourceNorthSouth ? 3 : 1,
            _ => -1,
        };
        return index < 0 ? null : Ad01SwordCardinals[index];
    }

    private bool Ad01SwordPortentSafe(BozjaActor pc, uint tetherId)
    {
        var slot = ViewerSlot(pc);
        if ((uint)slot >= 4)
            return true;
        var m = ad01SwordMalefic[slot];
        return tetherId switch
        {
            357 => m is not (4780 or 4781 or 4782 or 4783 or 4784 or 4785 or 4786 or 4787),
            358 => m is not (4773 or 4775 or 4777 or 4779 or 4781 or 4783 or 4785 or 4787),
            359 => m is not (4774 or 4775 or 4778 or 4779 or 4782 or 4783 or 4786 or 4787),
            360 => m is not (4776 or 4777 or 4778 or 4779 or 4784 or 4785 or 4786 or 4787),
            _ => true,
        };
    }

    private IEnumerable<BozjaActor> Ad01SwordPuddles()
        => Actors.Values.Where(a => a.Actor.Oid == 0x1EBF73 && !a.Destroyed && a.Actor.RenderFlags == 0);

    private static BozjaCast Ad01SwordWillView(BozjaRush bait)
    {
        var from = bait.Source.Actor.Position with { Y = 0 };
        var to = bait.Target.Actor.Position with { Y = 0 };
        return new(bait.Generation, bait.Rule, bait.Source, from,
            ReferenceEquals(bait.Source, bait.Target) ? bait.Source.Actor.Rotation : MathF.Atan2(to.X - from.X, to.Z - from.Z), bait.Activation)
        { ShapeOverride = RayRectangleTemplate.Symmetric(4f, bait.Length) };
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> Ad01SwordBaitViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        if (rule.Component == "SilentEight")
        {
            foreach (var b in ad01SwordSilentBaits.Where(b => !b.Source.Actor.Dead))
            {
                var cast = new BozjaCast(b.Generation, b.Rule, b.Source, b.Target.Actor.Position with { Y = 0 },
                    b.Source.Actor.Rotation, b.Activation) { ShapeOverride = Ad01SwordSilentCircle };
                yield return (cast, ReferenceEquals(b.Target, viewer));
            }
            yield break;
        }
        if (rule.Component != "UnyieldingWill")
            yield break;
        var hasPlayer = ad01SwordWillChains.TryGetValue(viewer, out var playerTether);
        foreach (var b in ad01SwordWillBaits.Where(b => !b.Source.Actor.Dead))
        {
            var cast = Ad01SwordWillView(b);
            if (!hasPlayer || !ReferenceEquals(b.Target, viewer) && !ReferenceEquals(b.Source, playerTether.Source))
                yield return (cast, false);
            if (ReferenceEquals(b.Target, viewer) || hasPlayer && ReferenceEquals(b.Source, playerTether.Source))
                yield return (cast, true);
        }
    }

    internal bool Ad01SwordSilentActive => IsAd01Sword && Active && ad01SwordSilentBaits.Any(b => !b.Source.Actor.Dead);

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ad01SwordPortentLines(BozjaActor viewer)
    {
        if (!IsAd01Sword || !Active || ad01SwordPortentTethers.Count == 0 || Primary == null)
            yield break;
        var slot = ViewerSlot(viewer);
        if ((uint)slot < 64 && (ad01SwordPortentMask & (1UL << slot)) != 0 && ad01SwordPortentTethers.TryGetValue(viewer, out var tid))
        {
            yield return (Primary.Actor.Position, viewer.Actor.Position, Ad01SwordPortentSafe(viewer, tid));
            yield break;
        }
        foreach (var (player, tetherId) in ad01SwordPortentTethers)
            if (!Ad01SwordPortentSafe(player, tetherId) && Ad01SwordPortentSafe(viewer, tetherId))
                yield return (Primary.Actor.Position, player.Actor.Position, false);
    }

    internal IEnumerable<(Vector3 Center, float Radius, bool Safe)> Ad01SwordPortentOutlines(BozjaActor viewer)
    {
        if (!IsAd01Sword || !Active || ad01SwordPortentTethers.Count == 0)
            yield break;
        var slot = ViewerSlot(viewer);
        if ((uint)slot < 64 && (ad01SwordPortentMask & (1UL << slot)) != 0 && ad01SwordPortentTethers.TryGetValue(viewer, out var tid))
        {
            if (!Ad01SwordPortentSafe(viewer, tid))
                foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64 && p.Slot != slot).OrderBy(p => p.Slot))
                    if (Actors.TryGetValue(pm.EntityId, out var ally) && Ad01SwordPortentSafe(ally, tid))
                        yield return (ally.Actor.Position, 1.5f, false);
            yield break;
        }
        foreach (var (player, tetherId) in ad01SwordPortentTethers)
            if (!Ad01SwordPortentSafe(player, tetherId) && Ad01SwordPortentSafe(viewer, tetherId))
                yield return (player.Actor.Position, 1.5f, false);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ad01SwordChainLines(BozjaActor viewer)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        var viewerBaits = ad01SwordChainBaits.Where(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)).ToArray();
        if (viewerBaits.Length == 0)
            yield break;
        var safe = ad01SwordChainTethers.Contains((viewer, 1u)) && !ad01SwordChainTethers.Contains((viewer, 163u));
        if (!safe && !ad01SwordChainTethers.Contains((viewer, 163u)))
            yield break;
        foreach (var (source, target, _) in viewerBaits)
            yield return (source.Actor.Position, target.Actor.Position, safe);
    }

    internal IEnumerable<(Vector3 Center, float Radius, bool Safe)> Ad01SwordNearFarOutlines(BozjaActor viewer)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        foreach (var (t, _) in ad01SwordNearFarStacks)
        {
            var danger = !ReferenceEquals(t, viewer) && (ad01SwordNearFarStacks.Any(s => ReferenceEquals(s.Target, viewer)) || ad01SwordNearFarSpreads.Any(s => ReferenceEquals(s.Target, viewer)));
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 5f, !danger);
        }
        foreach (var (t, _) in ad01SwordNearFarSpreads)
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 5f, false);
    }

    private IEnumerable<BozjaAoe> Ad01SwordVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        switch (rule.Component)
        {
            case "HeavensConfluence":
                foreach (var c in ad01SwordConfluence.Take(1)) yield return new(c, false);
                yield break;
            case "EchoingHushPuddle":
                foreach (var a in Ad01SwordPuddles())
                    yield return new(new(-a.BirthOrder, rule, a, a.Actor.Position with { Y = 0 }, a.Actor.Rotation, default)
                    { ShapeOverride = Ad01SwordInnerCircle }, false);
                yield break;
            case "SteelsbreathReleaseArena":
                foreach (var c in ad01SwordArenaAoes) yield return new(c, false);
                yield break;
            case "MaleficAlignment":
            case "WillOfTheUnderworld":
            case "WillOfTheUnderworld1":
                if (viewer != null)
                {
                    var angles = Ad01SwordAngles(ViewerSlot(viewer), true);
                    foreach (var c in ad01SwordFilteredCasts.Where(c => c.Rule == rule))
                        foreach (var a in angles)
                            if (SwordAngleEqual(c.Rotation, a, 0.02f))
                                yield return new(c, false);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaZone> Ad01SwordNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        switch (rule.Component)
        {
            case "HeavensConfluence":
            case "EchoingHushPuddle":
            case "SteelsbreathReleaseArena":
            case "MaleficAlignment":
            case "WillOfTheUnderworld":
            case "WillOfTheUnderworld1":
            {
                var i = 0;
                foreach (var aoe in Ad01SwordVisible(viewer, rule).Where(a => a.Risky))
                    yield return new($"ad01sword/{rule.Component}/{i++}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, Obstacle: rule.Component == "EchoingHushPuddle");
                yield break;
            }
            case "UnyieldingWill":
            {
                var slot = ViewerSlot(viewer);
                if (!ad01SwordWillBaits.Any(b => !b.Source.Actor.Dead) || Ad01SwordAngles(slot, false).Length == 0
                    || !ad01SwordWillChains.TryGetValue(viewer, out var tethers))
                    yield break;
                var source = tethers.Source;
                var inter = tethers.Intermediate;
                var sourceSafe = !Ad01SwordAngles(slot, true).Any(a => SwordAngleEqual(source.Actor.Rotation, a, 0.02f));
                if (sourceSafe)
                {
                    yield return new("ad01sword/will/source", rule.Component, default,
                        new MerchantSwordInvertedTemplate(Ad01SwordWillRect, source.Actor.Position, source.Actor.Rotation),
                        source.Actor.Position, source.Actor.Rotation);
                    yield return new("ad01sword/will/goal", rule.Component, default,
                        new CircleTemplate(2f + source.Actor.HitboxRadius), source.Actor.Position, 0f, Goal: true);
                    yield break;
                }
                yield return new("ad01sword/will/source", rule.Component, default, Ad01SwordWillRect,
                    source.Actor.Position, source.Actor.Rotation);
                if (Ad01SwordUnyieldingAngle(slot, source.Actor.Position.Z is -795f or -835f) is { } interAngle)
                    yield return new("ad01sword/will/inter", rule.Component, default, Ad01SwordWillRect,
                        inter.Actor.Position, interAngle);
                yield break;
            }
            case "NearFarFromHeaven":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, ad01SwordNearFarStacks, ad01SwordNearFarSpreads, 5f, Ad01SwordNearFarSpreadNav))
                    yield return z;
                yield break;
            case "SilentEight":
            {
                var active = ad01SwordSilentBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                var i = 0;
                foreach (var b in active)
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new($"ad01sword/silent/{i++}", rule.Component, b.Activation,
                            Ad01SwordSilentCircle, b.Target.Actor.Position, 0f);
                yield break;
            }
            case "ChainTether":
            {
                var i = 0;
                foreach (var (source, target, act) in ad01SwordChainBaits)
                    if (!source.Actor.Dead && ReferenceEquals(target, viewer))
                        yield return new($"ad01sword/chain/{i++}", rule.Component, act, Ad01SwordChainCircle, source.Actor.Position, 0f);
                yield break;
            }
        }
    }

    private IEnumerable<BozjaHint> Ad01SwordHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        switch (rule.Component)
        {
            case "MaleficPortent":
            {
                if (ad01SwordPortentTethers.Count == 0)
                    yield break;
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && (ad01SwordPortentMask & (1UL << slot)) != 0)
                {
                    if (ad01SwordPortentTethers.TryGetValue(viewer, out var tid) && !Ad01SwordPortentSafe(viewer, tid))
                        yield return new("Pass tether to another player!");
                }
                else
                {
                    var canIntercept = false;
                    foreach (var (player, tid) in ad01SwordPortentTethers)
                        if (!Ad01SwordPortentSafe(player, tid) && Ad01SwordPortentSafe(viewer, tid))
                        {
                            canIntercept = true;
                            break;
                        }
                    if (canIntercept)
                        yield return new("Grab the tether!");
                }
                yield break;
            }
            case "UnyieldingWill":
            {
                var active = ad01SwordWillBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Length == 0)
                    yield break;
                if (ad01SwordWillChains.TryGetValue(viewer, out var tethers))
                {
                    var delta = viewer.Actor.Position - tethers.Intermediate.Actor.Position;
                    var angle = MathF.Atan2(delta.X, delta.Z);
                    var safeAngles = Ad01SwordAngles(ViewerSlot(viewer), false);
                    if (safeAngles.Length > 0 && !safeAngles.Any(a => SwordAngleEqual(angle, a, 45f * MathConstants.DegToRad)))
                        yield return new("Face safe side to AOE!");
                }
                bool Clipped(BozjaRush b) => Party.Where(p => p.Slot is >= 0 and < 64)
                    .Any(p => p.EntityId != b.Target.Actor.Id && Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead
                        && Ad01SwordWillView(b).Contains(a.Actor.Position));
                foreach (var b in active)
                    if (ReferenceEquals(b.Target, viewer) && Clipped(b))
                    {
                        yield return new("Bait away from raid!");
                        break;
                    }
                foreach (var b in active)
                    if (!ReferenceEquals(b.Target, viewer) && Ad01SwordWillView(b).Contains(viewer.Actor.Position))
                    {
                        yield return new("GTFO from baited aoe!");
                        break;
                    }
                foreach (var b in ad01SwordWillBaits)
                    if (ReferenceEquals(b.Target, viewer) && Clipped(b))
                    {
                        yield return new("Bait away from raid!");
                        break;
                    }
                yield break;
            }
            case "NearFarFromHeaven":
                foreach (var h in UniformStackSpreadHints(viewer, ad01SwordNearFarStacks, ad01SwordNearFarSpreads, 5f, 5f))
                    yield return h;
                yield break;
            case "SilentEight":
            {
                var active = ad01SwordSilentBaits.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Length == 0)
                    yield break;
                foreach (var b in active)
                    if (ReferenceEquals(b.Target, viewer) && Party.Where(p => p.Slot is >= 0 and < 64)
                        .Any(p => p.EntityId != b.Target.Actor.Id && Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead
                            && DistanceSquared(a.Actor.Position, b.Target.Actor.Position) <= 64f))
                    {
                        yield return new("Bait away from raid!");
                        break;
                    }
                foreach (var b in active)
                    if (!ReferenceEquals(b.Target, viewer) && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= 64f)
                    {
                        yield return new("GTFO from baited aoe!");
                        break;
                    }
                yield break;
            }
            case "ChainTether":
            {
                var bait = ad01SwordChainBaits.FirstOrDefault(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer));
                if (bait.Target == null)
                    yield break;
                var distSq = DistanceSquared(bait.Source.Actor.Position, viewer.Actor.Position);
                if (distSq < 400f && ad01SwordChainTethers.Contains((viewer, 163u)))
                    yield return new("Stretch tether further!");
                else if (distSq >= 400f || ad01SwordChainTethers.Contains((viewer, 1u)))
                    yield return new("Tether is stretched!", false);
                yield break;
            }
        }
    }

    private IEnumerable<BozjaDamage> Ad01SwordDamage(BozjaRule rule)
    {
        if (!IsAd01Sword || !Active)
            yield break;
        if (rule.Component == "NearFarFromHeaven")
            foreach (var d in UniformStackSpreadDamage(ad01SwordNearFarStacks, ad01SwordNearFarSpreads))
                yield return d;
    }
}
