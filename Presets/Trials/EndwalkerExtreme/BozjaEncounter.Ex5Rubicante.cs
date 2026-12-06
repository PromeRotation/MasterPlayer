using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly List<EwExSpreadEntry> ex5ShatteringBossSpreads = [];
    private readonly List<EwExSpreadEntry> ex5SpikeSpreads = [];
    private readonly List<EwExStackEntry> ex5FourfoldStacks = [];
    private readonly List<EwExStackEntry> ex5TwinfoldStacks = [];
    private readonly List<EwExSpreadEntry> ex5InfernoSpreads = [];
    private readonly List<EwExStackEntry> ex5ImmolationStacks = [];
    private readonly List<EwExSpreadEntry> ex5ImmolationSpreads = [];

    private int ex5OrdealDirInner;
    private int ex5OrdealDirInnerExtra;
    private int ex5OrdealMidIncrement;
    private int ex5OrdealMidDecrement;
    private int ex5OrdealRotationOuter;
    private readonly int[] ex5OrdealSymbols = new int[8]; // 0=Unknown, 1=Tri, 2=Sq
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ex5OrdealAoes = [];

    private readonly List<(BozjaActor Caster, DateTime Activation)> ex5ArchInfernoCasts = [];
    private readonly List<(Vector3 Pos, DateTime Activation)> ex5ArchInfernoEvents = [];

    private readonly List<(BozjaActor Player, BozjaActor Enemy)> ex5ShatteringAddTethers = [];
    private ulong ex5ShatteringAddTetheredMask;
    private DateTime ex5ShatteringAddActivation;

    private readonly List<EwExBait> ex5GhastlyWindBaits = [];
    private DateTime ex5GhastlyWindActivation;

    private readonly List<EwExStackEntry> ex5WeltsStacks = [];
    private readonly List<EwExSpreadEntry> ex5WeltsSpreads = [];
    private int ex5WeltsNext; // 0=StackFlare, 1=Spreads, 2=Done

    private float ex5FlamerakeOffset;
    private DateTime ex5FlamerakeActivation;

    private readonly List<EwExBait> ex5ScaldingFirstBaits = [];
    private readonly List<EwExBait> ex5DualfireBaits = [];
    private readonly int[] ex5ClawOrder = new int[64];
    private ulong ex5ClawTethers;
    private readonly List<EwExBait> ex5ClawBaits = [];

    internal int Ex5WeltsNext => ex5WeltsNext;
    internal bool Ex5GreaterFlamesentAny => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x3D91u && !a.Actor.Dead && a.Actor.Targetable);
    internal bool Ex5ArchInfernoSpreadStackActive => ex5SpikeSpreads.Count > 0 || ex5FourfoldStacks.Count > 0 || ex5TwinfoldStacks.Count > 0;
    internal bool Ex5InfernoSpreadActive => ex5InfernoSpreads.Count > 0;
    internal bool Ex5ImmolationAnyFinished => EwExCount("PartialTotalImmolationFinished") > 0;

    private static readonly GeometryTemplate Ex5OrdealTri = new FanTemplate(60f, 60f * (MathF.PI / 180f));
    private static readonly GeometryTemplate Ex5OrdealSq = RayRectangleTemplate.Symmetric(80f, 20f);
    private static readonly GeometryTemplate Ex5FlamerakeCross = new DungeonCrossTemplate(20f, 6f);
    private static readonly GeometryTemplate Ex5FlamerakeRect = RayRectangleTemplate.Symmetric(40f, 8f);
    private static readonly GeometryTemplate Ex5GhastlyWindShape = new FanTemplate(40f, 30f * (MathF.PI / 180f));
    private static readonly GeometryTemplate Ex5ScaldingFirstShape = RayRectangleTemplate.Symmetric(6f, 40f);
    private static readonly GeometryTemplate Ex5DualfireShape = new FanTemplate(60f, 120f * (MathF.PI / 180f));
    private static readonly GeometryTemplate Ex5ClawShape = new FanTemplate(20f, 90f * (MathF.PI / 180f));

    private void ClearEwEx5()
    {
        ex5ShatteringBossSpreads.Clear();
        ex5SpikeSpreads.Clear();
        ex5FourfoldStacks.Clear();
        ex5TwinfoldStacks.Clear();
        ex5InfernoSpreads.Clear();
        ex5ImmolationStacks.Clear();
        ex5ImmolationSpreads.Clear();
        ClearEx5Ordeal();
        ex5ArchInfernoCasts.Clear();
        ex5ArchInfernoEvents.Clear();
        ex5ShatteringAddTethers.Clear();
        ex5ShatteringAddTetheredMask = 0;
        ex5ShatteringAddActivation = default;
        ex5GhastlyWindBaits.Clear();
        ex5GhastlyWindActivation = default;
        ex5WeltsStacks.Clear();
        ex5WeltsSpreads.Clear();
        ex5WeltsNext = 0;
        ex5FlamerakeOffset = 0f;
        ex5FlamerakeActivation = default;
        ex5ScaldingFirstBaits.Clear();
        ex5DualfireBaits.Clear();
        Array.Clear(ex5ClawOrder);
        ex5ClawTethers = 0;
        ex5ClawBaits.Clear();
    }

    private void ClearEx5Ordeal()
    {
        ex5OrdealDirInner = 0;
        ex5OrdealDirInnerExtra = 0;
        ex5OrdealMidIncrement = 0;
        ex5OrdealMidDecrement = 0;
        ex5OrdealRotationOuter = 0;
        Array.Clear(ex5OrdealSymbols);
        ex5OrdealAoes.Clear();
    }

    private void ClearEwEx5Rule(string name)
    {
        switch (name)
        {
            case "ShatteringHeatBoss": ex5ShatteringBossSpreads.Clear(); break;
            case "OrdealOfPurgation": ClearEx5Ordeal(); break;
            case "ArchInferno": ex5ArchInfernoCasts.Clear(); ex5ArchInfernoEvents.Clear(); break;
            case "SpikeOfFlame": ex5SpikeSpreads.Clear(); break;
            case "FourfoldFlame": ex5FourfoldStacks.Clear(); break;
            case "TwinfoldFlame": ex5TwinfoldStacks.Clear(); break;
            case "ShatteringHeatAdd":
                ex5ShatteringAddTethers.Clear();
                ex5ShatteringAddTetheredMask = 0;
                ex5ShatteringAddActivation = default;
                break;
            case "GhastlyWind": ex5GhastlyWindBaits.Clear(); ex5GhastlyWindActivation = default; break;
            case "Welts": ex5WeltsStacks.Clear(); ex5WeltsSpreads.Clear(); ex5WeltsNext = 0; break;
            case "Flamerake": ex5FlamerakeOffset = 0f; ex5FlamerakeActivation = default; break;
            case "InfernoSpread": ex5InfernoSpreads.Clear(); break;
            case "ScaldingFleetFirst": ex5ScaldingFirstBaits.Clear(); break;
            case "PartialTotalImmolation":
                ex5ImmolationStacks.Clear();
                ex5ImmolationSpreads.Clear();
                ewExCounts.Remove("PartialTotalImmolationFinished");
                break;
            case "Dualfire": ex5DualfireBaits.Clear(); break;
            case "FlamespireClaw":
                Array.Clear(ex5ClawOrder);
                ex5ClawTethers = 0;
                ex5ClawBaits.Clear();
                break;
        }
    }

    private void UpdateEwEx5()
    {
        if (EndwalkerExtremePhase == 0 && (Primary!.Actor.Dead || Primary.Cast?.ActionId == 32006u))
        {
            TransitionEwExPhase(1);
            return;
        }
        if (EwExHas("ArchInferno") && ex5ArchInfernoEvents.Count != 0 && Primary?.Cast?.ActionId == 31993u)
        {
            for (var i = 0; i < ex5ArchInfernoEvents.Count; ++i)
            {
                if (SbExInCircle(ex5ArchInfernoEvents[i].Pos, Primary.Actor.Position, 2f))
                {
                    ex5ArchInfernoEvents.RemoveAt(i);
                    break;
                }
            }
        }
    }

    private void EwEx5ActorCreated(BozjaActor actor) { }

    private void ReplayEwEx5Rule(BozjaRule rule)
    {
        if (rule.Component == "ScaldingFleetFirst" && Primary != null)
        {
            ex5ScaldingFirstBaits.Clear();
            foreach (var (_, p) in SbExLivingParty())
                ex5ScaldingFirstBaits.Add(new(Primary, p, Ex5ScaldingFirstShape, default));
        }
        else if (rule.Component == "OrdealOfPurgation")
        {
            if (Primary?.Cast is { ActionId: 33001u } && ex5OrdealAoes.Count == 0)
                StartEwEx5Rule(Primary, rule);
        }
    }

    private void EwEx5PlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (!EwExHas("OrdealOfPurgation") || id != 0x11D1) return;
        var sym = actor.Actor.Oid switch
        {
            0x3D8Fu => 1,
            0x3D90u => 2,
            _ => 0,
        };
        if (sym != 0)
            ex5OrdealSymbols[Ex5AngleToDirIndex(actor.Actor.Rotation)] = sym;
    }

    private void EwEx5MapEffect(byte index, uint state)
    {
        if (EwExHas("OrdealOfPurgation"))
        {
            var dir = state switch
            {
                0x00020001u => -1,
                0x00200010u => +1,
                _ => 0,
            };
            if (dir != 0)
            {
                switch (index)
                {
                    case 1:
                        ex5OrdealDirInner = (ex5OrdealDirInner + dir) & 7;
                        ex5OrdealDirInnerExtra = (ex5OrdealDirInnerExtra + dir) & 7;
                        break;
                    case 2:
                        ex5OrdealMidIncrement = (ex5OrdealMidIncrement + dir) & 7;
                        ex5OrdealMidDecrement = (ex5OrdealMidDecrement + dir) & 7;
                        break;
                    case 3:
                        ex5OrdealRotationOuter = dir;
                        break;
                }
            }
        }
        if (EwExHas("Flamerake") && index == 4)
        {
            var act = Now.AddSeconds(8.5d);
            switch (state)
            {
                case 0x00010001u:
                case 0x00100010u:
                    ex5FlamerakeOffset = 45f * (MathF.PI / 180f);
                    ex5FlamerakeActivation = act;
                    break;
                case 0x00200020u:
                case 0x00800080u:
                    ex5FlamerakeOffset = 0f;
                    ex5FlamerakeActivation = act;
                    break;
            }
        }
    }

    private void EwEx5Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!gain) return;
        if (status.Id == 2056u && (onlyRule == null || onlyRule.Component == "OrdealOfPurgation") && EwExHas("OrdealOfPurgation"))
        {
            var rot = actor.Actor.Rotation;
            if (actor.Actor.Oid == 0x3D95u)
            {
                ex5OrdealDirInner = Ex5AngleToDirIndex(rot);
                ex5OrdealDirInnerExtra = status.Param switch
                {
                    0x21F => Ex5AngleToDirIndex(rot - 90f * (MathF.PI / 180f)),
                    0x220 => Ex5AngleToDirIndex(rot + MathF.PI),
                    _ => ex5OrdealDirInner,
                };
            }
            else if (actor.Actor.Oid == 0x3D96u)
            {
                ex5OrdealMidIncrement = Ex5AngleToDirIndex(rot - 135f * (MathF.PI / 180f));
                ex5OrdealMidDecrement = Ex5AngleToDirIndex(rot + 135f * (MathF.PI / 180f));
            }
        }
        if ((onlyRule == null || onlyRule.Component == "Welts") && EwExHas("Welts"))
        {
            if (status.Id == 3483u)
                ex5WeltsSpreads.Add(new(actor, 15f, default));
            else if (status.Id == 3484u)
                ex5WeltsStacks.Add(new(actor, 6f, default, 4, 4, 0));
        }
    }

    private void EwEx5Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (tether.Id == 84u && (onlyRule == null || onlyRule.Component == "ShatteringHeatAdd") && EwExHas("ShatteringHeatAdd"))
        {
            var targetActor = Actors.GetValueOrDefault(tether.Target);
            if (targetActor == null) return;
            var isSourceParty = SbExSlot(source) >= 0;
            var (player, enemy) = isSourceParty ? (source, targetActor) : (targetActor, source);
            var pSlot = SbExSlot(player);
            if (pSlot < 0) return;
            if (lost)
            {
                ex5ShatteringAddTethers.RemoveAll(t => ReferenceEquals(t.Player, player) && ReferenceEquals(t.Enemy, enemy));
                ex5ShatteringAddTetheredMask &= ~(1UL << pSlot);
            }
            else
            {
                ex5ShatteringAddTethers.Add((player, enemy));
                ex5ShatteringAddTetheredMask |= 1UL << pSlot;
                if (ex5ShatteringAddActivation == default)
                    ex5ShatteringAddActivation = Now;
            }
        }
        else if (tether.Id == 192u && (onlyRule == null || onlyRule.Component == "GhastlyWind") && EwExHas("GhastlyWind"))
        {
            var targetActor = Actors.GetValueOrDefault(tether.Target);
            if (targetActor == null) return;
            var isSourceParty = SbExSlot(source) >= 0;
            var (player, enemy) = isSourceParty ? (source, targetActor) : (targetActor, source);
            if (lost)
            {
                ex5GhastlyWindBaits.RemoveAll(b => ReferenceEquals(b.Source, enemy) && ReferenceEquals(b.Target, player));
            }
            else
            {
                if (ex5GhastlyWindActivation == default)
                    ex5GhastlyWindActivation = Now;
                ex5GhastlyWindBaits.Add(new(enemy, player, Ex5GhastlyWindShape, ex5GhastlyWindActivation));
            }
        }
        else if (tether.Id == 89u && (onlyRule == null || onlyRule.Component == "FlamespireClaw") && EwExHas("FlamespireClaw"))
        {
            var slot = SbExSlot(source);
            if (slot >= 0)
            {
                if (lost) ex5ClawTethers &= ~(1UL << slot);
                else ex5ClawTethers |= 1UL << slot;
            }
        }
    }

    private void EwEx5Icon(BozjaActor actor, uint icon)
    {
        if (icon == 230u && EwExHas("Dualfire") && Primary != null)
        {
            ex5DualfireBaits.Add(new(Primary, actor, Ex5DualfireShape, default));
        }
        else if (icon is >= 79u and <= 86u && EwExHas("FlamespireClaw") && Primary != null)
        {
            var slot = SbExSlot(actor);
            var order = (int)icon - 79 + 1;
            if (slot is >= 0 and < 64) ex5ClawOrder[slot] = order;
            if (order == 1) ex5ClawBaits.Add(new(Primary, actor, Ex5ClawShape, default));
        }
    }

    private static int Ex5AngleToDirIndex(float rotationRad)
    {
        var deg = rotationRad * (180f / MathF.PI);
        return ((int)Math.Round(deg / 45f) + 4) & 7;
    }

    private bool StartEwEx5Rule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "ShatteringHeatBoss":
                if (cast.ActionId == 32045u && Actors.GetValueOrDefault(cast.TargetId) is { } shTarget)
                    ex5ShatteringBossSpreads.Add(new(shTarget, 4f, AllianceRaidwideActivation(actor)));
                return true;
            case "OrdealOfPurgation":
                if (cast.ActionId == 33001u)
                {
                    var act = AllianceRaidwideActivation(actor);
                    AddOrdealAoe(ex5OrdealDirInner, act);
                    if (ex5OrdealDirInnerExtra != ex5OrdealDirInner)
                        AddOrdealAoe(ex5OrdealDirInnerExtra, act);
                }
                return true;
            case "ArchInferno":
                if (cast.ActionId == 31993u)
                    ex5ArchInfernoCasts.Add((actor, AllianceRaidwideActivation(actor)));
                return true;
            case "SpikeOfFlame":
                if (cast.ActionId == 32002u && Actors.GetValueOrDefault(cast.TargetId) is { } spTarget)
                    ex5SpikeSpreads.Add(new(spTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "FourfoldFlame":
                if (cast.ActionId == 32003u && Actors.GetValueOrDefault(cast.TargetId) is { } ffTarget)
                    ex5FourfoldStacks.Add(new(ffTarget, 6f, AllianceRaidwideActivation(actor), 4, 4, 0));
                return true;
            case "TwinfoldFlame":
                if (cast.ActionId == 32004u && Actors.GetValueOrDefault(cast.TargetId) is { } tfTarget)
                    ex5TwinfoldStacks.Add(new(tfTarget, 4f, AllianceRaidwideActivation(actor), 2, 2, 0));
                return true;
            case "InfernoSpread":
                if (cast.ActionId == 32016u && Actors.GetValueOrDefault(cast.TargetId) is { } isTarget)
                    ex5InfernoSpreads.Add(new(isTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "PartialTotalImmolation":
            {
                var act = AllianceRaidwideActivation(actor);
                if (cast.ActionId == 32035u && Actors.GetValueOrDefault(cast.TargetId) is { } piStack)
                    ex5ImmolationStacks.Add(new(piStack, 6f, act, 8, 8, 0));
                else if (cast.ActionId == 32034u && Actors.GetValueOrDefault(cast.TargetId) is { } piSpread)
                    ex5ImmolationSpreads.Add(new(piSpread, 5f, act));
                return true;
            }
            case "Flamerake":
                return true;
            case "InfernoDevilFirst":
            case "InfernoDevilRest":
            case "Conflagration":
            case "GhastlyFlame":
            case "ScaldingSignal":
            case "ScaldingRing":
            case "SweepingImmolation":
            case "ScaldingFleetSecond":
            {
                var shape = Ex5SimpleShape(cast.ActionId);
                if (shape != null)
                    Casts.Add(EwExMakeCast(rule, actor, shape, cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            }
        }
        return false;

        void AddOrdealAoe(int idx, DateTime act)
        {
            if (idx == ex5OrdealMidIncrement) idx = (idx + 1) & 7;
            else if (idx == ex5OrdealMidDecrement) idx = (idx - 1) & 7;
            var sym = ex5OrdealSymbols[(idx - ex5OrdealRotationOuter) & 7];
            var shape = sym switch { 1 => Ex5OrdealTri, 2 => Ex5OrdealSq, _ => null };
            if (shape == null) return;
            var dirRad = (idx - 4) * 45f * (MathF.PI / 180f);
            var (sin, cos) = EwExDir(dirRad);
            var origin = SbExQuantized(EndwalkerExtremeCatalog.ArenaCenter + new Vector3(20f * sin, 0f, 20f * cos));
            ex5OrdealAoes.Add((shape, origin, dirRad + MathF.PI, act));
        }
    }

    private static GeometryTemplate? Ex5SimpleShape(uint aid) => aid switch
    {
        31995u or 31996u => new CircleTemplate(10f),
        31997u => RayRectangleTemplate.Symmetric(10f, 40f),
        32013u => new CircleTemplate(5f),
        32036u => new CircleTemplate(10f),
        32037u => new DonutTemplate(10f, 20f),
        32032u or 32033u => new FanTemplate(20f, MathF.PI),
        32039u => RayRectangleTemplate.Symmetric(6f, 60f),
        _ => null,
    };

    private bool FinishEwEx5Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ShatteringHeatBoss":
                ex5ShatteringBossSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "OrdealOfPurgation":
                return true;
            case "ArchInferno":
                if (spell.ActionId == 31993u)
                    ex5ArchInfernoCasts.RemoveAll(c => c.Caster.Actor.Id == actor.Actor.Id);
                return true;
            case "SpikeOfFlame":
                ex5SpikeSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "FourfoldFlame":
                ex5FourfoldStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "TwinfoldFlame":
                ex5TwinfoldStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "InfernoSpread":
                ex5InfernoSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "PartialTotalImmolation":
                if (spell.ActionId == 32035u)
                {
                    if (ex5ImmolationStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId) > 0)
                        IncEwExCount("PartialTotalImmolationFinished");
                }
                else if (spell.ActionId == 32034u)
                {
                    if (ex5ImmolationSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId) > 0)
                        IncEwExCount("PartialTotalImmolationFinished");
                }
                return true;
            case "Flamerake":
                return true;
        }
        return false;
    }

    private void EwEx5Effect(BozjaActor caster, uint action, ulong target)
    {
        switch (action)
        {
            case 31983u or 31984u when EwExHas("OrdealOfPurgation"): IncEwExCount("OrdealOfPurgation"); break;
            case 31993u when EwExHas("ArchInferno"):
                var targetActor = Actors.GetValueOrDefault(target);
                ex5ArchInfernoEvents.Add((targetActor?.Actor.Position ?? caster.Actor.Position, Now));
                IncEwExCount("ArchInferno");
                break;
            case 31995u when EwExHas("InfernoDevilFirst"): IncEwExCount("InfernoDevilFirst"); break;
            case 31996u when EwExHas("InfernoDevilRest"): IncEwExCount("InfernoDevilRest"); break;
            case 31997u when EwExHas("Conflagration"): IncEwExCount("Conflagration"); break;
            case 31999u when EwExHas("RadialFlagration"): IncEwExCount("RadialFlagration"); break;
            case 32009u when EwExHas("GhastlyTorch"): IncEwExCount("GhastlyTorch"); break;
            case 32010u when EwExHas("ShatteringHeatAdd"):
                IncEwExCount("ShatteringHeatAdd");
                ex5ShatteringAddActivation = default;
                break;
            case 32011u when EwExHas("GhastlyWind"):
                IncEwExCount("GhastlyWind");
                ex5GhastlyWindActivation = default;
                break;
            case 32013u when EwExHas("GhastlyFlame"): IncEwExCount("GhastlyFlame"); break;
            case 32007u when EwExHas("BlazingRapture"): IncEwExCount("BlazingRapture"); break;
            case 32021u when EwExHas("Welts"):
                ex5WeltsNext = 1;
                ex5WeltsStacks.Clear();
                ex5WeltsSpreads.Clear();
                foreach (var (_, p) in SbExLivingParty(true))
                    ex5WeltsSpreads.Add(new(p, 6f, default));
                break;
            case 32022u when EwExHas("Welts"):
                ex5WeltsNext = 2;
                ex5WeltsSpreads.Clear();
                break;
            case 32025u or 32027u when EwExHas("Flamerake"):
                if (EwExCount("Flamerake") == 0) { IncEwExCount("Flamerake"); ex5FlamerakeActivation = Now.AddSeconds(2.1d); }
                break;
            case 32028u or 32030u when EwExHas("Flamerake"):
                if (EwExCount("Flamerake") == 1) { IncEwExCount("Flamerake"); ex5FlamerakeActivation = Now.AddSeconds(2.5d); }
                break;
            case 32029u or 32031u when EwExHas("Flamerake"):
                if (EwExCount("Flamerake") == 2) { IncEwExCount("Flamerake"); ex5FlamerakeActivation = default; }
                break;
            case 32036u when EwExHas("ScaldingSignal"): IncEwExCount("ScaldingSignal"); break;
            case 32037u when EwExHas("ScaldingRing"): IncEwExCount("ScaldingRing"); break;
            case 32038u when EwExHas("ScaldingFleetFirst"): IncEwExCount("ScaldingFleetFirst"); break;
            case 32039u when EwExHas("ScaldingFleetSecond"): IncEwExCount("ScaldingFleetSecond"); break;
            case 32047u when EwExHas("Dualfire"): IncEwExCount("Dualfire"); break;
            case 32371u when EwExHas("FlamespireClaw"):
                IncEwExCount("FlamespireClaw");
                ex5ClawBaits.Clear();
                var nextOrder = EwExCount("FlamespireClaw") + 1;
                var nextSlot = Array.IndexOf(ex5ClawOrder, nextOrder);
                if (nextSlot is >= 0 and < 64 && Primary != null
                    && Party.FirstOrDefault(p => p.Slot == nextSlot) is { } pm
                    && Actors.GetValueOrDefault(pm.EntityId) is { } nextTarget)
                    ex5ClawBaits.Add(new(Primary, nextTarget, Ex5ClawShape, default));
                break;
        }
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> Ex5FlamerakeAoes()
    {
        if (ex5FlamerakeActivation == default) yield break;
        var num = EwExCount("Flamerake");
        if (num == 0)
        {
            yield return (Ex5FlamerakeCross, SbExQuantized(EndwalkerExtremeCatalog.ArenaCenter), ex5FlamerakeOffset, ex5FlamerakeActivation);
            yield break;
        }
        float offset = num == 1 ? 6f : 14f;
        for (var i = 0; i < 4; ++i)
        {
            var dir = i * 90f * (MathF.PI / 180f) + ex5FlamerakeOffset;
            var (sin, cos) = EwExDir(dir);
            var origin = SbExQuantized(EndwalkerExtremeCatalog.ArenaCenter + new Vector3(offset * sin, 0f, offset * cos));
            yield return (Ex5FlamerakeRect, origin, dir, ex5FlamerakeActivation);
        }
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> Ex5ArchInfernoAoes()
    {
        foreach (var (caster, act) in ex5ArchInfernoCasts)
        {
            var c = caster.Cast;
            var pos = (c != null ? Actors.GetValueOrDefault(c.TargetId)?.Actor.Position ?? c.Location : caster.Actor.Position) with { Y = 0f };
            yield return (new CircleTemplate(5f), pos, act);
        }
        foreach (var (pos, act) in ex5ArchInfernoEvents)
            yield return (new CircleTemplate(5f), pos with { Y = 0f }, act);
        if (Primary?.Cast?.ActionId == 31993u)
            yield return (new CircleTemplate(5f), SbExQuantized(Primary.Actor.Position), default);
    }

    private IEnumerable<BozjaAoe> EwEx5Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "OrdealOfPurgation":
                if (Primary != null)
                    foreach (var a in ex5OrdealAoes)
                        yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "ArchInferno":
                if (Primary != null)
                    foreach (var a in Ex5ArchInfernoAoes())
                        yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, 0f, a.Activation), false);
                yield break;
            case "RadialFlagration":
                if (viewer != null && Primary != null)
                {
                    var half = 15f * (MathF.PI / 180f);
                    var shape = new FanTemplate(21f, half * 2f);
                    var sPos = Primary.Actor.Position;
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        if (ReferenceEquals(p, viewer) || SbExConeCheck(viewer.Actor.Position, sPos, 21f, ang, half))
                            yield return new(EwExMakeCast(rule, Primary, shape, sPos, ang, default), false);
                    }
                }
                yield break;
            case "ShatteringHeatAdd":
                if (viewer != null)
                {
                    var shape = new CircleTemplate(3f);
                    foreach (var t in ex5ShatteringAddTethers)
                        if (!ReferenceEquals(t.Player, viewer))
                            yield return new(EwExMakeCast(rule, t.Enemy, shape, t.Player.Actor.Position, 0f, ex5ShatteringAddActivation), false);
                }
                yield break;
            case "GhastlyWind":
                foreach (var a in EwExBaitVisible(viewer, rule, ex5GhastlyWindBaits, false)) yield return a;
                yield break;
            case "Flamerake":
                if (Primary != null)
                    foreach (var a in Ex5FlamerakeAoes())
                        yield return new(EwExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "ScaldingFleetFirst":
                foreach (var a in EwExBaitVisible(viewer, rule, ex5ScaldingFirstBaits, false)) yield return a;
                yield break;
            case "Dualfire":
                foreach (var a in EwExBaitVisible(viewer, rule, ex5DualfireBaits, false)) yield return a;
                yield break;
            case "FlamespireClaw":
                foreach (var a in EwExBaitVisible(viewer, rule, ex5ClawBaits, false)) yield return a;
                yield break;
        }
    }

    private IEnumerable<BozjaHint> EwEx5Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ShatteringHeatBoss":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex5ShatteringBossSpreads)) yield return h;
                yield break;
            case "SpikeOfFlame":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex5SpikeSpreads)) yield return h;
                yield break;
            case "FourfoldFlame":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex5FourfoldStacks, [])) yield return h;
                yield break;
            case "TwinfoldFlame":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex5TwinfoldStacks, [])) yield return h;
                yield break;
            case "InfernoSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex5InfernoSpreads)) yield return h;
                yield break;
            case "Welts":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex5WeltsStacks, ex5WeltsSpreads)) yield return h;
                yield break;
            case "PartialTotalImmolation":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex5ImmolationStacks, ex5ImmolationSpreads)) yield return h;
                yield break;
            case "RadialFlagration":
                if (Primary != null)
                {
                    var sPos = Primary.Actor.Position;
                    var half = 15f * (MathF.PI / 180f);
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        if (SbExConeCheck(viewer.Actor.Position, sPos, 21f, ang, half))
                        {
                            yield return new("GTFO from protean!", true);
                            yield break;
                        }
                    }
                }
                yield break;
            case "ShatteringHeatAdd":
                if (ex5ShatteringAddTetheredMask != 0)
                {
                    var slot = SbExSlot(viewer);
                    var tethered = slot >= 0 && (ex5ShatteringAddTetheredMask & (1UL << slot)) != 0;
                    if (EwExTank(viewer))
                    {
                        if (!tethered) { yield return new("Grab the tether!", true); yield break; }
                        foreach (var (_, p) in SbExLivingParty(true))
                        {
                            if (ReferenceEquals(p, viewer)) continue;
                            if (ex5ShatteringAddTethers.Any(t => !ReferenceEquals(t.Player, viewer) && SbExInCircle(p.Actor.Position, p.Actor.Position, 3f)))
                            {
                                // Wait: check Upstream Tethers.cs line 86 (`Shape.Check(playerPos, playerPos, 0)` in TankbusterTether!). Exact!
                                yield return new("GTFO from raid!", true);
                                yield break;
                            }
                        }
                    }
                    else
                    {
                        if (tethered) yield return new("Hit by tankbuster", true);
                        var clipped = ex5ShatteringAddTethers.Any(t => !ReferenceEquals(t.Player, viewer) && SbExInCircle(viewer.Actor.Position, t.Player.Actor.Position, 3f));
                        if (clipped) yield return new("GTFO from tankbuster!", true);
                    }
                }
                yield break;
            case "GhastlyWind":
                foreach (var h in EwExBaitHints(viewer, ex5GhastlyWindBaits, false, 0)) yield return h;
                yield break;
            case "ScaldingFleetFirst":
                foreach (var h in EwExBaitHints(viewer, ex5ScaldingFirstBaits, false, 0)) yield return h;
                yield break;
            case "Dualfire":
                foreach (var h in EwExBaitHints(viewer, ex5DualfireBaits, false, 0)) yield return h;
                yield break;
            case "FlamespireClaw":
            {
                foreach (var h in EwExBaitHints(viewer, ex5ClawBaits, false, 0)) yield return h;
                var slot = SbExSlot(viewer);
                var numCasts = EwExCount("FlamespireClaw");
                if (slot is >= 0 and < 64 && ex5ClawOrder[slot] is var order and > 0 && numCasts < 8)
                {
                    yield return new($"Order: {order}", false);
                    var shouldBeTethered = order switch
                    {
                        1 => numCasts is 1 or 2,
                        2 => numCasts is 2 or 3,
                        3 => numCasts is 3 or 4,
                        4 => numCasts is 4 or 5,
                        5 => numCasts is 5 or 6,
                        6 => numCasts is 6 or 7,
                        7 => numCasts is 7 or 0,
                        _ => numCasts is 0 or 1,
                    };
                    var isTethered = (ex5ClawTethers & (1UL << slot)) != 0;
                    if (shouldBeTethered != isTethered)
                        yield return new(shouldBeTethered ? "Intercept tether!" : "Pass the tether!", true);
                }
                yield break;
            }
        }
    }

    private IEnumerable<string> EwEx5GlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> EwEx5Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ShatteringHeatBoss":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex5ShatteringBossSpreads)) yield return z;
                yield break;
            case "SpikeOfFlame":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex5SpikeSpreads)) yield return z;
                yield break;
            case "FourfoldFlame":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex5FourfoldStacks, [])) yield return z;
                yield break;
            case "TwinfoldFlame":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex5TwinfoldStacks, [])) yield return z;
                yield break;
            case "InfernoSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex5InfernoSpreads)) yield return z;
                yield break;
            case "Welts":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex5WeltsStacks, ex5WeltsSpreads)) yield return z;
                yield break;
            case "PartialTotalImmolation":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex5ImmolationStacks, ex5ImmolationSpreads)) yield return z;
                yield break;
            case "OrdealOfPurgation":
                for (var i = 0; i < ex5OrdealAoes.Count; ++i)
                {
                    var a = ex5OrdealAoes[i];
                    yield return new($"ewex/ordeal/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "ArchInferno":
            {
                var i = 0;
                foreach (var a in Ex5ArchInfernoAoes())
                    yield return new($"ewex/archinferno/{i++}", rule.Component, a.Activation, a.Shape, a.Origin, 0f);
                yield break;
            }
            case "ShatteringHeatAdd":
                if (ex5ShatteringAddTetheredMask != 0)
                {
                    for (var i = 0; i < ex5ShatteringAddTethers.Count; ++i)
                    {
                        var t = ex5ShatteringAddTethers[i];
                        if (!ReferenceEquals(t.Player, viewer))
                            yield return new($"ewex/shadd/other/{i}", rule.Component, ex5ShatteringAddActivation,
                                new CircleTemplate(3f), t.Player.Actor.Position with { Y = 0f }, 0f);
                        else
                        {
                            foreach (var (_, a) in SbExLivingParty())
                                if (!ReferenceEquals(a, viewer))
                                    yield return new($"ewex/shadd/self/{i}/{a.BirthOrder}", rule.Component, ex5ShatteringAddActivation,
                                        new CircleTemplate(3f), a.Actor.Position with { Y = 0f }, 0f);
                        }
                    }
                }
                yield break;
            case "GhastlyWind":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex5GhastlyWindBaits, false)) yield return z;
                yield break;
            case "Flamerake":
            {
                var i = 0;
                foreach (var a in Ex5FlamerakeAoes())
                    yield return new($"ewex/flamerake/{i++}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                yield break;
            }
            case "ScaldingFleetFirst":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex5ScaldingFirstBaits, false)) yield return z;
                yield break;
            case "Dualfire":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex5DualfireBaits, false)) yield return z;
                yield break;
            case "FlamespireClaw":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex5ClawBaits, false)) yield return z;
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> EwEx5Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Welts":
                foreach (var d in EwExUniformStackSpreadDamage(ex5WeltsStacks, ex5WeltsSpreads)) yield return d;
                yield break;
            case "PartialTotalImmolation":
                foreach (var d in EwExUniformStackSpreadDamage(ex5ImmolationStacks, ex5ImmolationSpreads)) yield return d;
                yield break;
            case "GhastlyWind":
                foreach (var d in EwExBaitDamage(ex5GhastlyWindBaits, true, "Tankbuster")) yield return d;
                yield break;
            case "ScaldingFleetFirst":
                foreach (var d in EwExBaitDamage(ex5ScaldingFirstBaits, false, "Raidwide")) yield return d;
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwEx5ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ShatteringHeatBoss":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex5ShatteringBossSpreads)) yield return o;
                yield break;
            case "SpikeOfFlame":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex5SpikeSpreads)) yield return o;
                yield break;
            case "FourfoldFlame":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex5FourfoldStacks, [])) yield return o;
                yield break;
            case "TwinfoldFlame":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex5TwinfoldStacks, [])) yield return o;
                yield break;
            case "InfernoSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex5InfernoSpreads)) yield return o;
                yield break;
            case "Welts":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex5WeltsStacks, ex5WeltsSpreads, true)) yield return o;
                yield break;
            case "PartialTotalImmolation":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex5ImmolationStacks, ex5ImmolationSpreads, true)) yield return o;
                yield break;
            case "ShatteringHeatAdd":
                foreach (var t in ex5ShatteringAddTethers)
                    if (ReferenceEquals(t.Player, viewer))
                        yield return (EwExMakeCast(rule, t.Player, new CircleTemplate(3f), t.Player.Actor.Position, 0f, ex5ShatteringAddActivation), false);
                yield break;
            case "GhastlyWind":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex5GhastlyWindBaits, false)) yield return o;
                yield break;
            case "ScaldingFleetFirst":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex5ScaldingFirstBaits, false)) yield return o;
                yield break;
            case "Dualfire":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex5DualfireBaits, false)) yield return o;
                yield break;
            case "FlamespireClaw":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex5ClawBaits, false)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> EwEx5ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ShatteringHeatAdd":
                foreach (var t in ex5ShatteringAddTethers)
                    yield return (t.Enemy.Actor.Position, t.Player.Actor.Position, EwExTank(t.Player));
                yield break;
            case "GhastlyWind":
                foreach (var b in ex5GhastlyWindBaits)
                    if (!b.Source.Actor.Dead)
                        yield return (b.Source.Actor.Position, b.Target.Actor.Position, EwExTank(b.Target));
                yield break;
            case "FlamespireClaw":
                if (Primary != null && ex5ClawTethers != 0)
                    foreach (var (slot, p) in SbExLivingParty(true))
                        if ((ex5ClawTethers & (1UL << slot)) != 0)
                            yield return (p.Actor.Position, Primary.Actor.Position, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwEx5ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ShatteringHeatBoss":
                foreach (var s in ex5ShatteringBossSpreads) yield return (s.Target, true, null);
                yield break;
            case "SpikeOfFlame":
                foreach (var s in ex5SpikeSpreads) yield return (s.Target, true, null);
                yield break;
            case "FourfoldFlame":
                foreach (var s in ex5FourfoldStacks) yield return (s.Target, false, null);
                yield break;
            case "TwinfoldFlame":
                foreach (var s in ex5TwinfoldStacks) yield return (s.Target, false, null);
                yield break;
            case "InfernoSpread":
                foreach (var s in ex5InfernoSpreads) yield return (s.Target, true, null);
                yield break;
            case "Welts":
                foreach (var s in ex5WeltsSpreads) yield return (s.Target, true, null);
                foreach (var s in ex5WeltsStacks) yield return (s.Target, false, null);
                yield break;
            case "PartialTotalImmolation":
                foreach (var s in ex5ImmolationSpreads) yield return (s.Target, true, null);
                foreach (var s in ex5ImmolationStacks) yield return (s.Target, false, null);
                yield break;
            case "RadialFlagration":
                if (Primary != null)
                {
                    var sPos = Primary.Actor.Position;
                    var half = 15f * (MathF.PI / 180f);
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (ReferenceEquals(p, viewer)) continue;
                        var ang = SbExAngleFromDirection(p.Actor.Position.X - sPos.X, p.Actor.Position.Z - sPos.Z);
                        if (SbExConeCheck(viewer.Actor.Position, sPos, 21f, ang, half))
                            yield return (p, true, null);
                    }
                }
                yield break;
            case "ShatteringHeatAdd":
                foreach (var (slot, p) in SbExLivingParty())
                {
                    if ((ex5ShatteringAddTetheredMask & (1UL << slot)) != 0)
                        yield return (p, true, null);
                    else if (EwExTank(viewer)
                        && ex5ShatteringAddTethers.Any(t => !ReferenceEquals(t.Player, p) && SbExInCircle(p.Actor.Position, p.Actor.Position, 3f)))
                        yield return (p, false, null);
                }
                yield break;
            case "GhastlyWind":
                foreach (var p in EwExBaitImportantPlayers(ex5GhastlyWindBaits)) yield return p;
                yield break;
            case "ScaldingFleetFirst":
                foreach (var p in EwExBaitImportantPlayers(ex5ScaldingFirstBaits, false)) yield return p;
                yield break;
            case "Dualfire":
                foreach (var p in EwExBaitImportantPlayers(ex5DualfireBaits)) yield return p;
                yield break;
            case "FlamespireClaw":
                foreach (var p in EwExBaitImportantPlayers(ex5ClawBaits)) yield return p;
                yield break;
        }
    }
}
