using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsBlackCatNormal => Definition == BlackCatNormalCatalog.Definition;
    internal bool HasBlackCatDrawing => IsBlackCatNormal && !Completed && Primary != null;

    private static readonly float[] BlackCatCardinals = [-90.004f * (MathF.PI / 180f), -0.003f * (MathF.PI / 180f), 180f * (MathF.PI / 180f), 89.999f * (MathF.PI / 180f)];
    private static readonly float[] BlackCatIntercardinals = [-45.003f * (MathF.PI / 180f), 44.998f * (MathF.PI / 180f), 134.999f * (MathF.PI / 180f), -135.005f * (MathF.PI / 180f)];
    private static readonly GeometryTemplate BlackCatTileShape = new RectangleTemplate(10, 10);
    private static readonly GeometryTemplate BlackCatMouserShape = RayRectangleTemplate.Symmetric(10, 10);
    private static readonly GeometryTemplate BlackCatOneTwoShape = new FanTemplate(60, MathF.PI);
    private static readonly GeometryTemplate BlackCatCrossShape = new FanTemplate(60, 45f * (MathF.PI / 180f));
    private static readonly GeometryTemplate BlackCatPounceCircleShape = new CircleTemplate(11);
    private static readonly GeometryTemplate BlackCatOvershadowShape = RayRectangleTemplate.Symmetric(5, 60);

    private float blackCatRadius = 20;
    private uint blackCatDamagedMask;
    private uint blackCatDestroyedMask;
    private bool blackCatCustomArena;
    private ClipperPolygon blackCatPoly = ClipperPolygon.Empty;
    private ClipperPolygon blackCatInsetPoly = ClipperPolygon.Empty;
    private bool blackCatElevatePolyDirty;
    private ClipperPolygon blackCatElevatePoly = ClipperPolygon.Empty;
    private ClipperPolygon? blackCatShockwavePoly;

    private BozjaActor? blackCatTetherSource;
    private BozjaActor? blackCatTetherTarget;
    private DateTime blackCatElevateActivation;
    private Vector3 blackCatElevateCache;
    private BozjaCast? blackCatImpactAoe;

    private readonly List<(BozjaCast Cast, bool Danger)> blackCatMouser = [];
    private int blackCatMouserNumCasts;

    private readonly List<BozjaCast> blackCatOneTwo = [];
    private int blackCatOneTwoPattern; // 0 none, 1 WestEast, 2 EastWest
    private BozjaActor? blackCatOneTwoHelper;

    private readonly List<BozjaCast> blackCatCrossing = [];
    private int blackCatCrossPattern; // 0 none, 1 Cardinals, 2 Intercardinals
    private BozjaActor? blackCatCrossHelper;

    private readonly List<(BozjaCast Cast, bool Danger)> blackCatPounce = [];
    private readonly List<BozjaCast> blackCatOvershadow = [];

    private BozjaRule BlackCatRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float BlackCatExtraCastTime(uint actionId) => actionId switch
    {
        37661 or 37692 => 1.0f,
        _ => 0f,
    };

    private void ClearBlackCatNormal()
    {
        blackCatRadius = 20;
        blackCatDamagedMask = 0;
        blackCatDestroyedMask = 0;
        blackCatCustomArena = false;
        blackCatPoly = ClipperPolygon.Empty;
        blackCatInsetPoly = ClipperPolygon.Empty;
        blackCatElevatePolyDirty = true;
        blackCatElevatePoly = ClipperPolygon.Empty;
        blackCatShockwavePoly = null;
        blackCatTetherSource = blackCatTetherTarget = null;
        blackCatElevateActivation = default;
        blackCatElevateCache = default;
        blackCatImpactAoe = null;
        blackCatMouser.Clear();
        blackCatMouserNumCasts = 0;
        blackCatOneTwo.Clear();
        blackCatOneTwoPattern = 0;
        blackCatOneTwoHelper = null;
        blackCatCrossing.Clear();
        blackCatCrossPattern = 0;
        blackCatCrossHelper = null;
        blackCatPounce.Clear();
        blackCatOvershadow.Clear();
    }

    private void BlackCatCreated(BozjaActor actor)
    {
        if (!IsBlackCatNormal || !Active || actor.Actor.Oid != 0x429E) return;
        blackCatOneTwoHelper = actor;
        blackCatCrossHelper = actor;
        TryInitBlackCatOneTwo();
        TryInitBlackCatCrossing();
    }

    private void BlackCatTether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        if (!IsBlackCatNormal || !Active || tether.Id is not (267 or 268)) return;
        if (Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            blackCatTetherSource = source;
            blackCatTetherTarget = target;
        }
    }

    private void BlackCatStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsBlackCatNormal || !Active || !gain) return;
        if (status.Param != 0x307 && blackCatCrossPattern == 0)
        {
            if (status.Id == 2056) blackCatCrossPattern = 1;
            else if (status.Id == 2193) blackCatCrossPattern = 2;
            TryInitBlackCatCrossing();
        }
    }

    private void BlackCatMap(byte index, uint state)
    {
        if (!IsBlackCatNormal || !Active || index > 0x0F) return;
        var bit = 1u << index;
        if (state == 0x00020001u)
            blackCatDamagedMask |= bit;
        else if (state == 0x00200010u)
        {
            blackCatDamagedMask &= ~bit;
            blackCatDestroyedMask |= bit;
        }
        else if (state is 0x01000004u or 0x00800004u)
        {
            blackCatDamagedMask &= ~bit;
            blackCatDestroyedMask &= ~bit;
        }

        var (shape, center, radius, poly, inset) = BlackCatNormalArena.Build(blackCatDestroyedMask);
        Arena = shape;
        Center = center;
        blackCatRadius = radius;
        blackCatPoly = poly;
        blackCatInsetPoly = inset;
        blackCatCustomArena = true;
        blackCatElevatePolyDirty = true;

        if (state is 0x00020001u or 0x00200010u && blackCatMouser.Count != 0)
            blackCatMouser.RemoveAt(0);
    }

    private bool StartBlackCatNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsBlackCatNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "ElevateAndEviscerate" when spell.ActionId == 37655:
                blackCatElevateActivation = Activation(actor);
                break;
            case "Mouser" when spell.ActionId is 37653 or 39275:
                blackCatMouser.Add((new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Now.AddSeconds(9.7d)), false));
                break;
            case "OneTwoPaw":
                switch (spell.ActionId)
                {
                    case 37642 or 37643 or 37645 or 37646:
                        blackCatOneTwo.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                            spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                        if (blackCatOneTwo.Count == 2 && blackCatOneTwo[0].Activation > blackCatOneTwo[1].Activation)
                            (blackCatOneTwo[0], blackCatOneTwo[1]) = (blackCatOneTwo[1], blackCatOneTwo[0]);
                        break;
                    case 37663 or 37665:
                        blackCatOneTwoPattern = 2;
                        TryInitBlackCatOneTwo();
                        break;
                    case 37664 or 37666:
                        blackCatOneTwoPattern = 1;
                        TryInitBlackCatOneTwo();
                        break;
                }
                break;
            case "BlackCatCrossing" when spell.ActionId is 37649 or 37650:
                blackCatCrossing.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                if (blackCatCrossing.Count == 8)
                {
                    var sorted = blackCatCrossing.ToArray();
                    SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
                    blackCatCrossing.Clear();
                    blackCatCrossing.AddRange(sorted);
                }
                break;
            case "Shockwave" when spell.ActionId == 37662:
                Casts.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                break;
            case "PredaceousPounce":
                switch (spell.ActionId)
                {
                    case 37682 or 37684 or 37686 or 37688 or 37690 or 39630:
                        var pos = actor.Actor.Position with { Y = 0 };
                        var targetPos = spell.Location with { Y = 0 };
                        var dx = targetPos.X - pos.X;
                        var dz = targetPos.Z - pos.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        AddBlackCatPounce(RayRectangleTemplate.Symmetric(6, len), pos, MathF.Atan2(dx, dz), Activation(actor));
                        break;
                    case 37683 or 37685 or 37687 or 37689 or 37691 or 39631:
                        AddBlackCatPounce(BlackCatPounceCircleShape, spell.Location with { Y = 0 },
                            0f, Activation(actor));
                        break;
                }
                break;
        }
        return true;
    }

    private void AddBlackCatPounce(GeometryTemplate shape, Vector3 origin, float rotation, DateTime activation)
    {
        blackCatPounce.Add((new(++serial, BlackCatRule("PredaceousPounce"), Primary!, origin, rotation, activation)
        {
            ShapeOverride = shape,
        }, false));
        if (blackCatPounce.Count == 12)
        {
            var sorted = blackCatPounce.Select(x => x.Cast).ToArray();
            SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
            for (var i = 0; i < sorted.Length; ++i)
                blackCatPounce[i] = (sorted[i] with { Activation = Now.AddSeconds(13.5d + i * 0.5d) }, false);
        }
    }

    private void TryInitBlackCatOneTwo()
    {
        if (blackCatOneTwoHelper == null || blackCatOneTwoPattern == 0) return;
        var pos = blackCatOneTwoHelper.Actor.Position with { Y = 0 };
        var rule = BlackCatRule("OneTwoPaw");
        var first = blackCatOneTwoPattern == 2 ? BlackCatCardinals[3] : BlackCatCardinals[0];
        var second = blackCatOneTwoPattern == 2 ? BlackCatCardinals[0] : BlackCatCardinals[3];
        blackCatOneTwo.Add(new(++serial, rule, blackCatOneTwoHelper, pos, first, Now.AddSeconds(8.7d)));
        blackCatOneTwo.Add(new(++serial, rule, blackCatOneTwoHelper, pos, second, Now.AddSeconds(10.7d)));
        blackCatOneTwoPattern = 0;
        blackCatOneTwoHelper = null;
    }

    private void TryInitBlackCatCrossing()
    {
        if (blackCatCrossHelper == null || blackCatCrossPattern == 0) return;
        var pos = blackCatCrossHelper.Actor.Position with { Y = 0 };
        var rule = BlackCatRule("BlackCatCrossing");
        var isCardinals = blackCatCrossPattern == 1;
        AddSet(isCardinals ? BlackCatCardinals : BlackCatIntercardinals, 9d);
        AddSet(isCardinals ? BlackCatIntercardinals : BlackCatCardinals, 11d);
        blackCatCrossPattern = 0;
        blackCatCrossHelper = null;

        void AddSet(float[] angles, double delay)
        {
            var act = Now.AddSeconds(delay);
            for (var i = 0; i < 4; ++i)
                blackCatCrossing.Add(new(++serial, rule, blackCatCrossHelper!, pos, angles[i], act));
        }
    }

    private bool FinishBlackCatNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsBlackCatNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "ElevateAndEviscerate" when spell.ActionId == 37655:
                blackCatTetherSource = blackCatTetherTarget = null;
                break;
            case "ElevateAndEviscerateImpact" when spell.ActionId == 37655:
                if (BlackCatInBounds(blackCatElevateCache))
                {
                    var cellCenter = BlackCatNormalArena.CellCenter(BlackCatNormalArena.CellIndex(blackCatElevateCache));
                    blackCatImpactAoe = new(++serial, rule, actor, cellCenter, 0,
                        Now.AddSeconds(Total(spell) + 0.3f - actor.Elapsed + 3.6d))
                    {
                        ShapeOverride = BlackCatTileShape,
                    };
                }
                break;
            case "OneTwoPaw":
                if (blackCatOneTwoHelper != null)
                {
                    if (spell.ActionId is 37673 or 38928 or 37674 or 37675)
                        blackCatOneTwoHelper = null;
                }
                else if (blackCatOneTwo.Count != 0 && spell.ActionId is 37642 or 37643 or 37645 or 37646 or 37668 or 37669 or 37671 or 37672)
                {
                    blackCatOneTwoPattern = 0;
                    blackCatOneTwo.RemoveAt(0);
                }
                break;
            case "BlackCatCrossing":
                if (blackCatCrossHelper != null)
                {
                    if (spell.ActionId is 37663 or 37664 or 37665 or 37666)
                        blackCatCrossHelper = null;
                }
                else if (blackCatCrossing.Count != 0 && spell.ActionId is 37649 or 37650 or 37676 or 37677)
                {
                    blackCatCrossing.RemoveAt(0);
                    blackCatCrossPattern = 0;
                }
                break;
            case "Shockwave" when spell.ActionId == 37662:
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                blackCatShockwavePoly = null;
                break;
        }
        return true;
    }

    private void BlackCatEffect(BozjaActor? caster, uint action, ulong target)
    {
        if (!IsBlackCatNormal || !Active) return;
        switch (action)
        {
            case 39250:
                blackCatImpactAoe = null;
                break;
            case 38053:
                if (++blackCatMouserNumCasts == 19)
                    blackCatMouserNumCasts = 0;
                break;
            case 39268 or 39702 or 37681 or 39703:
                if (blackCatPounce.Count != 0)
                    blackCatPounce.RemoveAt(0);
                break;
            case 26708 when Actors.GetValueOrDefault(target) is { } baitTarget && (caster ?? Primary) is { } source:
                blackCatOvershadow.Add(new(++serial, BlackCatRule("Overshadow"), source, default, 0, Now.AddSeconds(5.3d))
                {
                    Target = baitTarget,
                    ShapeOverride = BlackCatOvershadowShape,
                });
                break;
            case 37658 when blackCatOvershadow.Count != 0:
                if (blackCatOvershadow.Count == 1 && blackCatOvershadow[0].Target!.Actor.Id != target
                    && Actors.GetValueOrDefault(target) is { } updatedTarget)
                    blackCatOvershadow[0].Target = updatedTarget;
                var idx = blackCatOvershadow.FindIndex(b => b.Target!.Actor.Id == target);
                if (idx >= 0) blackCatOvershadow.RemoveAt(idx);
                break;
        }
    }

    private void UpdateBlackCatNormal()
    {
        if (!IsBlackCatNormal) return;
        blackCatOvershadow.RemoveAll(b => b.Target!.Actor.Dead);
        if (blackCatTetherSource != null && blackCatTetherTarget != null)
        {
            var from = blackCatTetherTarget.Actor.Position with { Y = 0 };
            var origin = blackCatTetherSource.Actor.Position with { Y = 0 };
            if (DistanceSquared(from, origin) > 0)
            {
                var dx = from.X - origin.X;
                var dz = from.Z - origin.Z;
                var inv = 10f / MathF.Sqrt(dx * dx + dz * dz);
                blackCatElevateCache = from + new Vector3(dx * inv, 0, dz * inv);
            }
            if (blackCatElevatePolyDirty)
            {
                blackCatElevatePolyDirty = false;
                if (blackCatCustomArena)
                    blackCatElevatePoly = blackCatInsetPoly;
            }
        }
        if (blackCatImpactAoe != null && blackCatTetherTarget is { Actor.Dead: true })
            blackCatImpactAoe = null;
    }

    private bool BlackCatInBounds(Vector3 pos)
        => blackCatCustomArena
            ? blackCatPoly.Contains(pos.X - Center.X, pos.Z - Center.Z)
            : Arena.Contains(pos, 0);

    private IEnumerable<BozjaAoe> BlackCatVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsBlackCatNormal) yield break;
        switch (rule.Component)
        {
            case "ElevateAndEviscerateHint" when blackCatTetherTarget != null && ReferenceEquals(viewer, blackCatTetherTarget):
                for (var i = 0; i < 16; ++i)
                    if ((blackCatDamagedMask & (1u << i)) != 0)
                        yield return new(new(-1, rule, Primary!, BlackCatNormalArena.CellCenter(i), 0, default)
                        {
                            ShapeOverride = BlackCatTileShape,
                        }, false, false, false, FutureColor: true);
                break;
            case "ElevateAndEviscerateImpact":
                if (blackCatTetherTarget != null && !ReferenceEquals(viewer, blackCatTetherTarget) && BlackCatInBounds(blackCatElevateCache))
                    yield return new(new(-1, rule, blackCatTetherSource!, BlackCatNormalArena.CellCenter(BlackCatNormalArena.CellIndex(blackCatElevateCache)),
                        0, blackCatElevateActivation.AddSeconds(3.6d))
                    {
                        ShapeOverride = BlackCatTileShape,
                    }, false, true);
                if (blackCatImpactAoe != null)
                    yield return new(blackCatImpactAoe, false, true);
                break;
            case "Mouser":
                var mouserCount = blackCatMouser.Count;
                if (mouserCount == 0) yield break;
                var countDanger = blackCatMouserNumCasts > 2 ? 2 : 3;
                var max = Math.Min(countDanger + 4, mouserCount);
                if (mouserCount > countDanger)
                    for (var i = 0; i < countDanger; ++i)
                        blackCatMouser[i] = (blackCatMouser[i].Cast, true);
                for (var i = 0; i < max; ++i)
                    yield return new(blackCatMouser[i].Cast, blackCatMouser[i].Danger, true);
                break;
            case "OneTwoPaw":
                var otCount = blackCatOneTwo.Count;
                for (var i = 0; i < otCount; ++i)
                    yield return new(blackCatOneTwo[i], i == 0 && otCount == 2, i == 0);
                break;
            case "BlackCatCrossing":
                var crossCount = Math.Min(4, blackCatCrossing.Count);
                for (var i = 0; i < crossCount; ++i)
                    yield return new(blackCatCrossing[i], false, true);
                break;
            case "PredaceousPounce":
                var pounceCount = blackCatPounce.Count;
                if (pounceCount >= 3)
                    for (var i = 0; i < 2; ++i)
                        blackCatPounce[i] = (blackCatPounce[i].Cast, true);
                for (var i = 0; i < pounceCount; ++i)
                    yield return new(blackCatPounce[i].Cast, blackCatPounce[i].Danger, true);
                break;
        }
    }

    internal IEnumerable<BozjaAoe> BlackCatOvershadowViews(BozjaRule rule)
    {
        if (!IsBlackCatNormal || !Active || rule.Component != "Overshadow") yield break;
        foreach (var bait in blackCatOvershadow)
        {
            var origin = bait.Source.Actor.Position with { Y = 0 };
            var targetPos = bait.Target!.Actor.Position with { Y = 0 };
            yield return new(bait with
            {
                Origin = origin,
                Rotation = MathF.Atan2(targetPos.X - origin.X, targetPos.Z - origin.Z),
            }, false, true);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> BlackCatMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBlackCatNormal || !Active) yield break;
        if (rule.Component == "ElevateAndEviscerate" && blackCatTetherSource != null && ReferenceEquals(viewer, blackCatTetherTarget))
        {
            var from = viewer.Actor.Position with { Y = 0 };
            var origin = blackCatTetherSource.Actor.Position with { Y = 0 };
            if (DistanceSquared(from, origin) > 0)
            {
                var dx = from.X - origin.X;
                var dz = from.Z - origin.Z;
                var inv = 10f / MathF.Sqrt(dx * dx + dz * dz);
                yield return (from, from + new Vector3(dx * inv, 0, dz * inv));
            }
        }
        else if (rule.Component == "Shockwave")
        {
            foreach (var cast in Casts.Where(c => c.Rule == rule))
            {
                var from = viewer.Actor.Position with { Y = 0 };
                var dx = from.X - cast.Origin.X;
                var dz = from.Z - cast.Origin.Z;
                var lenSq = dx * dx + dz * dz;
                if (lenSq <= 0) continue;
                var inv = 1f / MathF.Sqrt(lenSq);
                var dirX = dx * inv;
                var dirZ = dz * inv;
                var ray = blackCatCustomArena
                    ? blackCatPoly.Raycast(from.X - Center.X, from.Z - Center.Z, dirX, dirZ)
                    : SquareRay(from.X - Center.X, from.Z - Center.Z, dirX, dirZ, 20f, 20f);
                var dist = MathF.Min(18f, ray + 0.001f);
                yield return (from, from + new Vector3(dist * dirX, 0, dist * dirZ));
            }
        }
    }

    private static float SquareRay(float ox, float oz, float dx, float dz, float halfW, float halfH)
    {
        var invX = 1f / dx;
        var invZ = 1f / dz;
        var tx1 = (-halfW - ox) * invX;
        var tx2 = (halfW - ox) * invX;
        var tz1 = (-halfH - oz) * invZ;
        var tz2 = (halfH - oz) * invZ;
        static float Min(float a, float b) => a < b ? a : b;
        static float Max(float a, float b) => a > b ? a : b;
        var tmin = Max(Max(-float.Epsilon, Min(tx1, tx2)), Min(tz1, tz2));
        var tmax = Min(Max(tx1, tx2), Max(tz1, tz2));
        return tmax < 0f || tmin > tmax ? float.MaxValue : tmax;
    }

    private IEnumerable<BozjaHint> BlackCatHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBlackCatNormal) yield break;
        if (rule.Component == "ElevateAndEviscerate")
        {
            var movements = BlackCatMovements(viewer, rule).ToArray();
            if (movements.Length != 0 && BlackCatDestinationUnsafe(viewer, movements[0].To))
                yield return new("About to be knocked into danger!");
        }
        else if (rule.Component == "Shockwave")
        {
            var kb = Casts.FirstOrDefault(c => c.Rule == rule);
            if (kb != null && !WindImmune(viewer, kb.Activation))
            {
                var movements = BlackCatMovements(viewer, rule).ToArray();
                if (movements.Length != 0 && !BlackCatInBounds(movements[0].To))
                    yield return new("About to be knocked into danger!");
            }
        }
        else if (rule.Component == "ElevateAndEviscerateImpact")
        {
            foreach (var aoe in BlackCatVisible(viewer, rule))
                if (aoe.Risky && aoe.Cast.Contains(viewer.Actor.Position))
                {
                    yield return new("GTFO from impact!");
                    break;
                }
        }
        else if (rule.Component == "Overshadow" && blackCatOvershadow.Count != 0)
        {
            var isTarget = blackCatOvershadow.Any(b => ReferenceEquals(b.Target, viewer));
            var inStack = false;
            foreach (var bait in blackCatOvershadow)
            {
                var origin = bait.Source.Actor.Position with { Y = 0 };
                var targetPos = bait.Target!.Actor.Position with { Y = 0 };
                var rot = MathF.Atan2(targetPos.X - origin.X, targetPos.Z - origin.Z);
                if (!ReferenceEquals(bait.Target, viewer) && DungeonSourceGeometry.Contains(BlackCatOvershadowShape, origin, rot, viewer.Actor.Position))
                {
                    inStack = true;
                    break;
                }
            }
            if (!isTarget)
                yield return new("Stack!", !inStack);
            else
                yield return new("Stack!", false);
        }
    }

    private bool BlackCatDestinationUnsafe(BozjaActor viewer, Vector3 pos)
    {
        foreach (var hint in BlackCatVisible(viewer, BlackCatRule("ElevateAndEviscerateHint")))
            if (hint.Cast.Contains(pos))
                return true;
        foreach (var impact in BlackCatVisible(viewer, BlackCatRule("ElevateAndEviscerateImpact")))
            if (impact.Cast.Contains(pos))
                return true;
        return !BlackCatInBounds(pos);
    }

    private IEnumerable<string> BlackCatGlobalHints(BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<BozjaZone> BlackCatNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBlackCatNormal) yield break;
        switch (rule.Component)
        {
            case "ElevateAndEviscerate" when blackCatTetherSource != null && ReferenceEquals(viewer, blackCatTetherTarget):
                var origins = new List<Vector3>();
                foreach (var aoe in BlackCatVisible(viewer, BlackCatRule("ElevateAndEviscerateHint")))
                    origins.Add(aoe.Cast.Origin);
                foreach (var aoe in BlackCatVisible(viewer, BlackCatRule("ElevateAndEviscerateImpact")))
                    origins.Add(aoe.Cast.Origin);
                yield return new("blackcat/elevate", rule.Component, blackCatElevateActivation,
                    new BlackCatKnockbackTemplate(Center, blackCatTetherSource.Actor.Position with { Y = 0 },
                        10f, blackCatElevatePoly, BlackCatKnockbackMode.Squares, [.. origins], 5f),
                    Center, 0);
                break;
            case "Shockwave":
                var kb = Casts.FirstOrDefault(c => c.Rule == rule);
                if (kb != null && !WindImmune(viewer, kb.Activation))
                {
                    if (blackCatShockwavePoly == null)
                        blackCatShockwavePoly = blackCatCustomArena ? blackCatInsetPoly : ClipperPolygon.Empty;
                    yield return new("blackcat/shockwave", rule.Component, kb.Activation,
                        new BlackCatKnockbackTemplate(Center, kb.Origin, 18f, blackCatShockwavePoly,
                            BlackCatKnockbackMode.Intersection, [], 0f),
                        Center, 0);
                }
                break;
            case "ElevateAndEviscerateImpact" or "Mouser" or "OneTwoPaw" or "BlackCatCrossing" or "PredaceousPounce":
                foreach (var aoe in BlackCatVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"blackcat/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "Overshadow" when blackCatOvershadow.Count != 0:
                var isTarget = blackCatOvershadow.Any(b => ReferenceEquals(b.Target, viewer));
                if (!isTarget)
                {
                    var bait = blackCatOvershadow[0];
                    var origin = bait.Source.Actor.Position with { Y = 0 };
                    var targetPos = bait.Target!.Actor.Position with { Y = 0 };
                    var rot = MathF.Atan2(targetPos.X - origin.X, targetPos.Z - origin.Z);
                    yield return new($"blackcat/overshadow/join/{bait.Generation}", rule.Component, bait.Activation,
                        new MerchantSwordInvertedTemplate(BlackCatOvershadowShape, origin, rot), default, 0);
                }
                else
                {
                    var act = blackCatOvershadow[0].Activation;
                    var party = Members().Where(m => !ReferenceEquals(m, viewer)
                        && !blackCatOvershadow.Any(b => ReferenceEquals(b.Target, m))).ToArray();
                    if (party.Length != 0)
                        yield return new("blackcat/overshadow/own", rule.Component, act, null, default, 0,
                            Join: party.Select(p => p.Actor.Position).ToArray(), JoinRadius: 2f, ExclusiveJoin: false);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> BlackCatDamage(BozjaRule rule)
    {
        if (!IsBlackCatNormal) yield break;
        if (rule.Component == "Overshadow" && blackCatOvershadow.Count != 0)
            yield return new(ulong.MaxValue, blackCatOvershadow[0].Activation, "Raidwide");
    }
}
