using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private sealed class MokoIaiBaitInstance(BozjaActor source)
    {
        public readonly BozjaActor Source = source;
        public Vector3 FakeSourcePos;
        public float FakeSourceRot;
        public BozjaActor? Target;
        public readonly List<float> DirOffsets = [];
        public readonly List<string> Hints = [];
        public bool HasActiveBait;
    }

    private sealed class MokoIaiResolveInstance(BozjaActor source)
    {
        public readonly BozjaActor Source = source;
        public readonly List<(float Distance, Vector3 Origin, float Rotation, DateTime Activation, long Gen)> Aoes = [];
    }

    private sealed class MokoUpwellSequence
    {
        public Vector3 NextOrigin;
        public Vector3 Advance;
        public float Rotation;
        public DateTime NextActivation;
        public GeometryTemplate? NextShape;
        public long Gen;
    }

    // ArenaChange
    private BozjaCast? mokoArenaBorder;

    // LateralSlice
    private BozjaActor? mokoLateralCaster;
    private BozjaActor? mokoLateralTarget;
    private DateTime mokoLateralActivation;

    // TripleKasumiGiri
    private readonly List<string> mokoTripleHints = [];
    private readonly List<float> mokoTripleDirOffsets = [];
    private ulong mokoTripleIns;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, long Gen)> mokoTripleAoes = [];

    // InvocationOfVengeance
    private readonly List<BozjaActor> mokoVengeanceSpreads = [];
    private readonly List<BozjaActor> mokoVengeanceStacks = [];
    private readonly List<BozjaActor> mokoVengeanceActiveSpreads = [];
    private readonly List<BozjaActor> mokoVengeanceActiveStacks = [];
    private DateTime mokoVengeanceSpreadResolve;
    private DateTime mokoVengeanceStackResolve;

    // IaiGiriBait & IaiGiriResolve
    private readonly List<MokoIaiBaitInstance> mokoIaiBaits = [];
    private float mokoIaiJumpOffset;
    private float mokoIaiDistance;
    private bool mokoIaiBaitsDirty;
    private readonly List<MokoIaiResolveInstance> mokoIaiResolves = [];

    // Clearout
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> mokoClearoutAoes = [];

    // AccursedEdge
    private int mokoAccursedMechanic; // 0=None, 1=Far, 2=Near
    private ulong mokoAccursedForbidden;
    private readonly List<BozjaActor> mokoAccursedBaits = [];

    // Upwell
    private readonly List<MokoUpwellSequence> mokoUpwellLines = [];

    // IronRainStorm
    private readonly List<(float Radius, Vector3 Origin, DateTime Activation, long Gen)> mokoIronAoes = [];

    internal bool MokoIronRainStormHasAoes => mokoIronAoes.Count > 0;

    private static readonly GeometryTemplate MokoLateralConeShape = new FanTemplate(40f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate MokoTripleConeShape = new FanTemplate(60f, 270f * MathConstants.DegToRad);
    private static readonly GeometryTemplate MokoTripleOutShape = new CircleTemplate(6f);
    private static readonly GeometryTemplate MokoTripleInShape = new DonutTemplate(6f, 40f);
    private static readonly GeometryTemplate MokoClearoutShape = new FanTemplate(27f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate MokoAccursedShape = new CircleTemplate(6f);
    private static readonly GeometryTemplate MokoUpwellWideShape = new RectangleTemplate(10f, 60f);
    private static readonly GeometryTemplate MokoUpwellNarrowShape = new RectangleTemplate(5f, 60f);
    private static readonly GeometryTemplate MokoIronRainShape = new CircleTemplate(10f);
    private static readonly GeometryTemplate MokoIronStormShape = new CircleTemplate(20f);
    private static readonly Vector3[] MokoCardinalDirs = [new(1f, 0f, 0f), new(-1f, 0f, 0f), new(0f, 0f, 1f), new(0f, 0f, -1f)];

    private void ResetC023MokoState()
    {
        mokoArenaBorder = null;
        mokoLateralCaster = null;
        mokoLateralTarget = null;
        mokoLateralActivation = default;
        mokoTripleHints.Clear();
        mokoTripleDirOffsets.Clear();
        mokoTripleIns = 0;
        mokoTripleAoes.Clear();
        mokoVengeanceSpreads.Clear();
        mokoVengeanceStacks.Clear();
        mokoVengeanceActiveSpreads.Clear();
        mokoVengeanceActiveStacks.Clear();
        mokoVengeanceSpreadResolve = default;
        mokoVengeanceStackResolve = default;
        mokoIaiBaits.Clear();
        mokoIaiJumpOffset = 0f;
        mokoIaiDistance = 0f;
        mokoIaiBaitsDirty = false;
        mokoIaiResolves.Clear();
        mokoClearoutAoes.Clear();
        mokoAccursedMechanic = 0;
        mokoAccursedForbidden = 0;
        mokoAccursedBaits.Clear();
        mokoUpwellLines.Clear();
        mokoIronAoes.Clear();
    }

    private void OnEnterC023MokoRule(string component)
    {
        switch (component)
        {
            case "LateralSlice":
                mokoLateralCaster = null;
                mokoLateralTarget = null;
                mokoLateralActivation = default;
                break;
            case "TripleKasumiGiri":
                mokoTripleHints.Clear();
                mokoTripleDirOffsets.Clear();
                mokoTripleIns = 0;
                mokoTripleAoes.Clear();
                c02AmrCounts.Remove("TripleKasumiGiri");
                break;
            case "InvocationOfVengeance":
                mokoVengeanceSpreads.Clear();
                mokoVengeanceStacks.Clear();
                mokoVengeanceActiveSpreads.Clear();
                mokoVengeanceActiveStacks.Clear();
                mokoVengeanceSpreadResolve = default;
                mokoVengeanceStackResolve = default;
                break;
            case "FleetingIaiGiriBait":
                mokoIaiBaits.Clear();
                mokoIaiJumpOffset = 3f;
                mokoIaiDistance = 60f;
                mokoIaiBaitsDirty = false;
                break;
            case "DoubleIaiGiriBait":
                mokoIaiBaits.Clear();
                mokoIaiJumpOffset = 1f;
                mokoIaiDistance = 23f;
                mokoIaiBaitsDirty = false;
                break;
            case "IaiGiriResolve":
                mokoIaiResolves.Clear();
                c02AmrCounts.Remove("IaiGiriResolve");
                break;
            case "Clearout":
                mokoClearoutAoes.Clear();
                break;
            case "AccursedEdge":
                mokoAccursedMechanic = 0;
                mokoAccursedForbidden = 0;
                foreach (var b in mokoIaiBaits)
                    if (b.Target != null && ViewerSlot(b.Target) is >= 0 and < 64 and var slot)
                        mokoAccursedForbidden |= 1UL << slot;
                mokoAccursedBaits.Clear();
                c02AmrCounts.Remove("AccursedEdge");
                break;
            case "Upwell":
                mokoUpwellLines.Clear();
                c02AmrCounts.Remove("Upwell");
                break;
            case "IronRainStorm":
                mokoIronAoes.Clear();
                c02AmrCounts.Remove("IronRainStorm");
                break;
        }
    }

    private void OnExitC023MokoRule(string component)
    {
        switch (component)
        {
            case "LateralSlice":
                mokoLateralCaster = null;
                mokoLateralTarget = null;
                break;
            case "TripleKasumiGiri":
                mokoTripleHints.Clear();
                mokoTripleAoes.Clear();
                break;
            case "InvocationOfVengeance":
                mokoVengeanceActiveSpreads.Clear();
                mokoVengeanceActiveStacks.Clear();
                break;
            case "FleetingIaiGiriBait":
            case "DoubleIaiGiriBait":
                mokoIaiBaits.Clear();
                break;
            case "IaiGiriResolve":
                mokoIaiResolves.Clear();
                break;
            case "Clearout":
                mokoClearoutAoes.Clear();
                break;
            case "AccursedEdge":
                mokoAccursedMechanic = 0;
                mokoAccursedBaits.Clear();
                break;
            case "Upwell":
                mokoUpwellLines.Clear();
                break;
            case "IronRainStorm":
                mokoIronAoes.Clear();
                break;
        }
    }

    private MokoIaiBaitInstance MokoIaiBaitFor(BozjaActor source)
    {
        var inst = mokoIaiBaits.Find(i => ReferenceEquals(i.Source, source));
        if (inst == null)
        {
            inst = new MokoIaiBaitInstance(source);
            mokoIaiBaits.Add(inst);
        }
        return inst;
    }

    private void C023MokoStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (!gain)
            return;
        if ((singleRule == null || singleRule.Component == "TripleKasumiGiri")
            && C02AmrHas("TripleKasumiGiri") && status.Id == 2970u)
        {
            var (dir, donut, hint) = status.Param switch
            {
                0x24C => (0f, false, "out/back"),
                0x24D => (-90f * MathConstants.DegToRad, false, "out/left"),
                0x24E => (180f * MathConstants.DegToRad, false, "out/front"),
                0x24F => (90f * MathConstants.DegToRad, false, "out/right"),
                0x250 => (0f, true, "in/back"),
                0x251 => (-90f * MathConstants.DegToRad, true, "in/left"),
                0x252 => (180f * MathConstants.DegToRad, true, "in/front"),
                0x253 => (90f * MathConstants.DegToRad, true, "in/right"),
                _ => (0f, false, ""),
            };
            if (hint.Length > 0)
            {
                if (donut) mokoTripleIns |= 1UL << mokoTripleDirOffsets.Count;
                mokoTripleDirOffsets.Add(dir);
                mokoTripleHints.Add(hint);
            }
        }
        if ((singleRule == null || singleRule.Component is "FleetingIaiGiriBait" or "DoubleIaiGiriBait")
            && (C02AmrHas("FleetingIaiGiriBait") || C02AmrHas("DoubleIaiGiriBait")) && status.Id == 2970u)
        {
            var (dir, hint) = status.Param switch
            {
                0x248 => (0f, "back"),
                0x249 => (-90f * MathConstants.DegToRad, "left"),
                0x24A => (180f * MathConstants.DegToRad, "front"),
                0x24B => (90f * MathConstants.DegToRad, "right"),
                _ => (0f, ""),
            };
            if (hint.Length > 0)
            {
                var inst = MokoIaiBaitFor(actor);
                mokoIaiBaitsDirty |= inst.DirOffsets.Count == 0;
                inst.DirOffsets.Add(dir);
                inst.Hints.Add(hint);
            }
        }
        if ((singleRule == null || singleRule.Component == "InvocationOfVengeance")
            && C02AmrHas("InvocationOfVengeance"))
        {
            if (status.Id == 3610u)
            {
                mokoVengeanceSpreads.Add(actor);
                mokoVengeanceSpreadResolve = status.ExpiresAt;
                UpdateC023VengeanceMechanic();
            }
            else if (status.Id == 3611u)
            {
                mokoVengeanceStacks.Add(actor);
                mokoVengeanceStackResolve = status.ExpiresAt;
                UpdateC023VengeanceMechanic();
            }
        }
    }

    private void UpdateC023VengeanceMechanic()
    {
        mokoVengeanceActiveSpreads.Clear();
        mokoVengeanceActiveStacks.Clear();
        if (mokoVengeanceStackResolve == default || mokoVengeanceStackResolve > mokoVengeanceSpreadResolve)
            mokoVengeanceActiveSpreads.AddRange(mokoVengeanceSpreads);
        if (mokoVengeanceSpreadResolve == default || mokoVengeanceSpreadResolve > mokoVengeanceStackResolve)
            mokoVengeanceActiveStacks.AddRange(mokoVengeanceStacks);
    }

    private void C023MokoTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule)
    {
        if (untether || tether.Target == 0)
            return;
        if ((singleRule == null || singleRule.Component is "FleetingIaiGiriBait" or "DoubleIaiGiriBait")
            && (C02AmrHas("FleetingIaiGiriBait") || C02AmrHas("DoubleIaiGiriBait")) && tether.Id == 17u)
        {
            var inst = MokoIaiBaitFor(source);
            inst.Target = Actors.GetValueOrDefault(tether.Target);
            mokoIaiBaitsDirty = true;
        }
    }

    private void C023MokoPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (C02AmrHas("Clearout") && id == 0x1E43 && actor.Actor.Oid is 0x3F8Cu or 0x3F91u)
            mokoClearoutAoes.Add((actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, Now.AddSeconds(8.3d), ++serial));
    }

    private void C023MokoMapEffect(byte index, uint state)
    {
        if (index == 0x2B && state == 0x00020001u)
        {
            Arena = C02AmrCatalog.MokoDefaultArena;
            c02AmrSampleRadius = 20f;
            mokoArenaBorder = null;
        }
    }

    private static (bool Donut, int Order) ClassifyMokoTripleGiri(uint action) => action switch
    {
        34224u or 34225u or 34226u or 34227u or 34276u or 34277u or 34278u or 34279u => (false, 0),
        34234u or 34235u or 34236u or 34237u or 34286u or 34287u or 34288u or 34289u => (true, 0),
        34228u or 34229u or 34230u or 34231u or 34280u or 34281u or 34282u or 34283u => (false, 1),
        34238u or 34239u or 34240u or 34241u or 34290u or 34291u or 34292u or 34293u => (true, 1),
        _ => (false, -1),
    };

    private static bool IsMokoIaiResolveCast(uint action) => action is
        34244u or 34245u or 34246u or 34294u or 34295u or 34296u or
        34250u or 34251u or 34252u or 34253u or 34297u or 34298u or 34299u or 34300u or
        34499u or 34500u or 34501u or 34502u or 34507u or 34508u or 34509u or 34510u;

    private bool StartC023Moko(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                if (aid is 34272u or 34316u && c02AmrSampleRadius > 20f)
                    mokoArenaBorder = new(++serial, rule, actor, Center, 0f, Activation(actor, 2.1d))
                    { ShapeOverride = new RokkonMokoBorderTemplate(Center) };
                return true;
            case "LateralSlice":
                if (aid is 34275u or 34317u)
                {
                    mokoLateralCaster = actor;
                    mokoLateralTarget = Actors.GetValueOrDefault(cast.TargetId);
                    mokoLateralActivation = Activation(actor);
                }
                return true;
            case "TripleKasumiGiri":
            {
                var (donut, order) = ClassifyMokoTripleGiri(aid);
                if (order >= 0)
                {
                    if (order > 0)
                        mokoTripleAoes.Clear();
                    var pos = actor.Actor.Position with { Y = 0 };
                    var rot = cast.Rotation ?? 0f;
                    var act = Activation(actor);
                    mokoTripleAoes.Add((donut ? MokoTripleInShape : MokoTripleOutShape, pos, rot, act, ++serial));
                    mokoTripleAoes.Add((MokoTripleConeShape, pos, rot, act, ++serial));
                }
                return true;
            }
            case "IaiGiriResolve":
                if (IsMokoIaiResolveCast(aid))
                {
                    var inst = mokoIaiResolves.Find(i => ReferenceEquals(i.Source, actor));
                    if (inst != null)
                    {
                        var loc = cast.Location with { Y = 0 };
                        for (var k = 0; k < inst.Aoes.Count; ++k)
                        {
                            var a = inst.Aoes[k];
                            inst.Aoes[k] = k == 0
                                ? (a.Distance, loc, cast.Rotation ?? 0f, Activation(actor), a.Gen)
                                : (a.Distance, loc, a.Rotation, a.Activation, a.Gen);
                        }
                    }
                }
                return true;
            case "AccursedEdge":
                if (aid is 34264u or 34265u)
                    mokoAccursedMechanic = aid == 34264u ? 1 : 2;
                return true;
            case "Upwell":
                if (aid is 34262u or 34309u)
                {
                    var rot = cast.Rotation ?? 0f;
                    var (s, c) = MathF.SinCos(rot);
                    // OrthoR = (-Z, X) -> advance along (-cos, sin) * 5
                    var adv = new Vector3(-c * 5f, 0f, s * 5f);
                    var pos = actor.Actor.Position with { Y = 0 };
                    var act = Activation(actor);
                    mokoUpwellLines.Add(new MokoUpwellSequence
                    { NextOrigin = pos, Advance = adv, Rotation = rot, NextActivation = act, NextShape = MokoUpwellWideShape, Gen = ++serial });
                    mokoUpwellLines.Add(new MokoUpwellSequence
                    { NextOrigin = pos, Advance = -adv, Rotation = rot + MathF.PI, NextActivation = act, NextShape = null, Gen = ++serial });
                }
                return true;
            case "IronRainStorm":
                if (aid is 34255u or 34302u)
                    mokoIronAoes.Add((10f, cast.Location with { Y = 0 }, Activation(actor), ++serial));
                else if (aid is 34256u or 34303u)
                    mokoIronAoes.Add((20f, cast.Location with { Y = 0 }, Activation(actor), ++serial));
                return true;
            default:
                return false;
        }
    }

    private bool FinishC023Moko(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
            case "InvocationOfVengeance":
            case "FleetingIaiGiriBait":
            case "DoubleIaiGiriBait":
            case "Clearout":
            case "AccursedEdge":
                return true;
            case "LateralSlice":
                if (spell.ActionId is 34275u or 34317u)
                {
                    mokoLateralCaster = null;
                    mokoLateralTarget = null;
                }
                return true;
            case "TripleKasumiGiri":
            {
                var (_, order) = ClassifyMokoTripleGiri(spell.ActionId);
                if (order >= 0)
                {
                    if (mokoTripleHints.Count > 0)
                        mokoTripleHints.RemoveAt(0);
                    var num = C02AmrCount("TripleKasumiGiri") + 1;
                    c02AmrCounts["TripleKasumiGiri"] = num;
                    mokoTripleAoes.Clear();
                    if (num < mokoTripleDirOffsets.Count)
                    {
                        var act = Now.AddSeconds(3.1d);
                        var rot = (spell.Rotation ?? 0f) + mokoTripleDirOffsets[num];
                        var pos = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
                        var isIn = (mokoTripleIns & (1UL << num)) != 0;
                        mokoTripleAoes.Add((isIn ? MokoTripleInShape : MokoTripleOutShape, pos, rot, act, ++serial));
                        mokoTripleAoes.Add((MokoTripleConeShape, pos, rot, act, ++serial));
                    }
                }
                return true;
            }
            case "IaiGiriResolve":
                if (IsMokoIaiResolveCast(spell.ActionId))
                {
                    c02AmrCounts["IaiGiriResolve"] = C02AmrCount("IaiGiriResolve") + 1;
                    var inst = mokoIaiResolves.Find(i => ReferenceEquals(i.Source, actor));
                    if (inst?.Aoes.Count > 0)
                        inst.Aoes.RemoveAt(0);
                }
                return true;
            case "Upwell":
                if (spell.ActionId is 34262u or 34309u)
                {
                    c02AmrCounts["Upwell"] = C02AmrCount("Upwell") + 1;
                    var rot = spell.Rotation ?? 0f;
                    var idx = mokoUpwellLines.FindIndex(l =>
                        DistanceSquared(l.NextOrigin, actor.Actor.Position) <= 1f
                        && l.NextShape == MokoUpwellWideShape
                        && MathF.Abs(MathF.IEEERemainder(l.Rotation - rot, MathF.Tau)) <= 0.1f);
                    if (idx >= 0 && idx + 1 < mokoUpwellLines.Count)
                    {
                        AdvanceMokoUpwell(mokoUpwellLines[idx]);
                        AdvanceMokoUpwell(mokoUpwellLines[idx + 1]);
                    }
                }
                return true;
            case "IronRainStorm":
                if (spell.ActionId is 34255u or 34256u or 34302u or 34303u)
                {
                    c02AmrCounts["IronRainStorm"] = C02AmrCount("IronRainStorm") + 1;
                    var act = Now.AddSeconds(6.2d);
                    for (var i = 0; i < mokoIronAoes.Count; ++i)
                    {
                        var a = mokoIronAoes[i];
                        mokoIronAoes[i] = (a.Radius, a.Origin, act, a.Gen);
                    }
                }
                else if (spell.ActionId is 34727u or 34728u or 34729u or 34730u)
                {
                    c02AmrCounts["IronRainStorm"] = C02AmrCount("IronRainStorm") + 1;
                    mokoIronAoes.Clear();
                }
                return true;
            default:
                return false;
        }
    }

    private void AdvanceMokoUpwell(MokoUpwellSequence line)
    {
        line.NextOrigin += line.Advance;
        line.NextActivation = Now.AddSeconds(2d);
        var ox = MathF.Abs(line.NextOrigin.X - Center.X);
        var oz = MathF.Abs(line.NextOrigin.Z - Center.Z);
        line.NextShape = ox < 19f && oz < 19f ? MokoUpwellNarrowShape : null;
    }

    private void C023MokoEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C02AmrHas("LateralSlice") && action is 34275u or 34317u)
            c02AmrCounts["LateralSlice"] = C02AmrCount("LateralSlice") + 1;
        if (C02AmrHas("InvocationOfVengeance"))
        {
            if (action is 34268u or 34312u && mokoVengeanceSpreadResolve != default)
            {
                c02AmrCounts["InvocationOfVengeance"] = C02AmrCount("InvocationOfVengeance") + 1;
                mokoVengeanceSpreads.Clear();
                mokoVengeanceSpreadResolve = default;
                UpdateC023VengeanceMechanic();
            }
            else if (action is 34269u or 34313u && mokoVengeanceStackResolve != default)
            {
                c02AmrCounts["InvocationOfVengeance"] = C02AmrCount("InvocationOfVengeance") + 1;
                mokoVengeanceStacks.Clear();
                mokoVengeanceStackResolve = default;
                UpdateC023VengeanceMechanic();
            }
        }
        if ((C02AmrHas("FleetingIaiGiriBait") || C02AmrHas("DoubleIaiGiriBait")) && action is 34243u or 34249u)
        {
            foreach (var b in mokoIaiBaits)
                b.HasActiveBait = false;
        }
        if (C02AmrHas("IaiGiriResolve") && action is 34243u or 34248u)
        {
            var bait = mokoIaiBaits.Find(i => ReferenceEquals(i.Source, caster));
            if (bait?.Target != null)
            {
                var inst = new MokoIaiResolveInstance(caster);
                var curRot = bait.Target.Actor.Rotation;
                var nextAct = Now.AddSeconds(2.7d);
                foreach (var off in bait.DirOffsets)
                {
                    curRot += off;
                    inst.Aoes.Add((mokoIaiDistance, bait.FakeSourcePos, curRot, nextAct, ++serial));
                    nextAct = nextAct.AddSeconds(3.1d);
                }
                mokoIaiResolves.Add(inst);
            }
        }
        if (C02AmrHas("AccursedEdge") && action is 34266u or 34311u)
        {
            c02AmrCounts["AccursedEdge"] = C02AmrCount("AccursedEdge") + 1;
            mokoAccursedMechanic = 0;
            mokoAccursedBaits.Clear();
        }
        if (C02AmrHas("Upwell") && action is 34263u or 34310u)
        {
            c02AmrCounts["Upwell"] = C02AmrCount("Upwell") + 1;
            var pos = caster.Actor.Position with { Y = 0 };
            var rot = caster.Actor.Rotation;
            var line = mokoUpwellLines.Find(l =>
                DistanceSquared(l.NextOrigin, pos) <= 1f
                && l.NextShape == MokoUpwellNarrowShape
                && MathF.Abs(MathF.IEEERemainder(l.Rotation - rot, MathF.Tau)) <= 0.1f);
            if (line != null)
                AdvanceMokoUpwell(line);
        }
    }

    private void UpdateC023Moko()
    {
        for (var i = 0; i < mokoIaiBaits.Count; ++i)
        {
            var inst = mokoIaiBaits[i];
            if (inst.Target != null)
            {
                var (s, c) = MathF.SinCos(inst.Target.Actor.Rotation);
                inst.FakeSourcePos = new Vector3(
                    inst.Target.Actor.Position.X - mokoIaiJumpOffset * s,
                    0f,
                    inst.Target.Actor.Position.Z - mokoIaiJumpOffset * c);
                inst.FakeSourceRot = inst.Target.Actor.Rotation;
            }
        }
        if (mokoIaiBaitsDirty)
        {
            mokoIaiBaitsDirty = false;
            foreach (var inst in mokoIaiBaits)
                inst.HasActiveBait = inst.Target != null && inst.DirOffsets.Count > 0;
        }

        if (C02AmrHas("AccursedEdge"))
        {
            mokoAccursedBaits.Clear();
            if (mokoAccursedMechanic != 0 && Primary != null)
            {
                var sorted = C02AmrLivingParty()
                    .OrderBy(p => DistanceSquared(p.Actor.Position, Primary.Actor.Position))
                    .ToArray();
                var selected = mokoAccursedMechanic == 1
                    ? sorted.TakeLast(2)
                    : sorted.Take(2);
                mokoAccursedBaits.AddRange(selected);
            }
        }
    }

    private IEnumerable<BozjaAoe> C023MokoVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                if (mokoArenaBorder != null)
                    yield return new(mokoArenaBorder, false);
                yield break;
            case "TripleKasumiGiri":
                if (Primary != null)
                    foreach (var a in mokoTripleAoes.Take(2))
                        yield return new(new BozjaCast(a.Gen, rule, Primary, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = a.Shape }, false);
                yield break;
            case "IaiGiriResolve":
                foreach (var inst in mokoIaiResolves)
                    if (inst.Aoes.Count > 0)
                    {
                        var a = inst.Aoes[0];
                        yield return new(new BozjaCast(a.Gen, rule, inst.Source, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = new FanTemplate(a.Distance, 270f * MathConstants.DegToRad) }, false);
                    }
                yield break;
            case "Clearout":
                if (Primary != null)
                    foreach (var a in mokoClearoutAoes)
                        yield return new(new BozjaCast(a.Gen, rule, Primary, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = MokoClearoutShape }, false);
                yield break;
            case "Upwell":
                if (Primary != null)
                {
                    var deadline = Now.AddSeconds(5d);
                    foreach (var l in mokoUpwellLines)
                        if (l.NextShape != null && l.NextActivation <= deadline)
                            yield return new(new BozjaCast(l.Gen, rule, Primary, l.NextOrigin, l.Rotation, l.NextActivation)
                            { ShapeOverride = l.NextShape }, false);
                }
                yield break;
            case "IronRainStorm":
                if (Primary != null)
                    foreach (var a in mokoIronAoes)
                        yield return new(new BozjaCast(a.Gen, rule, Primary, a.Origin, 0f, a.Activation)
                        { ShapeOverride = a.Radius == 10f ? MokoIronRainShape : MokoIronStormShape }, false);
                yield break;
        }
    }

    internal IEnumerable<(Vector3 Origin, float Rotation, GeometryTemplate Shape)> C023MokoBaitShapes(BozjaRule rule)
    {
        if (!IsC02AmrMoko || !Active)
            yield break;
        switch (C02AmrCanonical(rule.Component))
        {
            case "LateralSlice" when mokoLateralCaster != null && mokoLateralTarget is { Actor.Dead: false }:
                yield return (mokoLateralCaster.Actor.Position,
                    MathF.Atan2(mokoLateralTarget.Actor.Position.X - mokoLateralCaster.Actor.Position.X,
                        mokoLateralTarget.Actor.Position.Z - mokoLateralCaster.Actor.Position.Z),
                    MokoLateralConeShape);
                break;
            case "FleetingIaiGiriBait" or "DoubleIaiGiriBait":
                foreach (var inst in mokoIaiBaits)
                    if (inst.HasActiveBait && inst.Target != null && !inst.Target.Actor.Dead)
                        yield return (inst.FakeSourcePos, inst.FakeSourceRot + inst.DirOffsets[0],
                            new FanTemplate(mokoIaiDistance - 3f, 270f * MathConstants.DegToRad));
                break;
            case "AccursedEdge":
                foreach (var t in mokoAccursedBaits)
                    if (!t.Actor.Dead)
                        yield return (t.Actor.Position, 0f, MokoAccursedShape);
                break;
        }
    }

    internal IEnumerable<(BozjaActor Target, float Radius, bool Safe)> C023MokoVengeanceRings(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrMoko || !Active || rule.Component != "InvocationOfVengeance")
            yield break;
        var spreads = mokoVengeanceActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
        var stacks = mokoVengeanceActiveStacks.Where(a => !a.Actor.Dead).ToArray();
        if (spreads.Any(s => ReferenceEquals(s, viewer)))
            yield return (viewer, 3f, false);
        else if (stacks.Any(s => ReferenceEquals(s, viewer)))
            yield return (viewer, 3f, true);
        else if (spreads.Any(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Actor.Position)) <= 9f))
            foreach (var s in spreads)
                yield return (s, 3f, false);
        else
            foreach (var st in stacks)
                yield return (st, 3f, true);
    }

    internal IEnumerable<Vector3> C023MokoSafespots(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrMoko || !Active)
            yield break;
        if (rule.Component == "AccursedEdge" && mokoAccursedMechanic != 0 && ViewerSlot(viewer) is >= 0 and < 64)
        {
            var shouldBait = (mokoAccursedForbidden & (1UL << ViewerSlot(viewer))) == 0;
            var baitClose = mokoAccursedMechanic == 2;
            var stayClose = baitClose == shouldBait;
            var baitDist = stayClose ? 12f : 19f;
            foreach (var dir in MokoCardinalDirs)
            {
                var pos = Center + dir * baitDist;
                if (!mokoClearoutAoes.Any(a => DungeonSourceGeometry.Contains(MokoClearoutShape, a.Origin, a.Rotation, pos)))
                    yield return pos;
            }
        }
        else if (rule.Component == "IronRainStorm")
        {
            var bait = mokoIaiBaits.Find(i => ReferenceEquals(i.Target, viewer));
            if (bait?.DirOffsets.Count == 2)
            {
                var offset = bait.DirOffsets[1] > 0f ? 5f : -5f;
                foreach (var dir in MokoCardinalDirs)
                {
                    var safespot = Center + dir * 19f;
                    if (!mokoIronAoes.Any(a => DistanceSquared(safespot, a.Origin) <= a.Radius * a.Radius))
                    {
                        var orthoR = new Vector3(-dir.Z, 0f, dir.X);
                        yield return safespot + orthoR * offset;
                    }
                }
            }
        }
    }

    private IEnumerable<BozjaHint> C023MokoHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "LateralSlice" when mokoLateralCaster != null && mokoLateralTarget != null:
            {
                var dir = MathF.Atan2(mokoLateralTarget.Actor.Position.X - mokoLateralCaster.Actor.Position.X,
                    mokoLateralTarget.Actor.Position.Z - mokoLateralCaster.Actor.Position.Z);
                if (ReferenceEquals(viewer, mokoLateralTarget))
                {
                    if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer)
                        && DungeonSourceGeometry.Contains(MokoLateralConeShape, mokoLateralCaster.Actor.Position, dir, p.Actor.Position)))
                        yield return new("Bait away from raid!");
                }
                else if (DungeonSourceGeometry.Contains(MokoLateralConeShape, mokoLateralCaster.Actor.Position, dir, viewer.Actor.Position))
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "InvocationOfVengeance":
            {
                var activeSpreads = mokoVengeanceActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                var activeStacks = mokoVengeanceActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, activeSpreads, 3f, activeStacks, 3f, 2, int.MaxValue))
                    yield return h;
                break;
            }
            case "FleetingIaiGiriBait":
            case "DoubleIaiGiriBait":
                foreach (var h in C023IaiBaitProximityHints(viewer))
                    yield return h;
                break;
            case "AccursedEdge":
            {
                var forbidden = ViewerSlot(viewer) is >= 0 and < 64 and var s && (mokoAccursedForbidden & (1UL << s)) != 0;
                if (forbidden)
                {
                    if (mokoAccursedBaits.Any(t => ReferenceEquals(t, viewer)))
                        yield return new("Avoid baiting!");
                }
                else if (mokoAccursedBaits.Any(t => ReferenceEquals(t, viewer)))
                {
                    var pos = viewer.Actor.Position;
                    if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && DistanceSquared(p.Actor.Position, pos) <= 36f))
                        yield return new("Bait away from raid!");
                }
                if (mokoAccursedBaits.Any(t => !ReferenceEquals(t, viewer) && !t.Actor.Dead && DistanceSquared(viewer.Actor.Position, t.Actor.Position) <= 36f))
                    yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<string> C023MokoGlobalHints(BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "TripleKasumiGiri":
                if (mokoTripleHints.Count > 0)
                    yield return $"Safespots: {string.Join(" > ", mokoTripleHints)}";
                break;
            case "InvocationOfVengeance":
                if (mokoVengeanceSpreadResolve != default && mokoVengeanceStackResolve != default)
                {
                    var order = mokoVengeanceSpreadResolve > mokoVengeanceStackResolve ? "Stack -> Spread" : "Spread -> Stack";
                    yield return $"Debuff order: {order}";
                }
                break;
            case "FleetingIaiGiriBait":
                if (mokoIaiBaits.Count == 1 && mokoIaiBaits[0].Hints.Count == 1)
                    yield return $"Safespot: {mokoIaiBaits[0].Hints[0]}";
                break;
            case "DoubleIaiGiriBait":
            {
                var secondHints = mokoIaiBaits.Where(i => i.Hints.Count == 2).Select(i => i.Hints[1]).ToArray();
                if (secondHints.Length > 0)
                    yield return $"Second safespots: {string.Join(", ", secondHints)}";
                break;
            }
            case "AccursedEdge":
                if (mokoAccursedMechanic != 0)
                    yield return $"Untethered bait: {(mokoAccursedMechanic == 1 ? "Far" : "Near")}";
                break;
        }
    }

    private IEnumerable<BozjaHint> C023IaiBaitProximityHints(BozjaActor viewer)
    {
        foreach (var inst in mokoIaiBaits)
        {
            if (!inst.HasActiveBait || inst.Target == null || !ReferenceEquals(inst.Target, viewer))
                continue;
            var cone = new FanTemplate(mokoIaiDistance - 3f, 270f * MathConstants.DegToRad);
            var rot = inst.FakeSourceRot + inst.DirOffsets[0];
            if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && DungeonSourceGeometry.Contains(cone, inst.FakeSourcePos, rot, p.Actor.Position)))
            {
                yield return new("Bait away from raid!");
                yield break;
            }
        }
        foreach (var inst in mokoIaiBaits)
        {
            if (!inst.HasActiveBait || inst.Target == null || ReferenceEquals(inst.Target, viewer) || inst.Target.Actor.Dead)
                continue;
            var cone = new FanTemplate(mokoIaiDistance - 3f, 270f * MathConstants.DegToRad);
            var rot = inst.FakeSourceRot + inst.DirOffsets[0];
            if (DungeonSourceGeometry.Contains(cone, inst.FakeSourcePos, rot, viewer.Actor.Position))
            {
                yield return new("GTFO from baited aoe!");
                yield break;
            }
        }
    }

    private IEnumerable<BozjaZone> C023MokoNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
            case "TripleKasumiGiri":
            case "IaiGiriResolve":
            case "Clearout":
            case "Upwell":
            case "IronRainStorm":
                foreach (var aoe in C023MokoVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c02amr/moko/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "LateralSlice" when mokoLateralCaster != null && mokoLateralTarget != null:
                if (!ReferenceEquals(viewer, mokoLateralTarget))
                    yield return new("c02amr/moko/lateralslice", rule.Component, mokoLateralActivation,
                        MokoLateralConeShape, mokoLateralCaster.Actor.Position,
                        MathF.Atan2(mokoLateralTarget.Actor.Position.X - mokoLateralCaster.Actor.Position.X,
                            mokoLateralTarget.Actor.Position.Z - mokoLateralCaster.Actor.Position.Z));
                else
                    foreach (var p in C02AmrLivingParty())
                        if (!ReferenceEquals(p, viewer))
                            yield return new($"c02amr/moko/lateralslice/own/{p.BirthOrder}", rule.Component, mokoLateralActivation,
                                new FanTemplate(100f, 90f * MathConstants.DegToRad), mokoLateralCaster.Actor.Position,
                                MathF.Atan2(p.Actor.Position.X - mokoLateralCaster.Actor.Position.X,
                                    p.Actor.Position.Z - mokoLateralCaster.Actor.Position.Z));
                break;
            case "InvocationOfVengeance":
            {
                var activeSpreads = mokoVengeanceActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                var activeStacks = mokoVengeanceActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var z in C02AmrStackSpreadNavigation(viewer, "c02amr/moko/vengeance", rule,
                    activeSpreads, 3f, mokoVengeanceSpreadResolve, activeStacks, 3f, 2, int.MaxValue, mokoVengeanceStackResolve))
                    yield return z;
                break;
            }
            case "FleetingIaiGiriBait":
            case "DoubleIaiGiriBait":
                foreach (var inst in mokoIaiBaits)
                {
                    if (!inst.HasActiveBait || inst.Target == null || inst.Target.Actor.Dead)
                        continue;
                    var cone = new FanTemplate(mokoIaiDistance - 3f, 270f * MathConstants.DegToRad);
                    if (!ReferenceEquals(inst.Target, viewer))
                    {
                        yield return new($"c02amr/moko/iai/{inst.Source.BirthOrder}", rule.Component, default,
                            cone, inst.FakeSourcePos, inst.FakeSourceRot + inst.DirOffsets[0]);
                    }
                    else
                    {
                        var ownCone = new FanTemplate(100f, 270f * MathConstants.DegToRad);
                        foreach (var p in C02AmrLivingParty())
                        {
                            if (ReferenceEquals(p, viewer)) continue;
                            yield return new($"c02amr/moko/iai/own/{inst.Source.BirthOrder}/{p.BirthOrder}", rule.Component, default,
                                ownCone, inst.FakeSourcePos, MathF.Atan2(p.Actor.Position.X - inst.FakeSourcePos.X, p.Actor.Position.Z - inst.FakeSourcePos.Z));
                        }
                    }
                }
                break;
            case "AccursedEdge":
                foreach (var t in mokoAccursedBaits)
                {
                    if (t.Actor.Dead) continue;
                    if (!ReferenceEquals(t, viewer))
                        yield return new($"c02amr/moko/accursed/{t.BirthOrder}", rule.Component, default,
                            MokoAccursedShape, t.Actor.Position, 0f);
                    else
                        foreach (var p in C02AmrLivingParty())
                            if (!ReferenceEquals(p, viewer))
                                yield return new($"c02amr/moko/accursed/own/{p.BirthOrder}", rule.Component, default,
                                    MokoAccursedShape, p.Actor.Position, 0f);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> C023MokoDamage(BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "LateralSlice" when mokoLateralCaster is { Actor.Dead: false } && mokoLateralTarget != null:
            {
                var mask = PartyMask(p => ReferenceEquals(p, mokoLateralTarget));
                if (mask != 0) yield return new(mask, mokoLateralActivation, "Raidwide");
                break;
            }
            case "InvocationOfVengeance":
            {
                var spreadMask = PartyMask(a => mokoVengeanceActiveSpreads.Contains(a));
                if (spreadMask != 0) yield return new(spreadMask, mokoVengeanceSpreadResolve, "Raidwide");
                break;
            }
        }
    }
}
