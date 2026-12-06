using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate C011SurgingCone = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate C011CrossShape = new DungeonCrossTemplate(36f, 4f);
    private static readonly GeometryTemplate C011TidalSpoutCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate C011HydroCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate C011HydroNavCircle = new CircleTemplate(16f);
    private static readonly GeometryTemplate C011SwimmingCircle = new CircleTemplate(12f);
    private static readonly GeometryTemplate C011TreasureCircle = new CircleTemplate(18f);
    private static readonly GeometryTemplate C011TreasureDonut = new DonutTemplate(6f, 20f);
    private static readonly GeometryTemplate C011SpearRect = new RectangleTemplate(8f, 8f);
    private static readonly GeometryTemplate C011CeaselessRect = RayRectangleTemplate.Symmetric(40f, 8f);
    private static readonly GeometryTemplate C011EchoRect = RayRectangleTemplate.Symmetric(8f, 40f);
    private static readonly GeometryTemplate C011EchoBirdCone = new FanTemplate(45f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate C011EchoBombCone = new FanTemplate(20f, MathF.Tau);
    private static readonly GeometryTemplate C011ShackleCircle = new CircleTemplate(16f);

    // PiercingPlunge / AlluringOrder raidwide casts
    private BozjaCast? daryaRaidwideCast;
    private BozjaCast? daryaAlluringOrderCast;

    // SurgingCurrent / AquaBall casts
    private readonly List<BozjaCast> daryaSurgingCasts = [];
    private readonly List<BozjaCast> daryaAquaBallCasts = [];

    // EchoedSerenade
    private readonly List<uint> daryaSerenadeVfxOrder = [];
    private int daryaSerenadeVfxIndex;
    private DateTime daryaSerenadeLastVfx = DateTime.MinValue;

    // Hydrobullet spread from cast targets (45848, R15)
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> daryaHydrobulletSpreads = [];
    internal int DaryaHydrobulletFinishedSpreads { get; private set; }

    // AlluringOrderForcedMarch
    private readonly Dictionary<ulong, BozjaMarchState> c011DaryaMarch = [];
    internal int DaryaActiveForcedMarches => c011DaryaMarch.Values.Count(m => m.ForcedEnd > Now);

    // Tidalspout (4726, R6 stack; OnStatusLose clears ALL Stacks matching upstream)
    private readonly List<(BozjaActor Target, DateTime Activation)> daryaTidalspoutStacks = [];
    internal bool DaryaTidalspoutActive => daryaTidalspoutStacks.Count > 0;

    // SwimmingInTheAir (BlueOrb 0x1EBF1B R12)
    private readonly List<Vector3> daryaSwimmingOrbs = [];
    internal int DaryaSwimmingActiveAoes { get; private set; }

    // SunkenTreasure (EAnim FirstState=1048608 / ThirdState=262152)
    private readonly List<BozjaActor> daryaTreasureObjects = [];

    // AquaSpear (5x5 8y grid)
    private readonly List<(Vector3 Pos, DateTime Activation)> daryaSpearTiles = [];

    // CeaselessCurrent (Exaflare 8x20 -> 40w x 8len, advance 8, interval 2.1f, max 5, shown 2)
    private readonly List<BozjaExaflare> daryaExas = [];
    private readonly List<BozjaAoe> daryaExaAoes = [];
    private bool daryaExasDirty;

    // CrossCurrent (Icon 20, TileCenter, 6.1f)
    private ulong daryaCrossMask;
    private DateTime daryaCrossActivation;

    // SeaShackles (tether 3=Safe, 129=Far, 130=Near, minDist 16f, activationDelay 28f)
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> daryaShackleBaits = [];
    private readonly List<(BozjaActor Actor, uint TetherId)> daryaShackleTethers = [];
    private readonly List<(BozjaActor Actor, DateTime Activation)> daryaShackleDelays = [];

    // HydrobulletStack (SID 4968, AID 47088, UniformStackSpread(15, 0, 1))
    private readonly List<(BozjaActor Target, DateTime Activation)> daryaHydroStackStacks = [];

    private void ResetC011DaryaState()
    {
        daryaRaidwideCast = null;
        daryaAlluringOrderCast = null;
        daryaSurgingCasts.Clear();
        daryaAquaBallCasts.Clear();
        daryaSerenadeVfxOrder.Clear();
        daryaSerenadeVfxIndex = 0;
        daryaSerenadeLastVfx = DateTime.MinValue;
        daryaHydrobulletSpreads.Clear();
        DaryaHydrobulletFinishedSpreads = 0;
        c011DaryaMarch.Clear();
        daryaTidalspoutStacks.Clear();
        daryaSwimmingOrbs.Clear();
        DaryaSwimmingActiveAoes = 0;
        daryaTreasureObjects.Clear();
        daryaSpearTiles.Clear();
        daryaExas.Clear();
        daryaExaAoes.Clear();
        daryaExasDirty = false;
        daryaCrossMask = 0;
        daryaCrossActivation = default;
        daryaShackleBaits.Clear();
        daryaShackleTethers.Clear();
        daryaShackleDelays.Clear();
        daryaHydroStackStacks.Clear();
    }

    private void OnEnterC011DaryaRule(string component)
    {
        switch (component)
        {
            case "PiercingPlunge": daryaRaidwideCast = null; break;
            case "AlluringOrder": daryaAlluringOrderCast = null; break;
            case "SurgingCurrent" or "SurgingCurrent2": daryaSurgingCasts.Clear(); break;
            case "AquaBall": daryaAquaBallCasts.Clear(); break;
            case "EchoedSerenade" or "EchoedSerenade2":
                daryaSerenadeVfxOrder.Clear();
                daryaSerenadeVfxIndex = 0;
                daryaSerenadeLastVfx = DateTime.MinValue;
                break;
            case "Hydrobullet":
                daryaHydrobulletSpreads.Clear();
                DaryaHydrobulletFinishedSpreads = 0;
                break;
            case "AlluringOrderForcedMarch": c011DaryaMarch.Clear(); break;
            case "Tidalspout": daryaTidalspoutStacks.Clear(); break;
            case "SwimmingInTheAir":
                daryaSwimmingOrbs.Clear();
                DaryaSwimmingActiveAoes = 0;
                break;
            case "SunkenTreasure" or "SunkenTreasure2": daryaTreasureObjects.Clear(); break;
            case "AquaSpear": daryaSpearTiles.Clear(); break;
            case "CeaselessCurrent":
                daryaExas.Clear();
                daryaExaAoes.Clear();
                daryaExasDirty = false;
                break;
            case "CrossCurrent":
                daryaCrossMask = 0;
                daryaCrossActivation = default;
                break;
            case "SeaShackles":
                daryaShackleBaits.Clear();
                daryaShackleTethers.Clear();
                daryaShackleDelays.Clear();
                break;
            case "HydrobulletStack": daryaHydroStackStacks.Clear(); break;
        }
    }

    private void OnExitC011DaryaRule(string component) => OnEnterC011DaryaRule(component);

    private bool HasDaryaEchoedActive() => C01AmtHas("EchoedSerenade") || C01AmtHas("EchoedSerenade2");
    private bool HasDaryaSurgingActive() => C01AmtHas("SurgingCurrent") || C01AmtHas("SurgingCurrent2");
    private bool HasDaryaTreasureActive() => C01AmtHas("SunkenTreasure") || C01AmtHas("SunkenTreasure2");

    private void C011DaryaCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        if ((singleRule == null || singleRule.Component == "SwimmingInTheAir")
            && C01AmtHas("SwimmingInTheAir") && actor.Actor.Oid == 0x1EBF1Bu)
        {
            daryaSwimmingOrbs.Add(actor.Actor.Position with { Y = 0f });
            ++DaryaSwimmingActiveAoes;
        }
    }

    private void C011DaryaStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if ((singleRule == null || singleRule.Component == "AlluringOrderForcedMarch")
            && C01AmtHas("AlluringOrderForcedMarch"))
        {
            var kind = status.Id switch
            {
                2161u => 0,
                2163u => 1,
                2162u => 2,
                2164u => 3,
                1257u or 3629u => 4,
                _ => -1,
            };
            if (kind >= 0)
            {
                if (!c011DaryaMarch.TryGetValue(actor.Actor.Id, out var state))
                    c011DaryaMarch[actor.Actor.Id] = state = new();
                state.Apply(kind, gain, status.ExpiresAt, 3.0f);
            }
        }

        if ((singleRule == null || singleRule.Component == "Tidalspout") && C01AmtHas("Tidalspout")
            && status.Id == 4726u)
        {
            if (gain) daryaTidalspoutStacks.Add((actor, status.ExpiresAt));
            else daryaTidalspoutStacks.Clear(); // Matches upstream Tidalspout.OnStatusLose quirk
        }

        if ((singleRule == null || singleRule.Component == "HydrobulletStack") && C01AmtHas("HydrobulletStack")
            && status.Id == 4968u && gain)
        {
            daryaHydroStackStacks.Add((actor, status.ExpiresAt));
        }
    }

    private void C011DaryaTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule)
    {
        if ((singleRule != null && singleRule.Component != "SeaShackles") || !C01AmtHas("SeaShackles"))
            return;
        if (tether.Id is not (3u or 129u or 130u))
            return;
        if (!Actors.TryGetValue(tether.Target, out var partner))
            return;
        if (ViewerSlot(source) < 0 || ViewerSlot(partner) < 0)
            return;

        if (!untether)
        {
            var act = daryaShackleDelays.FirstOrDefault(x => ReferenceEquals(x.Actor, source)).Activation;
            if (act == default)
            {
                act = Now.AddSeconds(28d);
                daryaShackleDelays.Add((source, act));
            }
            daryaShackleBaits.Add((partner, source, act));
            daryaShackleTethers.Add((source, tether.Id));
        }
        else
        {
            daryaShackleBaits.RemoveAll(b => ReferenceEquals(b.Target, source) && ReferenceEquals(b.Source, partner));
            daryaShackleTethers.RemoveAll(t => ReferenceEquals(t.Actor, source) && t.TetherId == tether.Id);
        }
    }

    private void C011DaryaIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (C01AmtHas("CrossCurrent") && icon == 20u && Actors.TryGetValue(target, out var tgt))
        {
            var slot = ViewerSlot(tgt);
            if ((uint)slot < 64)
            {
                daryaCrossMask |= 1UL << slot;
                daryaCrossActivation = Now.AddSeconds(6.1f);
            }
        }
    }

    private void C011DaryaEAnim(ulong source, uint state)
    {
        if (!HasDaryaTreasureActive() || !Actors.TryGetValue(source, out var actor))
            return;
        if (actor.Actor.Oid is not (0x1EBF1Cu or 0x1EBF1Du))
            return;
        if (state == 1048608u)
            daryaTreasureObjects.Add(actor);
        else if (state == 262152u)
        {
            daryaTreasureObjects.Remove(actor);
            var key = C01AmtHas("SunkenTreasure2") ? "SunkenTreasure2" : "SunkenTreasure";
            c01AmtCounts[key] = c01AmtCounts.GetValueOrDefault(key, 0) + 1;
        }
    }

    private void C011DaryaVfx(ulong source, uint vfxId)
    {
        if (HasDaryaEchoedActive() && Actors.TryGetValue(source, out var actor) && actor.Actor.Oid == 0x4A99u)
            daryaSerenadeVfxOrder.Add(vfxId);
    }

    private bool StartC011Darya(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "PiercingPlunge" when aid == 45870u:
                if (C01AmtHas("PiercingPlunge"))
                    daryaRaidwideCast = new(++serial, rule, actor, cast.Location, 0f, Activation(actor)) { Action = aid };
                return true;
            case "AlluringOrder" when aid == 45861u:
                if (C01AmtHas("AlluringOrder"))
                    daryaAlluringOrderCast = new(++serial, rule, actor, cast.Location, 0f, Activation(actor)) { Action = aid };
                return true;
            case "SurgingCurrent" or "SurgingCurrent2" when aid == 45866u:
                if (HasDaryaSurgingActive() && rule.Component == (C01AmtHas("SurgingCurrent2") ? "SurgingCurrent2" : "SurgingCurrent"))
                    daryaSurgingCasts.Add(new(++serial, rule, actor, cast.Location, cast.Rotation ?? 0f, Activation(actor)) { Action = aid });
                return true;
            case "AquaBall" when aid == 45868u:
                if (C01AmtHas("AquaBall"))
                    daryaAquaBallCasts.Add(new(++serial, rule, actor, cast.Location, 0f, Activation(actor)) { Action = aid });
                return true;
            case "EchoedSerenade" or "EchoedSerenade2" when aid == 45844u:
                if (HasDaryaEchoedActive())
                {
                    daryaSerenadeVfxIndex = 0;
                    c01AmtCounts[C01AmtHas("EchoedSerenade2") ? "EchoedSerenade2" : "EchoedSerenade"] = 0;
                }
                return true;
            case "Hydrobullet" when aid == 45848u:
                if (C01AmtHas("Hydrobullet") && Actors.TryGetValue(cast.TargetId, out var tgt))
                    daryaHydrobulletSpreads.Add((actor, tgt, Activation(actor)));
                return true;
            case "AquaSpear" when aid == 45853u:
                if (C01AmtHas("AquaSpear"))
                    daryaSpearTiles.Add((DaryaSpearCellCenter(actor.Actor.Position), Now));
                return true;
            case "CeaselessCurrent" when aid == 45863u:
                if (C01AmtHas("CeaselessCurrent"))
                {
                    var rot = cast.Rotation ?? 0f;
                    var (sin, cos) = Math.SinCos(rot);
                    var dir = new Vector3((float)sin, 0f, (float)cos);
                    var roundedRot = MathF.Atan2(MathF.Round(dir.X), MathF.Round(dir.Z));
                    daryaExas.Add(new(new(++serial, rule, actor, cast.Location, roundedRot, Activation(actor))
                    {
                        ShapeOverride = C011CeaselessRect,
                    }, dir * 8f, left: 5, maxShown: 2, interval: 2.1f));
                    daryaExasDirty = true;
                }
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishC011Darya(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "PiercingPlunge" when aid == 45870u:
                if (daryaRaidwideCast?.Source.Actor.Id == actor.Actor.Id)
                    daryaRaidwideCast = null;
                return true;
            case "AlluringOrder" when aid == 45861u:
                if (daryaAlluringOrderCast?.Source.Actor.Id == actor.Actor.Id)
                    daryaAlluringOrderCast = null;
                return true;
            case "SurgingCurrent" or "SurgingCurrent2" when aid == 45866u:
                daryaSurgingCasts.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "AquaBall" when aid == 45868u:
                daryaAquaBallCasts.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "Hydrobullet" when aid == 45848u:
            {
                var idx = daryaHydrobulletSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (idx >= 0)
                {
                    ++DaryaHydrobulletFinishedSpreads;
                    c01AmtCounts["Hydrobullet"] = c01AmtCounts.GetValueOrDefault("Hydrobullet", 0) + 1;
                    daryaHydrobulletSpreads.RemoveAt(idx);
                }
                return true;
            }
            case "SwimmingInTheAir" when aid == 45846u:
                if (C01AmtHas("SwimmingInTheAir"))
                    c01AmtCounts["SwimmingInTheAir"] = c01AmtCounts.GetValueOrDefault("SwimmingInTheAir", 0) + 1;
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void C011DaryaEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (action == 45870u && C01AmtHas("PiercingPlunge"))
            c01AmtCounts["PiercingPlunge"] = c01AmtCounts.GetValueOrDefault("PiercingPlunge", 0) + 1;
        else if (action == 45861u && C01AmtHas("AlluringOrder"))
            c01AmtCounts["AlluringOrder"] = c01AmtCounts.GetValueOrDefault("AlluringOrder", 0) + 1;
        else if (action == 45866u && HasDaryaSurgingActive())
        {
            var key = C01AmtHas("SurgingCurrent2") ? "SurgingCurrent2" : "SurgingCurrent";
            c01AmtCounts[key] = c01AmtCounts.GetValueOrDefault(key, 0) + 1;
        }
        else if (action == 45868u && C01AmtHas("AquaBall"))
            c01AmtCounts["AquaBall"] = c01AmtCounts.GetValueOrDefault("AquaBall", 0) + 1;
        else if (action is 45839u or 45840u or 45841u or 45842u or 45843u && HasDaryaEchoedActive())
        {
            if (Now - daryaSerenadeLastVfx >= TimeSpan.FromSeconds(0.5))
            {
                if (daryaSerenadeVfxIndex < daryaSerenadeVfxOrder.Count)
                {
                    ++daryaSerenadeVfxIndex;
                    daryaSerenadeLastVfx = Now;
                    var key = C01AmtHas("EchoedSerenade2") ? "EchoedSerenade2" : "EchoedSerenade";
                    c01AmtCounts[key] = c01AmtCounts.GetValueOrDefault(key, 0) + 1;
                }
            }
        }
        else if (action is 45854u or 45855u && C01AmtHas("AquaSpear"))
        {
            daryaSpearTiles.Add((DaryaSpearCellCenter(caster.Actor.Position), Now));
            c01AmtCounts["AquaSpear"] = c01AmtCounts.GetValueOrDefault("AquaSpear", 0) + 1;
        }
        else if (action is 45863u or 45864u && C01AmtHas("CeaselessCurrent"))
        {
            c01AmtCounts["CeaselessCurrent"] = c01AmtCounts.GetValueOrDefault("CeaselessCurrent", 0) + 1;
            var threshold = MathF.Cos(0.1f);
            for (var i = 0; i < daryaExas.Count; ++i)
            {
                var line = daryaExas[i];
                if (MathF.Cos(line.Cast.Rotation - caster.Actor.Rotation) >= threshold)
                {
                    line.Cast = line.Cast with
                    {
                        Origin = line.Cast.Origin + line.Advance,
                        Activation = Now.AddSeconds(line.Interval),
                    };
                    --line.Left;
                    daryaExasDirty = true;
                    break;
                }
            }
        }
        else if (action == 45860u && C01AmtHas("CrossCurrent"))
        {
            c01AmtCounts["CrossCurrent"] = c01AmtCounts.GetValueOrDefault("CrossCurrent", 0) + 1;
            daryaCrossMask = 0;
        }
        else if (action == 47088u && C01AmtHas("HydrobulletStack"))
        {
            daryaHydroStackStacks.Clear();
            c01AmtCounts["HydrobulletStack"] = c01AmtCounts.GetValueOrDefault("HydrobulletStack", 0) + 1;
        }
    }

    private void UpdateC011Darya()
    {
        for (var i = daryaShackleDelays.Count - 1; i >= 0; --i)
            if (daryaShackleDelays[i].Activation.AddSeconds(1d) <= Now)
                daryaShackleDelays.RemoveAt(i);
        if (daryaExasDirty)
        {
            daryaExasDirty = false;
            daryaExaAoes.Clear();
            var rule = Definition.Rules.FirstOrDefault(r => r.Component == "CeaselessCurrent");
            if (rule != null)
            {
                for (var lineIdx = 0; lineIdx < daryaExas.Count; ++lineIdx)
                {
                    var line = daryaExas[lineIdx];
                    var limit = Math.Min(line.MaxShown, line.Left);
                    var pos = line.Cast.Origin;
                    var act = line.Cast.Activation > Now ? line.Cast.Activation : Now;
                    for (var i = 1; i < limit; ++i)
                    {
                        pos += line.Advance;
                        act = act.AddSeconds(line.Interval);
                        daryaExaAoes.Add(new(new(-line.Cast.Generation * 10 - i - 1, rule, Primary!,
                            DungeonEncounter.QuantizedDungeonPosition(pos) with { Y = 0f }, line.Cast.Rotation, act)
                        {
                            ShapeOverride = C011CeaselessRect,
                        }, false, true));
                    }
                }
                for (var lineIdx = 0; lineIdx < daryaExas.Count; ++lineIdx)
                {
                    var line = daryaExas[lineIdx];
                    if (line.Left != 0)
                        daryaExaAoes.Add(new(new(-line.Cast.Generation * 10 - 1, rule, Primary!,
                            DungeonEncounter.QuantizedDungeonPosition(line.Cast.Origin) with { Y = 0f }, line.Cast.Rotation, line.Cast.Activation)
                        {
                            ShapeOverride = C011CeaselessRect,
                        }, true, true));
                    else
                        daryaExaAoes.Add(new(new(-line.Cast.Generation * 10 - 1, rule, Primary!, default, 0f, default)
                        {
                            ShapeOverride = C011CeaselessRect,
                        }, true, true));
                }
            }
        }
    }

    private Vector3 DaryaSpearCellCenter(Vector3 pos)
    {
        const float cellSize = 8f;
        const int gridSize = 5;
        var startX = Center.X - gridSize * cellSize * 0.5f + cellSize * 0.5f;
        var startZ = Center.Z - gridSize * cellSize * 0.5f + cellSize * 0.5f;
        var x = Math.Clamp((int)MathF.Round((pos.X - startX) / cellSize), 0, gridSize - 1);
        var z = Math.Clamp((int)MathF.Round((pos.Z - startZ) / cellSize), 0, gridSize - 1);
        return new(startX + x * cellSize, 0f, startZ + z * cellSize);
    }

    private static Vector3 DaryaTileCenter(Vector3 pos)
    {
        var dx = MathF.Round((pos.X - 375f) / 8f) * 8f;
        var dz = MathF.Round((pos.Z - 530f) / 8f) * 8f;
        return new(375f + dx, 0f, 530f + dz);
    }

    private static (string Name, uint Oid, GeometryTemplate Shape)? DaryaSerenadeInfo(uint vfxId) => vfxId switch
    {
        2741u => ("horse", 0x4A9Au, C011EchoRect),
        2746u => ("bird", 0x4A9Eu, C011EchoBirdCone),
        2744u => ("crab", 0x4A9Cu, C011EchoRect),
        2745u => ("bomb", 0x4A9Du, C011EchoBombCone),
        2743u => ("turtle", 0x4A9Bu, C011EchoRect),
        _ => null,
    };

    private IEnumerable<BozjaAoe> C011DaryaVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "SurgingCurrent" or "SurgingCurrent2":
            {
                var maxShow = rule.Component == "SurgingCurrent2" ? 2 : 4;
                var shown = 0;
                foreach (var c in daryaSurgingCasts.OrderBy(c => c.Activation).Take(maxShow))
                {
                    yield return new(c with { ShapeOverride = C011SurgingCone }, shown < 2, shown < 2);
                    ++shown;
                }
                break;
            }
            case "AquaBall":
                foreach (var c in daryaAquaBallCasts)
                    yield return new(c, false, true);
                break;
            case "EchoedSerenade" or "EchoedSerenade2":
            {
                var maxShow = rule.Component == "EchoedSerenade2" ? 1 : 2;
                var show = 0;
                foreach (var vfx in daryaSerenadeVfxOrder.Skip(daryaSerenadeVfxIndex).Take(maxShow))
                {
                    if (DaryaSerenadeInfo(vfx) is not { } info)
                        continue;
                    foreach (var add in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == info.Oid))
                        yield return new(new(-add.BirthOrder, rule, add, add.Actor.Position with { Y = 0f },
                            add.Actor.Rotation, default) { ShapeOverride = info.Shape }, show == 0, show == 0);
                    ++show;
                }
                break;
            }
            case "SwimmingInTheAir":
                for (var i = 0; i < daryaSwimmingOrbs.Count; ++i)
                    yield return new(new(-i - 1, rule, Primary!, daryaSwimmingOrbs[i], 0f, default)
                    {
                        ShapeOverride = C011SwimmingCircle,
                    }, false, true);
                break;
            case "SunkenTreasure" or "SunkenTreasure2":
            {
                var maxShow = rule.Component == "SunkenTreasure2" ? 6 : 5;
                foreach (var obj in daryaTreasureObjects.Take(maxShow))
                {
                    var shape = obj.Actor.Oid == 0x1EBF1Cu ? C011TreasureCircle : C011TreasureDonut;
                    yield return new(new(-obj.BirthOrder, rule, obj, obj.Actor.Position with { Y = 0f }, 0f, default)
                    {
                        ShapeOverride = shape,
                    }, false, true);
                }
                break;
            }
            case "AquaSpear":
                for (var i = 0; i < daryaSpearTiles.Count; ++i)
                    yield return new(new(-i - 1, rule, Primary!, daryaSpearTiles[i].Pos, 0f, daryaSpearTiles[i].Activation)
                    {
                        ShapeOverride = C011SpearRect,
                    }, true, true);
                break;
            case "CeaselessCurrent":
                foreach (var aoe in daryaExaAoes)
                    yield return aoe;
                break;
            case "CrossCurrent":
                if (viewer != null)
                    foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64 && (daryaCrossMask & (1UL << pm.Slot)) != 0).OrderBy(pm => pm.Slot))
                        if (Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer))
                            yield return new(new(-a.BirthOrder, rule, a, DaryaTileCenter(a.Actor.Position), 0f, daryaCrossActivation)
                            {
                                ShapeOverride = C011CrossShape,
                            }, false, true);
                break;
        }
    }

    internal IEnumerable<Vector3> C011DaryaSpearGridCenters(BozjaRule rule)
    {
        if (!IsC01AmtDarya || !Active || rule.Component != "AquaSpear" || !C01AmtHas("AquaSpear"))
            yield break;
        const float cellSize = 8f;
        const int gridSize = 5;
        var startX = Center.X - gridSize * cellSize * 0.5f + cellSize * 0.5f;
        var startZ = Center.Z - gridSize * cellSize * 0.5f + cellSize * 0.5f;
        for (var iz = 0; iz < gridSize; ++iz)
            for (var ix = 0; ix < gridSize; ++ix)
                yield return new(startX + ix * cellSize, 0f, startZ + iz * cellSize);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> C011DaryaMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AmtDarya || !Active || rule.Component != "AlluringOrderForcedMarch"
            || !C01AmtHas("AlluringOrderForcedMarch")
            || !c011DaryaMarch.TryGetValue(viewer.Actor.Id, out var march))
            yield break;
        foreach (var m in march.Movements(viewer.Actor.Position with { Y = 0f }, viewer.Actor.Rotation, Now))
            yield return m;
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> C011DaryaShackleLines(BozjaActor viewer)
    {
        if (!IsC01AmtDarya || !Active || !C01AmtHas("SeaShackles") || daryaShackleBaits.Count <= 1)
            yield break;
        foreach (var (source, target, _) in daryaShackleBaits)
        {
            if (!ReferenceEquals(source, viewer) && !ReferenceEquals(target, viewer))
                continue;
            var match = daryaShackleTethers.FirstOrDefault(t => ReferenceEquals(t.Actor, target));
            if (match.Actor == null)
                match = daryaShackleTethers.FirstOrDefault(t => ReferenceEquals(t.Actor, source));
            yield return (source.Actor.Position, target.Actor.Position, match.TetherId == 3u);
        }
    }

    internal IEnumerable<(Vector3 Center, float Radius, bool Safe)> C011DaryaOutlines(BozjaActor viewer)
    {
        if (!IsC01AmtDarya || !Active)
            yield break;
        if (C01AmtHas("Hydrobullet"))
            foreach (var (_, tgt, _) in daryaHydrobulletSpreads)
                if (!tgt.Actor.Dead)
                    yield return (DungeonEncounter.QuantizedDungeonPosition(tgt.Actor.Position), 15f, false);
        if (C01AmtHas("Tidalspout"))
            foreach (var (tgt, _) in daryaTidalspoutStacks)
                if (!tgt.Actor.Dead)
                    yield return (DungeonEncounter.QuantizedDungeonPosition(tgt.Actor.Position), 6f, !ReferenceEquals(tgt, viewer));
        if (C01AmtHas("HydrobulletStack"))
            foreach (var (tgt, _) in daryaHydroStackStacks)
                if (!tgt.Actor.Dead)
                    yield return (DungeonEncounter.QuantizedDungeonPosition(tgt.Actor.Position), 15f, !ReferenceEquals(tgt, viewer));
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> C011DaryaPriorityPlayers(BozjaActor viewer)
    {
        if (!IsC01AmtDarya || !Active || !C01AmtHas("SeaShackles") || daryaShackleBaits.Count <= 1)
            yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false } actor
                || ReferenceEquals(actor, viewer))
                continue;
            if (daryaShackleBaits.Any(b => (ReferenceEquals(b.Source, viewer) && ReferenceEquals(b.Target, actor))
                || (ReferenceEquals(b.Source, actor) && ReferenceEquals(b.Target, viewer))))
                yield return (member.Slot, actor);
        }
    }

    private IEnumerable<string> C011DaryaGlobalHints(BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        if (rule.Component == "PiercingPlunge" && daryaRaidwideCast != null)
            yield return "Raidwide";
        else if (rule.Component == "AlluringOrder" && daryaAlluringOrderCast != null)
            yield return "Raidwide";
        else if (rule.Component is "EchoedSerenade" or "EchoedSerenade2")
        {
            if (daryaSerenadeVfxOrder.Count == 0)
                yield return "Order: ????";
            else
                yield return "Order: " + string.Join(", ", daryaSerenadeVfxOrder.Skip(daryaSerenadeVfxIndex)
                    .Select(v => DaryaSerenadeInfo(v)?.Name ?? ""));
        }
    }

    private IEnumerable<BozjaHint> C011DaryaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "Hydrobullet":
            {
                var spreads = daryaHydrobulletSpreads.Select(s => (s.Target, s.Activation)).ToList();
                foreach (var h in UniformStackSpreadHints(viewer, [], spreads, 0f, 15f))
                    yield return h;
                break;
            }
            case "AlluringOrderForcedMarch":
            {
                var moves = C011DaryaMovements(viewer, rule).ToArray();
                if (moves.Length > 0 && moves[^1].From != moves[^1].To && !Arena.Contains(moves[^1].To, 0f))
                    yield return new("Aim for safe spot!");
                break;
            }
            case "Tidalspout":
                foreach (var h in UniformStackSpreadHints(viewer, daryaTidalspoutStacks, [], 6f, 0f))
                    yield return h;
                break;
            case "HydrobulletStack":
                foreach (var h in C011DaryaMinOneStackHints(viewer, daryaHydroStackStacks, 15f))
                    yield return h;
                break;
            case "SeaShackles":
                if (daryaShackleBaits.Count <= 1)
                    yield break;
                var bait = daryaShackleBaits.FirstOrDefault(b => ReferenceEquals(b.Source, viewer) || ReferenceEquals(b.Target, viewer));
                if (bait.Target == null || bait.Source == null)
                    yield break;
                var partner = ReferenceEquals(bait.Target, viewer) ? bait.Source : bait.Target;
                var tether = daryaShackleTethers.FirstOrDefault(t => ReferenceEquals(t.Actor, viewer) || ReferenceEquals(t.Actor, partner));
                if (tether.TetherId == 3u) yield return new("Tether distance is correct");
                else if (tether.TetherId == 129u) yield return new("Move closer to tether partner!");
                else if (tether.TetherId == 130u) yield return new("Move away from tether partner!");
                break;
        }
    }

    private IEnumerable<BozjaHint> C011DaryaMinOneStackHints(BozjaActor viewer, List<(BozjaActor Target, DateTime Activation)> stacks, float radius)
    {
        var activeStacks = stacks.Where(s => !s.Target.Actor.Dead).ToArray();
        if (activeStacks.Length == 0)
            yield break;
        var rSq = radius * radius;
        if (activeStacks.Any(s => ReferenceEquals(s.Target, viewer)))
        {
            var stackedWithOther = false;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position);
            foreach (var pm in Party.Where(p => p.Slot is >= 0 and < 64))
                if (Actors.TryGetValue(pm.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer)
                    && DistanceSquared(a.Actor.Position, tPos) <= rSq && activeStacks.Any(s => ReferenceEquals(s.Target, a)))
                    stackedWithOther = true;
            yield return new("Stack!", stackedWithOther);
            yield break;
        }
        var numParticipating = activeStacks.Count(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)) <= rSq);
        if (numParticipating > 1) yield return new("Stack!");
        else if (numParticipating == 1) yield return new("Stack!", false);
        else yield return new("Stack!");
    }

    private IEnumerable<BozjaZone> C011DaryaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "SurgingCurrent" or "SurgingCurrent2":
            case "EchoedSerenade" or "EchoedSerenade2":
            case "SwimmingInTheAir":
            case "SunkenTreasure" or "SunkenTreasure2":
            case "AquaSpear":
            case "CeaselessCurrent":
            case "CrossCurrent":
            case "AquaBall":
            {
                var i = 0;
                foreach (var aoe in C011DaryaVisible(viewer, rule).Where(a => a.Risky))
                    yield return new($"c011darya/{rule.Component}/{i++}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
            case "Hydrobullet":
            {
                var spreads = daryaHydrobulletSpreads.Select(s => (s.Target, s.Activation)).ToList();
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, [], spreads, 0f, C011HydroNavCircle))
                    yield return z;
                break;
            }
            case "Tidalspout":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, daryaTidalspoutStacks, [], 6f, null))
                    yield return z;
                break;
            case "HydrobulletStack":
                foreach (var z in C011DaryaMinOneStackNavigation(viewer, rule.Component, daryaHydroStackStacks, 15f))
                    yield return z;
                break;
            case "SeaShackles":
            {
                var i = 0;
                foreach (var (source, target, act) in daryaShackleBaits)
                    if (!source.Actor.Dead && ReferenceEquals(target, viewer))
                        yield return new($"c011darya/shackle/{i++}", rule.Component, act, C011ShackleCircle, source.Actor.Position, 0f);
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> C011DaryaMinOneStackNavigation(BozjaActor viewer, string component,
        List<(BozjaActor Target, DateTime Activation)> stacks, float radius)
    {
        var activeStacks = stacks.Where(s => !s.Target.Actor.Dead).ToArray();
        if (activeStacks.Length == 0)
            yield break;
        var members = Party.Where(p => p.Slot is >= 0 and < 64)
            .OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Actor.Dead: false })
            .Cast<BozjaActor>()
            .ToArray();
        if (members.Length < 2)
            yield break;
        var isTarget = activeStacks.Any(s => ReferenceEquals(s.Target, viewer));
        if (isTarget)
        {
            var candidates = members.Where(a => !ReferenceEquals(a, viewer) && !activeStacks.Any(s => ReferenceEquals(s.Target, a)))
                .Select(a => a.Actor.Position).ToArray();
            if (candidates.Length > 0)
                yield return new($"c011/uss/{component}/stacktarget", component, activeStacks[0].Activation, null, default, 0f, candidates, JoinRadius: radius * 0.5f);
            yield break;
        }
        var joinCenters = activeStacks.Select(s => DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)).ToArray();
        if (joinCenters.Length > 0)
            yield return new($"c011/uss/{component}/join", component, activeStacks[0].Activation, null, default, 0f, joinCenters, JoinRadius: radius, ExclusiveJoin: true);
    }

    private IEnumerable<BozjaDamage> C011DaryaDamage(BozjaRule rule)
    {
        if (!C01AmtHas(rule.Component))
            yield break;
        if (rule.Component == "PiercingPlunge" && daryaRaidwideCast != null)
            yield return new(PartyMask(_ => true), daryaRaidwideCast.Activation, "Raidwide");
        else if (rule.Component == "AlluringOrder" && daryaAlluringOrderCast != null)
            yield return new(PartyMask(_ => true), daryaAlluringOrderCast.Activation, "Raidwide");
        else if (rule.Component is "Tidalspout" or "HydrobulletStack" or "Hydrobullet")
        {
            // SpreadFromCastTargets sets raidwideOnResolve=false; StatusStackSpread/UniformStackSpread without forbidden players omit Shared PredictedDamage
            yield break;
        }
    }
}
