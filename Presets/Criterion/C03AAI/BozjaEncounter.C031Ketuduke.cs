using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // SpringCrystalsRectMove / SpringCrystalsRectStay
    private readonly List<Vector3> ketudukeMoveSafeCenters = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> ketudukeMoveRectAoes = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> ketudukeStayRectAoes = [];
    private readonly HashSet<ulong> ketudukeSeenRectCrystals = [];

    // SpringCrystalsSphere
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen, bool Bubble)> ketudukeSphereAoes = [];
    private bool ketudukeSphereActive;

    // FlukeGale
    private enum KetudukeGaleDebuff { None, BubbleWeave, FoamyFetters }
    private enum KetudukeGaleResolve { None, Stack, Spread }
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> ketudukeFlukeGales = [];
    private readonly KetudukeGaleDebuff[] ketudukeGaleDebuffs = new KetudukeGaleDebuff[64];
    private KetudukeGaleResolve ketudukeGaleResolve;

    // HydrofallHydrobullet
    private sealed class KetudukeHydroMech
    {
        internal bool Spread;
        internal ulong Targets;
        internal DateTime Activation;
    }
    private int ketudukeActiveHydro = -1;
    private readonly List<KetudukeHydroMech> ketudukeHydroMechs = [];
    private readonly List<(BozjaActor Actor, DateTime Activation)> ketudukeHydroSpreads = [];
    private readonly List<(BozjaActor Actor, DateTime Activation)> ketudukeHydroStacks = [];

    // BlowingBubbles
    private readonly List<BozjaActor> ketudukeExaBubbles = [];

    // StrewnBubbles
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> ketudukeStrewnAoes = [];
    private readonly HashSet<ulong> ketudukeSeenStrewers = [];

    // RecedingEncroachingTwintides
    private readonly List<(bool OutFirst, Vector3 Origin, DateTime Activation, long Gen)> ketudukeTwintides = [];

    // Roar
    private bool ketudukeRoarActive;
    private ulong ketudukePlayerBubbles;
    private readonly List<(BozjaActor Actor, bool Bubble)> ketudukeSnakes = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, long Gen)> ketudukeSnakeBaits = [];
    private bool ketudukeHighlightSnakes;

    // AngrySeas
    private (Vector3 Origin, float Rotation, DateTime Activation, long Gen)? ketudukeAngrySeasAoe;
    private readonly List<(float Dir, DateTime Activation, long Gen)> ketudukeAngrySeasKbs = [];

    // FlukeTyphoonBurst
    private readonly List<(Vector3 Pos, DateTime Activation, long Gen)> ketudukeTyphoonTowers = [];

    internal int KetudukeGalesCount => ketudukeFlukeGales.Count;
    internal int KetudukeActiveHydro => ketudukeActiveHydro;
    internal int KetudukeHydroMechCount => ketudukeHydroMechs.Count;

    private static readonly GeometryTemplate KetudukeCrystalRectShape = new RectangleTemplate(10f, 76f);
    private static readonly GeometryTemplate KetudukeCrystalSphereShape = new CircleTemplate(8f);
    private static readonly GeometryTemplate KetudukeFlukeGaleShape = RayRectangleTemplate.Symmetric(20f, 20f);
    private static readonly GeometryTemplate KetudukeSafeSquareShape = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate KetudukeBubbleShape = new CircleTemplate(5f);
    private static readonly GeometryTemplate KetudukeStrewerShape = RayRectangleTemplate.Symmetric(10f, 20f);
    private static readonly CircleTemplate KetudukeTwinOutShape = new(14f);
    private static readonly DonutTemplate KetudukeTwinInShape = new(8f, 60f);
    private static readonly FanTemplate KetudukeSnakeBaitShape = new(60f, 180f * MathConstants.DegToRad);
    private static readonly FanTemplate KetudukeSnakeBaitOwnShape = new(100f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate KetudukeAngrySeasShape = RayRectangleTemplate.Symmetric(10f, 46f);
    private static readonly FanTemplate KetudukeAngryKbShape = new(30f, 180f * MathConstants.DegToRad);

    private void ResetC031KetudukeState()
    {
        ketudukeMoveSafeCenters.Clear();
        ketudukeMoveRectAoes.Clear();
        ketudukeStayRectAoes.Clear();
        ketudukeSeenRectCrystals.Clear();
        ketudukeSphereAoes.Clear();
        ketudukeSphereActive = false;
        ketudukeFlukeGales.Clear();
        Array.Clear(ketudukeGaleDebuffs);
        ketudukeGaleResolve = KetudukeGaleResolve.None;
        ketudukeActiveHydro = -1;
        ketudukeHydroMechs.Clear();
        ketudukeHydroSpreads.Clear();
        ketudukeHydroStacks.Clear();
        ketudukeExaBubbles.Clear();
        ketudukeStrewnAoes.Clear();
        ketudukeSeenStrewers.Clear();
        ketudukeTwintides.Clear();
        ketudukeRoarActive = false;
        ketudukePlayerBubbles = 0;
        ketudukeSnakes.Clear();
        ketudukeSnakeBaits.Clear();
        ketudukeHighlightSnakes = false;
        ketudukeAngrySeasAoe = null;
        ketudukeAngrySeasKbs.Clear();
        ketudukeTyphoonTowers.Clear();
    }

    private static void InitKetudukeSafeCenters(List<Vector3> list, Vector3 center)
    {
        list.Clear();
        for (var z = -15; z <= 15; z += 10)
            for (var x = -15; x <= 15; x += 10)
                list.Add(new(center.X + x, 0f, center.Z + z));
    }

    private void OnEnterC031KetudukeRule(string component)
    {
        switch (component)
        {
            case "SpringCrystalsRectMove":
                InitKetudukeSafeCenters(ketudukeMoveSafeCenters, Center);
                ketudukeMoveRectAoes.Clear();
                ketudukeSeenRectCrystals.Clear();
                break;
            case "SpringCrystalsRectStay":
                ketudukeStayRectAoes.Clear();
                ketudukeSeenRectCrystals.Clear();
                break;
            case "SpringCrystalsSphere":
                ketudukeSphereAoes.Clear();
                ketudukeSphereActive = false;
                break;
            case "FlukeGale":
                ketudukeFlukeGales.Clear();
                Array.Clear(ketudukeGaleDebuffs);
                ketudukeGaleResolve = KetudukeGaleResolve.None;
                break;
            case "HydrofallHydrobullet":
                ketudukeActiveHydro = -1;
                ketudukeHydroMechs.Clear();
                ketudukeHydroSpreads.Clear();
                ketudukeHydroStacks.Clear();
                break;
            case "BlowingBubbles":
                ketudukeExaBubbles.Clear();
                break;
            case "StrewnBubbles":
                ketudukeStrewnAoes.Clear();
                break;
            case "RecedingEncroachingTwintides":
                ketudukeTwintides.Clear();
                break;
            case "Roar":
                ketudukeRoarActive = false;
                ketudukePlayerBubbles = 0;
                ketudukeSnakes.Clear();
                ketudukeSnakeBaits.Clear();
                ketudukeHighlightSnakes = false;
                break;
            case "AngrySeasAOE":
                ketudukeAngrySeasAoe = null;
                break;
            case "AngrySeasKnockback":
                ketudukeAngrySeasKbs.Clear();
                break;
            case "FlukeTyphoonBurst":
                ketudukeTyphoonTowers.Clear();
                break;
        }
    }

    private void OnExitC031KetudukeRule(string component) => OnEnterC031KetudukeRule(component);

    internal void ActivateC031KetudukeHydro(int index)
    {
        if (ketudukeActiveHydro == index)
            return;
        ketudukeActiveHydro = index;
        ketudukeHydroSpreads.Clear();
        ketudukeHydroStacks.Clear();
        if (index >= 0 && index < ketudukeHydroMechs.Count)
        {
            var m = ketudukeHydroMechs[index];
            var targets = Party.Where(p => p.Slot is >= 0 and < 64 && (m.Targets & (1UL << p.Slot)) != 0)
                .OrderBy(p => p.Slot)
                .Select(p => Actors.GetValueOrDefault(p.EntityId))
                .Where(a => a != null);
            foreach (var target in targets)
                if (m.Spread) ketudukeHydroSpreads.Add((target!, m.Activation));
                else ketudukeHydroStacks.Add((target!, m.Activation));
        }
    }

    internal void ActivateC031KetudukeRoarBaits()
    {
        ketudukeRoarActive = true;
        UpdateC031Ketuduke();
    }

    private void C031KetudukeCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        var oid = actor.Actor.Oid;
        if (oid is 0x409Eu or 0x40A5u)
        {
            if (ketudukeSeenRectCrystals.Add(actor.Actor.Id))
            {
                if ((singleRule == null || singleRule.Component == "SpringCrystalsRectMove") && C03AaiHas("SpringCrystalsRectMove"))
                {
                    var pos = actor.Actor.Position with { Y = 0 };
                    pos.X += pos.X < Center.X ? 20f : -20f;
                    pos.Z += pos.Z < Center.Z ? 20f : -20f;
                    ketudukeMoveRectAoes.Add((pos, actor.Actor.Rotation, Now.AddSeconds(40.3d), ++serial));
                    ketudukeMoveSafeCenters.RemoveAll(c => DungeonSourceGeometry.Contains(KetudukeCrystalRectShape, pos, actor.Actor.Rotation, c));
                }
                if ((singleRule == null || singleRule.Component == "SpringCrystalsRectStay") && C03AaiHas("SpringCrystalsRectStay"))
                {
                    var pos = actor.Actor.Position with { Y = 0 };
                    ketudukeStayRectAoes.Add((pos, actor.Actor.Rotation, Now.AddSeconds(24.2d), ++serial));
                }
            }
        }
        else if (oid is 0x409Du or 0x40A4u && (singleRule == null || singleRule.Component == "SpringCrystalsSphere") && C03AaiHas("SpringCrystalsSphere"))
        {
            var qPos = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position) with { Y = 0 };
            if (!ketudukeSphereAoes.Any(a => DistanceSquared(a.Origin, qPos) <= 1f))
                ketudukeSphereAoes.Add((qPos, Now.AddSeconds(23.9d), ++serial, false));
        }
        else if (oid is 0x40A0u or 0x40A7u && (singleRule == null || singleRule.Component == "BlowingBubbles") && C03AaiHas("BlowingBubbles"))
        {
            if (!ketudukeExaBubbles.Contains(actor))
                ketudukeExaBubbles.Add(actor);
        }
        else if (oid == 0x1EB936u && (singleRule == null || singleRule.Component == "StrewnBubbles") && C03AaiHas("StrewnBubbles"))
        {
            if (ketudukeSeenStrewers.Add(actor.Actor.Id))
                ketudukeStrewnAoes.Add((actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, Now.AddSeconds(10.7d), ++serial));
        }
        else if (oid is 0x40A1u or 0x40A8u && (singleRule == null || singleRule.Component == "Roar") && C03AaiHas("Roar"))
        {
            if (!ketudukeSnakes.Any(s => ReferenceEquals(s.Actor, actor)))
                ketudukeSnakes.Add((actor, false));
        }
    }

    private void C031KetudukeStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (!gain)
            return;
        if ((singleRule == null || singleRule.Component == "FlukeGale") && C03AaiHas("FlukeGale"))
        {
            var debuff = status.Id switch
            {
                3743u => KetudukeGaleDebuff.BubbleWeave,
                3788u => KetudukeGaleDebuff.FoamyFetters,
                _ => KetudukeGaleDebuff.None,
            };
            if (debuff != KetudukeGaleDebuff.None && ViewerSlot(actor) is >= 0 and < 64 and var slot)
                ketudukeGaleDebuffs[slot] = debuff;
        }
        if ((singleRule == null || singleRule.Component == "HydrofallHydrobullet") && C03AaiHas("HydrofallHydrobullet")
            && status.Id is 3747u or 3748u && ketudukeHydroMechs.Count > 0)
        {
            var m = ketudukeHydroMechs[^1];
            if (m.Spread == (status.Id == 3748u) && ViewerSlot(actor) is >= 0 and < 64 and var slot)
            {
                m.Targets |= 1UL << slot;
                m.Activation = status.ExpiresAt;
                if (ketudukeActiveHydro == ketudukeHydroMechs.Count - 1)
                {
                    if (m.Spread)
                        ketudukeHydroSpreads.Add((actor, status.ExpiresAt));
                    else
                        ketudukeHydroStacks.Add((actor, status.ExpiresAt));
                }
            }
        }
        if ((singleRule == null || singleRule.Component == "Roar") && C03AaiHas("Roar"))
        {
            if (status.Id == 3745u)
            {
                var idx = ketudukeSnakes.FindIndex(s => ReferenceEquals(s.Actor, actor));
                if (idx >= 0)
                {
                    ketudukeSnakes[idx] = (actor, true);
                    ketudukeHighlightSnakes = true;
                }
            }
            else if (status.Id == 3743u && ViewerSlot(actor) is >= 0 and < 64 and var slot)
            {
                ketudukePlayerBubbles |= 1UL << slot;
                ketudukeHighlightSnakes = true;
            }
        }
        if ((singleRule == null || singleRule.Component == "SpringCrystalsSphere") && C03AaiHas("SpringCrystalsSphere")
            && status.Id == 3745u && actor.Actor.Oid is 0x409Du or 0x40A4u)
        {
            ketudukeSphereActive = true;
            var idx = ketudukeSphereAoes.FindIndex(a => !a.Bubble && DistanceSquared(a.Origin, actor.Actor.Position) <= 1f);
            if (idx >= 0)
            {
                var cur = ketudukeSphereAoes[idx];
                cur.Origin.X += cur.Origin.X < Center.X ? 20f : -20f;
                cur.Bubble = true;
                ketudukeSphereAoes[idx] = cur;
            }
        }
    }

    private void C031KetudukeMapEffect(byte index, uint state)
    {
        if (C03AaiHas("FlukeTyphoonBurst") && state == 0x00020001u)
        {
            Vector3 offset = index switch
            {
                0 => new(-10f, 0f, -15f),
                1 => new(-14f, 0f, 0f),
                2 => new(-10f, 0f, 15f),
                3 => new(10f, 0f, -15f),
                4 => new(14f, 0f, 0f),
                5 => new(10f, 0f, 15f),
                _ => default,
            };
            if (offset != default)
                ketudukeTyphoonTowers.Add((Center + offset, default, ++serial));
        }
    }

    private bool StartC031Ketuduke(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (C03AaiCanonical(rule.Component))
        {
            case "FlukeGale":
                if (aid is 35506u or 35507u)
                {
                    ketudukeFlukeGales.Add((cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor), ++serial));
                    ketudukeFlukeGales.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                else if (aid == 35508u) ketudukeGaleResolve = KetudukeGaleResolve.Stack;
                else if (aid == 35512u) ketudukeGaleResolve = KetudukeGaleResolve.Spread;
                return true;
            case "HydrofallHydrobullet":
                if (aid == 35508u) ketudukeHydroMechs.Add(new() { Spread = false });
                else if (aid == 35512u) ketudukeHydroMechs.Add(new() { Spread = true });
                return true;
            case "RecedingEncroachingTwintides":
                if (aid is 35532u or 35559u)
                {
                    ketudukeTwintides.Add((true, cast.Location with { Y = 0 }, Activation(actor), ++serial));
                    ketudukeTwintides.Add((false, cast.Location with { Y = 0 }, Activation(actor, 3.1f), ++serial));
                }
                else if (aid is 35534u or 35561u)
                {
                    ketudukeTwintides.Add((false, cast.Location with { Y = 0 }, Activation(actor), ++serial));
                    ketudukeTwintides.Add((true, cast.Location with { Y = 0 }, Activation(actor, 3.1f), ++serial));
                }
                return true;
            case "AngrySeasAOE":
                if (aid is 35521u or 35553u)
                    ketudukeAngrySeasAoe = (cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor), ++serial);
                return true;
            case "AngrySeasKnockback":
                if (aid is 35521u or 35553u)
                {
                    ketudukeAngrySeasKbs.Clear();
                    var act = Activation(actor);
                    ketudukeAngrySeasKbs.Add((90f * MathConstants.DegToRad, act, ++serial));
                    ketudukeAngrySeasKbs.Add((-90f * MathConstants.DegToRad, act, ++serial));
                }
                return true;
        }
        return false;
    }

    private bool FinishC031Ketuduke(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (C03AaiCanonical(rule.Component))
        {
            case "FlukeGale":
                if (aid is 35506u or 35507u)
                {
                    c03AaiCounts["FlukeGale"] = C03AaiCount("FlukeGale") + 1;
                    ketudukeFlukeGales.RemoveAll(g => DistanceSquared(g.Origin, actor.Actor.Position) <= 1f);
                }
                return true;
            case "AngrySeasKnockback":
                if (aid is 35521u or 35553u)
                {
                    c03AaiCounts["AngrySeasKnockback"] = C03AaiCount("AngrySeasKnockback") + 1;
                    ketudukeAngrySeasKbs.Clear();
                }
                return true;
        }
        return false;
    }

    private void C031KetudukeEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C03AaiHas("TidalRoar") && action is 35541u or 35565u)
            c03AaiCounts["TidalRoar"] = C03AaiCount("TidalRoar") + 1;

        if (C03AaiHas("BubbleNet1") && action is 35502u or 35549u)
            c03AaiCounts["BubbleNet1"] = C03AaiCount("BubbleNet1") + 1;

        if (C03AaiHas("BubbleNet2") && action is 35526u or 35556u)
            c03AaiCounts["BubbleNet2"] = C03AaiCount("BubbleNet2") + 1;

        if (action is 35500u or 35548u)
        {
            if (C03AaiHas("SpringCrystalsRectMove"))
            {
                ketudukeMoveRectAoes.Clear();
                c03AaiCounts["SpringCrystalsRectMove"] = C03AaiCount("SpringCrystalsRectMove") + 1;
            }
            if (C03AaiHas("SpringCrystalsRectStay"))
            {
                ketudukeStayRectAoes.Clear();
                c03AaiCounts["SpringCrystalsRectStay"] = C03AaiCount("SpringCrystalsRectStay") + 1;
            }
        }

        if (C03AaiHas("SpringCrystalsSphere") && action is 35499u or 35547u)
        {
            ketudukeSphereAoes.Clear();
            c03AaiCounts["SpringCrystalsSphere"] = C03AaiCount("SpringCrystalsSphere") + 1;
        }

        if (C03AaiHas("HydrofallHydrobullet"))
        {
            if (action == 35509u) ketudukeHydroMechs.Add(new() { Spread = false });
            else if (action == 35949u) ketudukeHydroMechs.Add(new() { Spread = true });
            else if (action is 35511u or 35550u && ketudukeActiveHydro >= 0 && ketudukeActiveHydro < ketudukeHydroMechs.Count && !ketudukeHydroMechs[ketudukeActiveHydro].Spread)
                ActivateC031KetudukeHydro(ketudukeActiveHydro + 1);
            else if (action is 35514u or 35551u && ketudukeActiveHydro >= 0 && ketudukeActiveHydro < ketudukeHydroMechs.Count && ketudukeHydroMechs[ketudukeActiveHydro].Spread)
                ActivateC031KetudukeHydro(ketudukeActiveHydro + 1);
        }

        if (C03AaiHas("StrewnBubbles") && action is 35516u or 35552u)
        {
            ketudukeStrewnAoes.RemoveAll(a => DistanceSquared(a.Origin, caster.Actor.Position) <= 1f);
            c03AaiCounts["StrewnBubbles"] = C03AaiCount("StrewnBubbles") + 1;
        }

        if (C03AaiHas("RecedingEncroachingTwintides") && action is 35532u or 35533u or 35534u or 35535u or 35559u or 35560u or 35561u or 35562u)
        {
            if (ketudukeTwintides.Count > 0)
                ketudukeTwintides.RemoveAt(0);
            c03AaiCounts["RecedingEncroachingTwintides"] = C03AaiCount("RecedingEncroachingTwintides") + 1;
        }

        if (C03AaiHas("Roar") && action is 35529u or 35531u or 35557u or 35558u)
        {
            c03AaiCounts["Roar"] = C03AaiCount("Roar") + 1;
            ketudukeSnakes.Clear();
            ketudukeSnakeBaits.Clear();
        }

        if (C03AaiHas("FlukeTyphoon") && action == 35504u)
            c03AaiCounts["FlukeTyphoon"] = C03AaiCount("FlukeTyphoon") + 1;

        if (C03AaiHas("FlukeTyphoonBurst") && action is 35522u or 35554u or 35523u or 35555u)
        {
            ketudukeTyphoonTowers.Clear();
            c03AaiCounts["FlukeTyphoonBurst"] = C03AaiCount("FlukeTyphoonBurst") + 1;
        }
    }

    private void UpdateC031Ketuduke()
    {
        ketudukeSnakeBaits.Clear();
        if (!ketudukeRoarActive || !C03AaiHas("Roar"))
            return;
        var party = C03AaiLivingParty().ToArray();
        if (party.Length == 0)
            return;
        foreach (var s in ketudukeSnakes)
        {
            var closest = party.MinBy(p => DistanceSquared(p.Actor.Position, s.Actor.Actor.Position));
            if (closest != null)
                ketudukeSnakeBaits.Add((s.Actor, closest, s.Actor.BirthOrder));
        }
    }

    internal IEnumerable<(Vector3 Origin, float Width)> C031KetudukeFlukeSafeZones(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiKetuduke || !Active || rule.Component != "FlukeGale")
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64 || ketudukeGaleResolve == KetudukeGaleResolve.None
            || ketudukeGaleDebuffs[slot] == KetudukeGaleDebuff.None
            || ketudukeFlukeGales.Count < 4
            || ketudukeMoveSafeCenters.Count == 0)
            yield break;
        var wantedOrder = ketudukeGaleDebuffs[slot] == KetudukeGaleDebuff.FoamyFetters
            && ketudukeGaleResolve == KetudukeGaleResolve.Spread ? 2 : 0;
        foreach (var c in ketudukeMoveSafeCenters)
        {
            var order = ketudukeFlukeGales.FindIndex(g => DungeonSourceGeometry.Contains(KetudukeFlukeGaleShape, g.Origin, g.Rotation, c));
            if (order == wantedOrder || order == wantedOrder + 1)
                yield return (c, 10f);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Rotation, bool Safe)> C031KetudukeKnockbacks(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiKetuduke || !Active)
            yield break;
        var slot = ViewerSlot(viewer);
        if (rule.Component == "FlukeGale")
        {
            if (slot is >= 0 and < 64 && ketudukeGaleDebuffs[slot] == KetudukeGaleDebuff.FoamyFetters)
                yield break;
            var from = viewer.Actor.Position with { Y = 0 };
            foreach (var g in ketudukeFlukeGales)
            {
                if (WindImmune(viewer, g.Activation) || !DungeonSourceGeometry.Contains(KetudukeFlukeGaleShape, g.Origin, g.Rotation, from))
                    continue;
                var (sin, cos) = MathF.SinCos(g.Rotation);
                var to = new Vector3(from.X + 20f * sin, 0f, from.Z + 20f * cos);
                yield return (from, to, viewer.Actor.Rotation, Arena.Contains(to, 0f));
                from = to;
            }
        }
        else if (rule.Component == "AngrySeasKnockback")
        {
            var from = viewer.Actor.Position with { Y = 0 };
            foreach (var (dir, act, _) in ketudukeAngrySeasKbs)
            {
                if (WindImmune(viewer, act) || !DungeonSourceGeometry.Contains(KetudukeAngryKbShape, Center, dir, from))
                    continue;
                var (sin, cos) = MathF.SinCos(dir);
                var to = new Vector3(from.X + 12f * sin, 0f, from.Z + 12f * cos);
                yield return (from, to, viewer.Actor.Rotation, Arena.Contains(to, 0f));
                from = to;
            }
        }
    }

    internal IEnumerable<(BozjaActor Source, BozjaActor Target)> C031KetudukeRoarBaits(BozjaRule rule)
    {
        if (!IsC03AaiKetuduke || !Active || rule.Component != "Roar")
            yield break;
        foreach (var (src, target, _) in ketudukeSnakeBaits)
            yield return (src, target);
    }

    internal IEnumerable<(BozjaActor Actor, bool SafeOutline)> C031KetudukeSnakes(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiKetuduke || !Active || rule.Component != "Roar")
            yield break;
        var slot = ViewerSlot(viewer);
        var playerBubble = slot is >= 0 and < 64 && (ketudukePlayerBubbles & (1UL << slot)) != 0;
        foreach (var (sActor, sBubble) in ketudukeSnakes)
            yield return (sActor, ketudukeHighlightSnakes && sBubble != playerBubble);
    }

    internal IEnumerable<(Vector3 Pos, bool Safe)> C031KetudukeTowers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiKetuduke || !Active || rule.Component != "FlukeTyphoonBurst" || ketudukeTyphoonTowers.Count == 0)
            yield break;
        var party = C03AaiLivingParty().ToArray();
        foreach (var (pos, _, _) in ketudukeTyphoonTowers)
        {
            var count = party.Count(p => DistanceSquared(p.Actor.Position, pos) <= 16f);
            var inside = DistanceSquared(viewer.Actor.Position, pos) <= 16f;
            var safe = count < 1 || inside && count <= 1;
            yield return (pos, safe);
        }
    }

    private IEnumerable<BozjaAoe> C031KetudukeVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "SpringCrystalsRectMove":
                foreach (var a in ketudukeMoveRectAoes)
                    yield return new(new BozjaCast(a.Gen, rule, Primary!, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = KetudukeCrystalRectShape }, false, Risky: false);
                yield break;
            case "SpringCrystalsRectStay":
                foreach (var a in ketudukeStayRectAoes)
                    yield return new(new BozjaCast(a.Gen, rule, Primary!, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = KetudukeCrystalRectShape }, false);
                yield break;
            case "SpringCrystalsSphere" when ketudukeSphereActive:
                foreach (var a in ketudukeSphereAoes)
                    yield return new(new BozjaCast(a.Gen, rule, Primary!, a.Origin, 0f, a.Activation)
                        { ShapeOverride = KetudukeCrystalSphereShape }, false);
                yield break;
            case "BlowingBubbles":
                foreach (var b in ketudukeExaBubbles)
                    yield return new(new BozjaCast(-801100 - b.BirthOrder, rule, b, b.Actor.Position with { Y = 0 }, 0f, default)
                        { ShapeOverride = KetudukeBubbleShape }, false, Risky: false);
                yield break;
            case "StrewnBubbles":
            {
                var max = Math.Min(4, ketudukeStrewnAoes.Count);
                for (var i = 0; i < max; ++i)
                {
                    var a = ketudukeStrewnAoes[i];
                    yield return new(new BozjaCast(a.Gen, rule, Primary!, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = KetudukeStrewerShape }, false);
                }
                yield break;
            }
            case "RecedingEncroachingTwintides":
                if (ketudukeTwintides.Count > 0)
                {
                    var t = ketudukeTwintides[0];
                    yield return new(new BozjaCast(t.Gen, rule, Primary!, t.Origin, 0f, t.Activation)
                        { ShapeOverride = t.OutFirst ? KetudukeTwinOutShape : KetudukeTwinInShape }, false);
                }
                yield break;
            case "AngrySeasAOE" when ketudukeAngrySeasAoe is { } angry:
                yield return new(new BozjaCast(angry.Gen, rule, Primary!, angry.Origin, angry.Rotation, angry.Activation)
                    { ShapeOverride = KetudukeAngrySeasShape }, false);
                yield break;
            case "FlukeTyphoonBurst" when viewer != null:
                foreach (var t in ketudukeTyphoonTowers)
                {
                    var count = C03AaiLivingParty().Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
                    var inside = DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f;
                    if (!inside && count >= 1)
                        yield return new(new BozjaCast(t.Gen, rule, Primary!, t.Pos, 0f, t.Activation)
                            { ShapeOverride = new CircleTemplate(4f) }, false);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> C031KetudukeHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "FlukeGale":
            {
                var moves = C031KetudukeKnockbacks(viewer, rule).ToArray();
                if (moves.Any(m => !m.Safe))
                    yield return new("About to be knocked into danger!");
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 64)
                {
                    var debuff = ketudukeGaleDebuffs[slot];
                    if (debuff != KetudukeGaleDebuff.None)
                        yield return new($"Debuff: {(debuff == KetudukeGaleDebuff.BubbleWeave ? "bubble" : "bind")}", false);
                    if (ketudukeGaleResolve != KetudukeGaleResolve.None && debuff != KetudukeGaleDebuff.None
                        && ketudukeFlukeGales.Count == 4 && ketudukeMoveSafeCenters.Count > 0)
                    {
                        var finalPos = moves.Length > 0 ? moves[^1].To : viewer.Actor.Position with { Y = 0 };
                        if (!C031KetudukeFlukeSafeZones(viewer, rule).Any(z =>
                                DungeonSourceGeometry.Contains(KetudukeSafeSquareShape, z.Origin, 0f, finalPos)))
                            yield return new("Aim towards safe zone!");
                    }
                }
                break;
            }
            case "HydrofallHydrobullet":
            {
                var spreads = ketudukeHydroSpreads.Where(s => !s.Actor.Actor.Dead).Select(s => s.Actor).ToArray();
                var stacks = ketudukeHydroStacks.Where(s => !s.Actor.Actor.Dead).Select(s => s.Actor).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, spreads, 15f, stacks, 6f, 2, int.MaxValue))
                    yield return h;
                break;
            }
            case "Roar":
                foreach (var (src, target, _) in ketudukeSnakeBaits)
                {
                    if (!ReferenceEquals(viewer, target))
                        continue;
                    var rot = MathF.Atan2(target.Actor.Position.X - src.Actor.Position.X, target.Actor.Position.Z - src.Actor.Position.Z);
                    if (C03AaiLivingParty().Any(p => !ReferenceEquals(p, viewer)
                        && DungeonSourceGeometry.Contains(KetudukeSnakeBaitShape, src.Actor.Position, rot, p.Actor.Position)))
                    {
                        yield return new("Bait away from raid!");
                        break;
                    }
                }
                foreach (var (src, target, _) in ketudukeSnakeBaits)
                {
                    if (ReferenceEquals(viewer, target))
                        continue;
                    var rot = MathF.Atan2(target.Actor.Position.X - src.Actor.Position.X, target.Actor.Position.Z - src.Actor.Position.Z);
                    if (DungeonSourceGeometry.Contains(KetudukeSnakeBaitShape, src.Actor.Position, rot, viewer.Actor.Position))
                    {
                        yield return new("GTFO from baited aoe!");
                        break;
                    }
                }
                break;
            case "AngrySeasKnockback":
                if (C031KetudukeKnockbacks(viewer, rule).Any(m => !m.Safe))
                    yield return new("About to be knocked into danger!");
                break;
            case "FlukeTyphoonBurst" when ketudukeTyphoonTowers.Count > 0:
            {
                var party = C03AaiLivingParty().ToArray();
                var inside = ketudukeTyphoonTowers.FirstOrDefault(t => DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f);
                if (inside.Pos != default || ketudukeTyphoonTowers.Any(t => t.Gen != 0 && DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f))
                {
                    var t = ketudukeTyphoonTowers.First(x => DistanceSquared(viewer.Actor.Position, x.Pos) <= 16f);
                    var count = party.Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
                    if (count < 1) yield return new("Too few soakers in the tower!");
                    else if (count > 1) yield return new("Too many soakers in the tower!");
                    else yield return new("Soak the tower!", false);
                }
                else if (ketudukeTyphoonTowers.Any(t => party.Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f) < 1))
                {
                    yield return new("Soak the tower!");
                }
                break;
            }
        }
    }

    private IEnumerable<string> C031KetudukeGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "HydrofallHydrobullet")
        {
            var first = Math.Max(ketudukeActiveHydro, 0);
            if (ketudukeHydroMechs.Count > first)
                yield return string.Join(" -> ", ketudukeHydroMechs.Skip(first).Select(m => m.Spread ? "Spread" : "Stack"));
        }
    }

    private IEnumerable<BozjaZone> C031KetudukeNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "SpringCrystalsRectStay":
            case "SpringCrystalsSphere":
            case "StrewnBubbles":
            case "RecedingEncroachingTwintides":
            case "AngrySeasAOE":
                foreach (var aoe in C031KetudukeVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c03aai/ketuduke/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "HydrofallHydrobullet":
            {
                var spreads = ketudukeHydroSpreads.Where(s => !s.Actor.Actor.Dead).ToArray();
                var stacks = ketudukeHydroStacks.Where(s => !s.Actor.Actor.Dead).ToArray();
                var members = C03AaiLivingParty().ToArray();
                if (members.Length < 2)
                    break;
                var spreadZone = new CircleTemplate(16f);
                for (var i = 0; i < spreads.Length; ++i)
                {
                    var (sp, act) = spreads[i];
                    if (!ReferenceEquals(sp, viewer))
                    {
                        yield return new($"c03aai/ketuduke/hydro/spread/{i}/{sp.BirthOrder}", rule.Component, act,
                            spreadZone, DungeonEncounter.QuantizedDungeonPosition(sp.Actor.Position), 0f);
                    }
                    else
                    {
                        foreach (var m in members)
                        {
                            if (spreads.Any(s => ReferenceEquals(s.Actor, m))) continue;
                            yield return new($"c03aai/ketuduke/hydro/spread/own/{i}/{m.BirthOrder}", rule.Component, act,
                                spreadZone, DungeonEncounter.QuantizedDungeonPosition(m.Actor.Position), 0f);
                        }
                    }
                }
                if (stacks.Length == 0)
                    break;
                var isSpreadTarget = spreads.Any(s => ReferenceEquals(s.Actor, viewer));
                var isStackTarget = stacks.Any(s => ReferenceEquals(s.Actor, viewer));
                for (var i = 0; i < stacks.Length; ++i)
                {
                    if (!ReferenceEquals(stacks[i].Actor, viewer))
                        continue;
                    var buddies = members.Where(m => !ReferenceEquals(m, viewer)
                            && !spreads.Any(s => ReferenceEquals(s.Actor, m))
                            && !stacks.Any(s => ReferenceEquals(s.Actor, m)))
                        .Select(m => m.Actor.Position).ToArray();
                    if (buddies.Length > 0)
                        yield return new($"c03aai/ketuduke/hydro/stack/own/{i}", rule.Component, stacks[i].Activation,
                            null, default, 0f, buddies, JoinRadius: 3f);
                }
                var join = new List<Vector3>();
                for (var i = 0; i < stacks.Length; ++i)
                {
                    var (st, act) = stacks[i];
                    if (ReferenceEquals(st, viewer))
                        continue;
                    var tPos = DungeonEncounter.QuantizedDungeonPosition(st.Actor.Position);
                    var inside = DistanceSquared(viewer.Actor.Position, tPos) <= 36f;
                    var totalInside = 1 + members.Count(m => !ReferenceEquals(m, st) && DistanceSquared(m.Actor.Position, tPos) <= 36f);
                    if (!isSpreadTarget)
                    {
                        join.Add(tPos);
                        continue;
                    }
                    yield return new($"c03aai/ketuduke/hydro/stack/avoid/{i}/{st.BirthOrder}", rule.Component, act,
                        new CircleTemplate(isStackTarget ? 12f : 6f), tPos, 0f);
                }
                if (join.Count > 0)
                    yield return new("c03aai/ketuduke/hydro/stack/join", rule.Component, stacks[0].Activation,
                        null, default, 0f, [.. join], JoinRadius: 6f, Goal: join.Count > 1);
                break;
            }
            case "Roar":
                foreach (var (src, target, gen) in ketudukeSnakeBaits)
                {
                    var sPos = src.Actor.Position;
                    var rot = MathF.Atan2(target.Actor.Position.X - sPos.X, target.Actor.Position.Z - sPos.Z);
                    if (!ReferenceEquals(viewer, target))
                        yield return new($"c03aai/ketuduke/roar/{gen}", rule.Component, default, KetudukeSnakeBaitShape, sPos, rot);
                    else
                        foreach (var p in C03AaiLivingParty())
                            if (!ReferenceEquals(p, viewer))
                            {
                                var dx = p.Actor.Position.X - sPos.X;
                                var dz = p.Actor.Position.Z - sPos.Z;
                                yield return new($"c03aai/ketuduke/roar/own/{gen}/{p.BirthOrder}", rule.Component, default,
                                    KetudukeSnakeBaitOwnShape, sPos, MathF.Atan2(dx, dz));
                            }
                }
                break;
            case "FlukeTyphoonBurst" when ketudukeTyphoonTowers.Count > 0:
            {
                var party = C03AaiLivingParty().ToArray();
                var inTower = false;
                var missing = false;
                var candidates = new List<Vector3>();
                var avoids = new List<(Vector3 Pos, DateTime Act, long Gen)>();
                foreach (var t in ketudukeTyphoonTowers)
                {
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f;
                    var count = party.Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
                    if (isInside && count == 1) inTower = true;
                    if (count < 1) missing = true;
                    if (count < 1 || isInside && count == 1)
                        candidates.Add(t.Pos);
                    else if (count > 1 || !isInside && count == 1)
                        avoids.Add(t);
                }
                if (candidates.Count > 0 && (avoids.Count == 0 || inTower || missing))
                    yield return new("c03aai/ketuduke/typhoon/join", rule.Component, ketudukeTyphoonTowers[0].Activation,
                        null, default, 0f, [.. candidates], JoinRadius: 4f, Goal: candidates.Count > 1);
                else if (!inTower)
                    foreach (var a in avoids)
                        yield return new($"c03aai/ketuduke/typhoon/avoid/{a.Gen}", rule.Component, a.Act,
                            new CircleTemplate(4f), a.Pos, 0f);
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> C031KetudukeDamage(BozjaRule rule)
    {
        if (rule.Component == "HydrofallHydrobullet")
        {
            var spreads = ketudukeHydroSpreads.Where(s => !s.Actor.Actor.Dead).ToArray();
            if (spreads.Length > 0)
            {
                var firstAct = spreads.Min(s => s.Activation);
                var mask = PartyMask(p => spreads.Any(s => ReferenceEquals(s.Actor, p)));
                if (mask != 0)
                    yield return new(mask, firstAct, "Raidwide");
            }
        }
        else if (rule.Component == "FlukeTyphoonBurst" && ketudukeTyphoonTowers.Count > 0)
        {
            ulong mask = 0;
            foreach (var t in ketudukeTyphoonTowers)
                mask |= PartyMask(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
            yield return new(mask, ketudukeTyphoonTowers[0].Activation, "");
        }
    }
}
