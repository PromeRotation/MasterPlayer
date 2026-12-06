using System.Numerics;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private readonly List<(BozjaActor Target, DateTime Activation)> ex8Spreads = [];
    private readonly List<(BozjaActor Caster, BozjaCast Cast)> ex8FortuneAoes = [];
    private readonly List<BozjaCast> ex8OnmyoAoes = [];
    private int ex8OnmyoCasts;

    private (BozjaActor Target, DateTime Activation)? ex8CurseBait;
    private ulong ex8CursePrevTarget;
    private DateTime ex8KarmicAct;

    private readonly List<(BozjaActor Target, DateTime Activation, ulong ForbiddenMask)> ex8ForbiddenArts = [];

    private readonly List<(BozjaActor Enemy, BozjaActor Target, DateTime Activation, ulong ForbiddenMask)> ex8BlueBolts = [];
    private DateTime ex8BlueBoltAct;
    private ulong ex8BlueBoltForbidden;
    private readonly List<(BozjaActor Target, BozjaActor Source)> ex8BlueStretchTethers = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> ex8RedRushBaits = [];
    private readonly (DateTime Activation, Vector3 Origin)?[] ex8RedRushKbs = new (DateTime, Vector3)?[8];
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> ex8KanaboTethers = [];
    private ulong ex8KanaboMask;
    private DateTime ex8KanaboAct;
    private bool ex8AddsStarted;

    private BozjaCast? ex8GreatTyphoonDonut;
    private readonly List<(bool DirForward, Vector3 Origin, float Direction, float Distance, DateTime Activation, bool IgnoreImmunes, BozjaActor Caster)> ex8CoursingKbs = [];
    private readonly List<SbExTower> ex8SerpentTowers = [];
    private ulong ex8SerpentForbidden;

    internal int Ex8StrengthCasts => SbExCount("StrengthOfSpirit");
    internal int Ex8FifthElementCasts => SbExCount("FifthElement");
    internal bool Ex8SpreadsActive => ex8Spreads.Count > 0;
    internal int Ex8FortuneCasts => SbExCount("FortuneCalamityBladeSigil");
    internal int Ex8OnmyoCasts => ex8OnmyoCasts;
    internal bool Ex8CurseActive => ex8CurseBait != null;
    internal int Ex8CurseCasts => SbExCount("Cursekeeper");
    internal int Ex8KarmicCasts => SbExCount("KarmicCurse");
    internal bool Ex8BlueBoltActive => ex8BlueBolts.Count > 0;
    internal bool Ex8KanaboActive => ex8KanaboMask != 0;
    internal int Ex8KanaboCasts => SbExCount("Kanabo");
    internal int Ex8YamaKaguraCasts => SbExCount("YamaKagura");
    internal int Ex8HundredTonzeCasts => SbExCount("HundredTonzeSwing");
    internal bool Ex8AddsStarted => ex8AddsStarted;
    internal int Ex8CoursingCasts => SbExCount("CoursingRiverForceOfNature");
    internal bool Ex8ForbiddenArtsActive => ex8ForbiddenArts.Count > 0;
    internal int Ex8ForbiddenArtsCasts => SbExCount("ForbiddenArts");
    internal int Ex8SerpentTowerCount => ex8SerpentTowers.Count;
    internal int Ex8SerpentCasts => SbExCount("SerpentAscending");

    private void ClearEx8()
    {
        ex8Spreads.Clear();
        ex8FortuneAoes.Clear();
        ex8OnmyoAoes.Clear();
        ex8OnmyoCasts = 0;
        ex8CurseBait = null;
        ex8CursePrevTarget = 0;
        ex8KarmicAct = default;
        ex8ForbiddenArts.Clear();
        ex8BlueBolts.Clear();
        ex8BlueBoltAct = default;
        ex8BlueBoltForbidden = 0;
        ex8BlueStretchTethers.Clear();
        ex8RedRushBaits.Clear();
        Array.Clear(ex8RedRushKbs);
        ex8KanaboTethers.Clear();
        ex8KanaboMask = 0;
        ex8KanaboAct = default;
        ex8AddsStarted = false;
        ex8GreatTyphoonDonut = null;
        ex8CoursingKbs.Clear();
        ex8SerpentTowers.Clear();
        ex8SerpentForbidden = 0;
    }

    private void ClearEx8Rule(string name)
    {
        switch (name)
        {
            case "SerpentDescendingSpread": ex8Spreads.Clear(); break;
            case "FortuneCalamityBladeSigil": ex8FortuneAoes.Clear(); break;
            case "OnmyoSerpentEyeSigil": ex8OnmyoAoes.Clear(); ex8OnmyoCasts = 0; break;
            case "Cursekeeper": ex8CurseBait = null; ex8CursePrevTarget = 0; break;
            case "KarmicCurse": ex8KarmicAct = default; break;
            case "ForbiddenArts": ex8ForbiddenArts.Clear(); break;
            case "BlueBolt": ex8BlueBolts.Clear(); ex8BlueBoltAct = default; ex8BlueBoltForbidden = 0; break;
            case "BlueBoltStretch": ex8BlueStretchTethers.Clear(); break;
            case "RedRush": ex8RedRushBaits.Clear(); break;
            case "RedRushKnockback": Array.Clear(ex8RedRushKbs); break;
            case "Kanabo": ex8KanaboTethers.Clear(); ex8KanaboMask = 0; ex8KanaboAct = default; break;
            case "Adds": ex8AddsStarted = false; break;
            case "GreatTyphoonDonut": ex8GreatTyphoonDonut = null; break;
            case "CoursingRiverForceOfNature": ex8CoursingKbs.Clear(); break;
            case "SerpentAscending": ex8SerpentTowers.Clear(); ex8SerpentForbidden = 0; break;
        }
    }

    private void ReplayEx8Rule(BozjaRule rule)
    {
        if (rule.Component == "Adds")
        {
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x25F1u)
                    ex8AddsStarted = true;
        }
        else if (rule.Component == "SerpentAscending")
        {
            foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                if (!a.Destroyed && a.Actor.Oid == 0x1EAA3Cu)
                    ex8SerpentTowers.Add(new(SbExQuantized(a.Actor.Position), 3f, 1, 1, ex8SerpentForbidden, Now.AddSeconds(7.8d)));
        }
    }

    internal void SetEx8Phase2WaterArena()
    {
        Arena = StormbloodExtremeCatalog.SeiryuPhase2WaterArena;
        sbExActivePoly = StormbloodExtremeCatalog.SeiryuPhase2WaterPoly;
        sbExSampleRadius = 44.5f;
    }

    internal void SetEx8Phase2LandArena()
    {
        Arena = StormbloodExtremeCatalog.SeiryuPhase2Arena;
        sbExActivePoly = StormbloodExtremeCatalog.SeiryuPhase2Poly;
        sbExSampleRadius = 20f;
    }

    private void UpdateEx8ArenaForViewer(BozjaActor? viewer)
    {
        if (!Active || !IsEx8Seiryu || viewer == null || !SbExHas("ArenaChanges"))
            return;
        if (!SbExInCircle(viewer.Actor.Position, StormbloodExtremeCatalog.SeiryuCenter, 20f))
            SetEx8Phase2WaterArena();
        else
            SetEx8Phase2LandArena();
    }

    private void UpdateEx8()
    {
        if (Active)
        {
            if (StormbloodExtremePhase == 0 && Primary is { Destroyed: false, Actor.Targetable: false })
                TransitionSbExPhase(1);
            else if (StormbloodExtremePhase == 1 && Ex8StrengthCasts != 0)
            {
                TransitionSbExPhase(2);
                SetEx8Phase2WaterArena();
            }
        }
        UpdateEx8ArenaForViewer(Actors.GetValueOrDefault(SourcePlayerId));
        SbExPruneDeadSpreads(ex8Spreads);
        if (ex8CurseBait is { } cb && Primary != null && Actors.GetValueOrDefault(Primary.Actor.TargetId) is { Destroyed: false } mt)
            ex8CurseBait = (mt, cb.Activation);
        if (SbExHas("Adds") && !ex8AddsStarted)
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x25F1u)
                {
                    ex8AddsStarted = true;
                    break;
                }
        if (ex8BlueBolts.Count != 0)
            ex8BlueBolts[0] = ex8BlueBolts[0] with { ForbiddenMask = ex8BlueBoltForbidden };
        ex8KanaboTethers.RemoveAll(t => t.Enemy.Destroyed || t.Enemy.Actor.Dead || t.Player.Destroyed || t.Player.Actor.Dead);
        ex8KanaboMask = 0;
        foreach (var t in ex8KanaboTethers)
            if (SbExSlot(t.Player) is >= 0 and var ks)
                ex8KanaboMask |= 1UL << ks;
    }

    private void Ex8ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x1EAA3Cu && SbExHas("SerpentAscending"))
            ex8SerpentTowers.Add(new(SbExQuantized(actor.Actor.Position), 3f, 1, 1, ex8SerpentForbidden, Now.AddSeconds(7.8d)));
    }

    private void Ex8Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule) { }

    private void Ex8Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        if (Actors.GetValueOrDefault(tether.Target) is not { } target)
            return;
        if (tether.Id == 17 && source.Actor.Oid == 0x25EEu)
        {
            if (lost)
            {
                if ((onlyRule == null || onlyRule.Component == "RedRush") && SbExHas("RedRush"))
                    ex8RedRushBaits.RemoveAll(b => b.Source.Actor.Id == source.Actor.Id && b.Target.Actor.Id == target.Actor.Id);
            }
            else
            {
                if (SbExSlot(target) is >= 0 and var bbSlot)
                    ex8BlueBoltForbidden |= 1UL << bbSlot;
                if ((onlyRule == null || onlyRule.Component == "RedRush") && SbExHas("RedRush"))
                    ex8RedRushBaits.Add((source, target, Now.AddSeconds(6d)));
                if ((onlyRule == null || onlyRule.Component == "RedRushKnockback") && SbExHas("RedRushKnockback")
                    && SbExSlot(target) is >= 0 and < 8 and var slot)
                    ex8RedRushKbs[slot] = (Now.AddSeconds(6d), SbExQuantized(source.Actor.Position));
            }
        }
        else if (tether.Id == 57 && (onlyRule == null || onlyRule.Component == "BlueBoltStretch") && SbExHas("BlueBoltStretch"))
        {
            if (lost)
                ex8BlueStretchTethers.RemoveAll(t => (t.Target.Actor.Id == target.Actor.Id && t.Source.Actor.Id == source.Actor.Id)
                    || (t.Target.Actor.Id == source.Actor.Id && t.Source.Actor.Id == target.Actor.Id));
            else if (source.Actor.Oid == 0x25EFu) ex8BlueStretchTethers.Add((target, source));
            else if (target.Actor.Oid == 0x25EFu) ex8BlueStretchTethers.Add((source, target));
        }
        else if (tether.Id == 84 && (onlyRule == null || onlyRule.Component == "Kanabo") && SbExHas("Kanabo"))
        {
            if (lost)
            {
                ex8KanaboTethers.RemoveAll(t => t.Player.Actor.Id == target.Actor.Id && t.Enemy.Actor.Id == source.Actor.Id);
                ex8KanaboMask = 0;
                foreach (var t in ex8KanaboTethers)
                    if (SbExSlot(t.Player) is >= 0 and var ks)
                        ex8KanaboMask |= 1UL << ks;
            }
            else
            {
                ex8KanaboTethers.Add((target, source));
                if (SbExSlot(target) is >= 0 and var slot) ex8KanaboMask |= 1UL << slot;
                ex8KanaboAct = Now.AddSeconds(6.2d);
            }
        }
    }

    private void Ex8Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (icon == 169)
        {
            if (SbExHas("SerpentDescendingSpread"))
                ex8Spreads.Add((actor, Now.AddSeconds(6.1d)));
            if (SbExHas("SerpentAscending") && Actors.GetValueOrDefault(target) is { } targ && SbExSlot(targ) is >= 0 and var slot)
                ex8SerpentForbidden |= 1UL << slot;
        }
    }

    private void Ex8ModelState(BozjaActor actor, byte model)
    {
        if (!SbExHas("OnmyoSerpentEyeSigil") || SbExRule("OnmyoSerpentEyeSigil") is not { } rule)
            return;
        var pos = SbExQuantized(actor.Actor.Position);
        void Add(GeometryTemplate shape, bool first = true)
            => ex8OnmyoAoes.Add(SbExMakeCast(rule, actor, shape, pos, 0f, Now.AddSeconds(first ? 5.6d : 8.7d)));
        switch (model)
        {
            case 5:
                Add(new DonutTemplate(7f, 30f));
                Add(new CircleTemplate(12f), false);
                break;
            case 6:
                Add(new CircleTemplate(12f));
                Add(new DonutTemplate(7f, 30f), false);
                break;
            case 32:
                Add(new CircleTemplate(12f));
                break;
        }
    }

    private bool StartEx8Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return false;
        switch (rule.Component)
        {
            case "FortuneCalamityBladeSigil":
                var rot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                ex8FortuneAoes.Add((actor, SbExMakeCast(rule, actor, RayRectangleTemplate.Symmetric(4f, 50.5f),
                    actor.Cast.Location, rot, AllianceRaidwideActivation(actor))));
                if (ex8FortuneAoes.Count >= 18)
                    ex8FortuneAoes.Sort(static (a, b) => a.Cast.Activation.CompareTo(b.Cast.Activation));
                return true;
            case "Cursekeeper" when actor.Cast.ActionId == 14290 && Primary != null:
                ex8CursePrevTarget = actor.Cast.TargetId;
                if (Actors.GetValueOrDefault(ex8CursePrevTarget) is { } target)
                    ex8CurseBait = (target, AllianceRaidwideActivation(actor).AddSeconds(3.1d));
                return true;
            case "GreatTyphoonCone" when actor.Cast.ActionId == 14328:
                return false; // Uses standard Casts list, filtered by sbExSampleRadius > 20 in Ex8Visible
            case "GreatTyphoonDonut":
                GeometryTemplate? dShape = actor.Cast.ActionId switch
                {
                    14329u => new DonutTemplate(20f, 28f),
                    14330u => new DonutTemplate(26f, 34f),
                    14331u => new DonutTemplate(32f, 40f),
                    _ => null,
                };
                if (dShape != null)
                    ex8GreatTyphoonDonut = SbExMakeCast(rule, actor, dShape, actor.Cast.Location, 0f, AllianceRaidwideActivation(actor));
                return true;
            case "CoursingRiverForceOfNature":
                if (actor.Cast.ActionId == 14326)
                    ex8CoursingKbs.Add((true, actor.Cast.Location with { Y = 0f }, actor.Cast.Rotation ?? actor.Actor.Rotation,
                        25f, AllianceRaidwideActivation(actor), true, actor));
                else if (actor.Cast.ActionId == 14315)
                    ex8CoursingKbs.Insert(0, (false, actor.Cast.Location with { Y = 0f }, 0f,
                        10f, AllianceRaidwideActivation(actor), false, actor));
                return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private bool FinishEx8Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "FortuneCalamityBladeSigil":
                var fi = ex8FortuneAoes.FindIndex(x => ReferenceEquals(x.Caster, actor));
                if (fi >= 0) ex8FortuneAoes.RemoveAt(fi);
                return true;
            case "OnmyoSerpentEyeSigil" when spell.ActionId is 14849u or 14851u or 14854u or 14853u or 14852u:
                ++ex8OnmyoCasts;
                if (ex8OnmyoAoes.Count > 1) ex8OnmyoAoes.RemoveAt(0);
                return true;
            case "GreatTyphoonDonut":
                if (ex8GreatTyphoonDonut != null && ReferenceEquals(ex8GreatTyphoonDonut.Source, actor))
                    ex8GreatTyphoonDonut = null;
                return true;
            case "CoursingRiverForceOfNature" when spell.ActionId is 14326u or 14315u:
                IncSbExCount("CoursingRiverForceOfNature");
                if (ex8CoursingKbs.Count != 0) ex8CoursingKbs.RemoveAt(0);
                return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void Ex8Effect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets)
    {
        switch (action)
        {
            case 14275 when SbExHas("FifthElement"):
                IncSbExCount("FifthElement");
                break;
            case 14281 when SbExHas("StrengthOfSpirit"):
                IncSbExCount("StrengthOfSpirit");
                break;
            case 15393 when SbExHas("YamaKagura"):
                IncSbExCount("YamaKagura");
                break;
            case 14317 when SbExHas("HundredTonzeSwing"):
                IncSbExCount("HundredTonzeSwing");
                break;
            case 14301 when SbExHas("SerpentDescendingSpread"):
                ex8Spreads.Clear();
                break;
            case 14306 or 14307 when SbExHas("FortuneCalamityBladeSigil"):
                IncSbExCount("FortuneCalamityBladeSigil");
                break;
            case 14292:
                if (SbExHas("Cursekeeper")) IncSbExCount("Cursekeeper");
                if (SbExHas("KarmicCurse")) ex8KarmicAct = Now.AddSeconds(4d);
                break;
            case 14291 when SbExHas("KarmicCurse"):
                IncSbExCount("KarmicCurse");
                break;
            case 14319 when SbExHas("BlueBolt"):
                var tPos = target;
                if (Actors.GetValueOrDefault(tPos) is { } bbTarget)
                {
                    var bbEnemy = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x25EFu);
                    if (bbEnemy != null)
                        ex8BlueBolts.Add((bbEnemy, bbTarget, Now.AddSeconds(5.9d), 0));
                }
                ex8BlueBoltAct = Now.AddSeconds(5.9d);
                break;
            case 14320 when SbExHas("BlueBolt"):
                if (ex8BlueBolts.Count > 0) ex8BlueBolts.RemoveAt(0);
                break;
            case 14321 when SbExHas("RedRush"):
                if (ex8RedRushBaits.Count > 0) ex8RedRushBaits.RemoveAt(0);
                break;
            case 14318 when SbExHas("Kanabo"):
                IncSbExCount("Kanabo");
                break;
            case 14277 when SbExHas("ForbiddenArts") && Primary != null:
                var act = Now.AddSeconds(5.3d);
                var faTarget = Actors.GetValueOrDefault(target);
                if (faTarget != null)
                    ex8ForbiddenArts.Add((faTarget, act, 0));
                var slotT = faTarget != null ? SbExSlot(faTarget) : -1;
                ulong forbid = slotT >= 0 ? 1UL << slotT : 0;
                foreach (var (slot, p) in SbExLivingParty(true))
                {
                    if (slot != slotT && JobRoleHelper.IsHealer(p.Actor.ClassJob))
                    {
                        ex8ForbiddenArts.Add((p, act.AddSeconds(2d), forbid));
                        break;
                    }
                }
                break;
            case 14279 or 14280 when SbExHas("ForbiddenArts"):
                IncSbExCount("ForbiddenArts");
                if (ex8ForbiddenArts.Count > 0) ex8ForbiddenArts.RemoveAt(0);
                break;
            case 15394 or 15395 when SbExHas("ForbiddenArts"):
                IncSbExCount("ForbiddenArts");
                if (ex8ForbiddenArts.Count > 0)
                {
                    ex8ForbiddenArts.RemoveAt(0);
                    if (ex8ForbiddenArts.Count > 0)
                    {
                        var extraMask = ex8ForbiddenArts[0].ForbiddenMask;
                        foreach (var tid in targets ?? [])
                            if (Actors.GetValueOrDefault(tid) is { } hit && SbExSlot(hit) is >= 0 and var hs)
                                extraMask |= 1UL << hs;
                        ex8ForbiddenArts[0] = ex8ForbiddenArts[0] with { ForbiddenMask = extraMask };
                    }
                }
                break;
            case 14303 or 14304 when SbExHas("SerpentAscending"):
                IncSbExCount("SerpentAscending");
                break;
        }
    }

    private IEnumerable<BozjaAoe> Ex8Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "FortuneCalamityBladeSigil":
                var fcCount = ex8FortuneAoes.Count;
                var fcMax = fcCount > 9 ? 9 : fcCount;
                for (var i = 0; i < fcMax; ++i)
                    yield return new(ex8FortuneAoes[i].Cast, false);
                break;
            case "OnmyoSerpentEyeSigil":
                if (ex8OnmyoAoes.Count > 0)
                    yield return new(ex8OnmyoAoes[0], false);
                break;
            case "Cursekeeper":
                if (ex8CurseBait is { } cb && Primary != null && !Primary.Actor.Dead
                    && (viewer == null || !ReferenceEquals(cb.Target, viewer)))
                    yield return new(SbExMakeCast(rule, Primary, new CircleTemplate(4f), cb.Target.Actor.Position, 0f, cb.Activation), false);
                break;
            case "ForbiddenArts":
                if (Primary != null && !Primary.Actor.Dead)
                {
                    var shape = RayRectangleTemplate.Symmetric(8f, 84.4f);
                    foreach (var fa in ex8ForbiddenArts)
                    {
                        if (viewer != null && ReferenceEquals(fa.Target, viewer)) continue;
                        var rot = SbExAngleFromDirection(
                            fa.Target.Actor.Position.X - Primary.Actor.Position.X,
                            fa.Target.Actor.Position.Z - Primary.Actor.Position.Z);
                        yield return new(SbExMakeCast(rule, Primary, shape, Primary.Actor.Position, rot, fa.Activation), false,
                            SafeColor: viewer != null && !ex8ForbiddenArts.Any(x => ReferenceEquals(x.Target, viewer)));
                    }
                }
                break;
            case "BlueBolt":
                var bbShape = RayRectangleTemplate.Symmetric(5f, 83f);
                foreach (var bb in ex8BlueBolts)
                    if (!bb.Enemy.Actor.Dead && (viewer == null || !ReferenceEquals(bb.Target, viewer)))
                    {
                        var rot = SbExAngleFromDirection(
                            bb.Target.Actor.Position.X - bb.Enemy.Actor.Position.X,
                            bb.Target.Actor.Position.Z - bb.Enemy.Actor.Position.Z);
                        yield return new(SbExMakeCast(rule, bb.Enemy, bbShape, bb.Enemy.Actor.Position, rot, bb.Activation), false,
                            SafeColor: viewer != null);
                    }
                break;
            case "RedRush":
                var rrShape = RayRectangleTemplate.Symmetric(5f, 82.6f);
                foreach (var rr in ex8RedRushBaits)
                    if (!rr.Source.Actor.Dead && (viewer == null || !ReferenceEquals(rr.Target, viewer)))
                    {
                        var rot = SbExAngleFromDirection(
                            rr.Target.Actor.Position.X - rr.Source.Actor.Position.X,
                            rr.Target.Actor.Position.Z - rr.Source.Actor.Position.Z);
                        yield return new(SbExMakeCast(rule, rr.Source, rrShape, rr.Source.Actor.Position, rot, rr.Activation), false);
                    }
                break;
            case "GreatTyphoonCone":
                if (sbExSampleRadius > 20f)
                    foreach (var c in Casts)
                        if (c.Rule == rule)
                            yield return new(c, false);
                break;
            case "GreatTyphoonDonut":
                if (sbExSampleRadius > 20f && ex8GreatTyphoonDonut != null)
                    yield return new(ex8GreatTyphoonDonut, false);
                break;
        }
    }

    private IEnumerable<BozjaHint> Ex8Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SerpentDescendingSpread":
                foreach (var h in SbExSpreadHints(viewer, ex8Spreads, 5f)) yield return h;
                break;
            case "Cursekeeper":
                if (AlthykTank(viewer) && Primary != null && Primary.Actor.TargetId == ex8CursePrevTarget)
                    yield return new(ex8CursePrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!");
                if (ex8CurseBait is { } cb && Primary != null && !Primary.Actor.Dead)
                {
                    if (ReferenceEquals(cb.Target, viewer) && SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 4f)))
                        yield return new("Bait away from raid!");
                    if (!ReferenceEquals(cb.Target, viewer) && SbExInCircle(viewer.Actor.Position, cb.Target.Actor.Position, 4f))
                        yield return new("GTFO from baited aoe!");
                }
                break;
            case "ForbiddenArts":
                foreach (var h in Ex8BaitStackHints(viewer, ex8ForbiddenArts.Select(f => (Primary, f.Target, f.ForbiddenMask, 4f)).ToArray()))
                    yield return h;
                break;
            case "BlueBolt":
                foreach (var h in Ex8BaitStackHints(viewer, ex8BlueBolts.Select(b => ((BozjaActor?)b.Enemy, b.Target, b.ForbiddenMask, 2.5f)).ToArray()))
                    yield return h;
                break;
            case "BlueBoltStretch":
                var vSlot = SbExSlot(viewer);
                if (ex8BlueBolts.Count > 0)
                {
                    // StretchTetherDuo adds hints when viewer is tethered too close
                    foreach (var (player, enemy) in ex8BlueStretchTethers)
                        if (ReferenceEquals(player, viewer) && DistanceSquared(player.Actor.Position, enemy.Actor.Position) < 25f * 25f)
                        {
                            yield return new("Stretch tether!");
                            break;
                        }
                }
                break;
            case "RedRush":
                foreach (var b in ex8RedRushBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                    {
                        var rot = SbExAngleFromDirection(viewer.Actor.Position.X - b.Source.Actor.Position.X, viewer.Actor.Position.Z - b.Source.Actor.Position.Z);
                        var (s, c) = MathF.SinCos(rot);
                        if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExRectCheck(p.Actor.Actor.Position, b.Source.Actor.Position, s, c, 82.6f, 0f, 2.5f)))
                        {
                            yield return new("Bait away from raid!");
                            break;
                        }
                    }
                foreach (var b in ex8RedRushBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                    {
                        var rot = SbExAngleFromDirection(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        var (s, c) = MathF.SinCos(rot);
                        if (SbExRectCheck(viewer.Actor.Position, b.Source.Actor.Position, s, c, 82.6f, 0f, 2.5f))
                        {
                            yield return new("GTFO from baited aoe!");
                            break;
                        }
                    }
                break;
            case "RedRushKnockback":
            case "CoursingRiverForceOfNature":
                if (Ex8Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                break;
            case "Kanabo":
                if (ex8KanaboTethers.Count != 0)
                {
                    var mySlot = SbExSlot(viewer);
                    if (AlthykTank(viewer))
                    {
                        if (mySlot >= 0 && (ex8KanaboMask & (1UL << mySlot)) == 0)
                            yield return new("Grab the tether!");
                        else if (ex8KanaboTethers.Any(t => !ReferenceEquals(t.Player, viewer) && SbExLivingParty(true).Any(p =>
                            !ReferenceEquals(p.Actor, viewer) && SbExConeCheck(p.Actor.Actor.Position, t.Enemy.Actor.Position, 45f,
                                SbExAngleFromDirection(p.Actor.Actor.Position.X - t.Enemy.Actor.Position.X, p.Actor.Actor.Position.Z - t.Enemy.Actor.Position.Z), 30f * MathConstants.DegToRad))))
                            yield return new("GTFO from raid!");
                    }
                    else
                    {
                        if (mySlot >= 0 && (ex8KanaboMask & (1UL << mySlot)) != 0)
                            yield return new("Hit by tankbuster");
                        else if (ex8KanaboTethers.Any(t => !ReferenceEquals(t.Player, viewer)
                            && SbExConeCheck(viewer.Actor.Position, t.Enemy.Actor.Position, 45f,
                                SbExAngleFromDirection(t.Player.Actor.Position.X - t.Enemy.Actor.Position.X, t.Player.Actor.Position.Z - t.Enemy.Actor.Position.Z), 30f * MathConstants.DegToRad)))
                            yield return new("GTFO from tankbuster!");
                    }
                }
                break;
            case "SerpentAscending":
                foreach (var h in SbExTowerHints(viewer, ex8SerpentTowers)) yield return h;
                break;
        }
    }

    private IEnumerable<BozjaHint> Ex8BaitStackHints(BozjaActor viewer, (BozjaActor? Source, BozjaActor Target, ulong ForbiddenMask, float HalfWidth)[] baits)
    {
        var active = baits.Where(b => b.Source is { Actor.Dead: false }).ToArray();
        if (active.Length == 0) yield break;
        var vSlot = SbExSlot(viewer);
        var isBaitTarget = false;
        var isInBaitShape = false;
        var isInWrongBait = false;
        var allForbidden = true;
        static bool Inside(BozjaActor viewer, BozjaActor src, BozjaActor target, float halfWidth)
        {
            var rot = SbExAngleFromDirection(target.Actor.Position.X - src.Actor.Position.X, target.Actor.Position.Z - src.Actor.Position.Z);
            var (s, c) = MathF.SinCos(rot);
            return SbExRectCheck(viewer.Actor.Position, src.Actor.Position, s, c, 85f, 0f, halfWidth);
        }
        foreach (var b in active)
        {
            if (vSlot < 0 || (b.ForbiddenMask & (1UL << vSlot)) == 0)
                allForbidden = false;
            if (ReferenceEquals(b.Target, viewer))
            {
                isBaitTarget = true;
                continue;
            }
            if (Inside(viewer, b.Source!, b.Target, b.HalfWidth))
            {
                isInBaitShape = true;
                if (vSlot >= 0 && (b.ForbiddenMask & (1UL << vSlot)) != 0)
                    isInWrongBait = true;
            }
        }
        var isBaitTargetAndInExtraStack = false;
        if (isBaitTarget)
            foreach (var b in active)
                if (!ReferenceEquals(b.Target, viewer) && Inside(viewer, b.Source!, b.Target, b.HalfWidth))
                {
                    isBaitTargetAndInExtraStack = true;
                    break;
                }
        if (isInWrongBait || allForbidden)
        {
            yield return new("GTFO from stack!", isInWrongBait);
            yield break;
        }
        if (!isBaitTarget && !isInBaitShape)
            yield return new("Stack!", true);
        else
            yield return new("Stack!", false);
        if (isBaitTarget && isBaitTargetAndInExtraStack)
            yield return new("GTFO from other stacks!", true);
    }

    private IEnumerable<string> Ex8GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "Cursekeeper" && ex8CurseBait != null)
            yield return "Tankbuster cleave";
    }

    private IEnumerable<BozjaZone> Ex8Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SerpentDescendingSpread":
                foreach (var z in SbExSpreadNavigation(viewer, rule, ex8Spreads, 5f)) yield return z;
                break;
            case "FortuneCalamityBladeSigil":
                var fcMax = Math.Min(9, ex8FortuneAoes.Count);
                for (var i = 0; i < fcMax; ++i)
                {
                    var c = ex8FortuneAoes[i].Cast;
                    yield return new($"ex8/fortune/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                break;
            case "OnmyoSerpentEyeSigil":
                if (ex8OnmyoAoes.Count > 0)
                {
                    var c = ex8OnmyoAoes[0];
                    yield return new($"ex8/onmyo/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, 0f);
                }
                break;
            case "Cursekeeper":
                if (ex8CurseBait is { } cb && Primary != null && !Primary.Actor.Dead)
                {
                    if (!ReferenceEquals(cb.Target, viewer))
                        yield return new($"ex8/curse/{cb.Target.BirthOrder}", rule.Component, cb.Activation,
                            new CircleTemplate(4f), cb.Target.Actor.Position with { Y = 0f }, 0f);
                    else
                        foreach (var (_, other) in SbExLivingParty(true))
                            if (!ReferenceEquals(other, viewer))
                                yield return new($"ex8/curse/own/{other.BirthOrder}", rule.Component, cb.Activation,
                                    new CircleTemplate(4f), other.Actor.Position with { Y = 0f }, 0f);
                }
                break;
            case "ForbiddenArts":
                if (Primary != null && !Primary.Actor.Dead)
                {
                    foreach (var z in Ex8BaitStackNavigation(viewer, rule,
                        ex8ForbiddenArts.Select(f => (Primary, f.Target, f.Activation, f.ForbiddenMask, 84.4f, 4f)).ToArray()))
                        yield return z;
                }
                break;
            case "BlueBolt":
                foreach (var z in Ex8BaitStackNavigation(viewer, rule,
                    ex8BlueBolts.Select(b => (b.Enemy, b.Target, b.Activation, b.ForbiddenMask, 83f, 2.5f)).ToArray()))
                    yield return z;
                break;
            case "BlueBoltStretch":
                foreach (var (player, enemy) in ex8BlueStretchTethers)
                    if (ReferenceEquals(player, viewer))
                        yield return new("ex8/bbstretch", rule.Component, ex8BlueBoltAct,
                            new CircleTemplate(25f), enemy.Actor.Position with { Y = 0f }, 0f);
                break;
            case "RedRush":
                foreach (var b in ex8RedRushBaits)
                {
                    if (b.Source.Actor.Dead) continue;
                    if (!ReferenceEquals(b.Target, viewer))
                    {
                        var rot = SbExAngleFromDirection(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
                        yield return new($"ex8/rr/{b.Source.BirthOrder}", rule.Component, b.Activation,
                            RayRectangleTemplate.Symmetric(5f, 82.6f), b.Source.Actor.Position with { Y = 0f }, rot);
                    }
                    else
                    {
                        foreach (var (_, other) in SbExLivingParty(true))
                        {
                            if (ReferenceEquals(other, viewer)) continue;
                            var dx = other.Actor.Position.X - b.Source.Actor.Position.X;
                            var dz = other.Actor.Position.Z - b.Source.Actor.Position.Z;
                            var d = MathF.Sqrt(dx * dx + dz * dz);
                            var half = MathF.Asin(2.5f / d);
                            var ang = SbExAngleFromDirection(dx, dz);
                            yield return new($"ex8/rr/own/{other.BirthOrder}", rule.Component, b.Activation,
                                new SbExConeSdfTemplate(b.Source.Actor.Position with { Y = 0f }, 100f, ang, half),
                                b.Source.Actor.Position with { Y = 0f }, 0f);
                        }
                    }
                }
                break;
            case "RedRushKnockback":
                var vSlot = SbExSlot(viewer);
                if (vSlot is >= 0 and < 8 && ex8RedRushKbs[vSlot] is { } rkb && !ImmuneAt(vSlot, rkb.Activation))
                    yield return new("ex8/rrkb", rule.Component, rkb.Activation,
                        new SbExKnockbackInCircleAwaySdfTemplate(StormbloodExtremeCatalog.SeiryuCenter, rkb.Origin, 18f, 19f),
                        StormbloodExtremeCatalog.SeiryuCenter, 0f);
                break;
            case "Kanabo":
                var mySlot = SbExSlot(viewer);
                var rad = sbExSampleRadius >= 20f ? 19f : 18.5f;
                if (ex8KanaboTethers.Count != 0)
                {
                    if (AlthykTank(viewer))
                    {
                        if (mySlot >= 0 && (ex8KanaboMask & (1UL << mySlot)) != 0)
                        {
                            foreach (var (_, other) in SbExLivingParty())
                                if (!ReferenceEquals(other, viewer))
                                    yield return new($"ex8/kanabo/other/{other.BirthOrder}", rule.Component, ex8KanaboAct,
                                        new FanTemplate(45f, 60f * MathConstants.DegToRad), other.Actor.Position with { Y = 0f },
                                        SbExAngleFromDirection(other.Actor.Position.X - viewer.Actor.Position.X, other.Actor.Position.Z - viewer.Actor.Position.Z));
                        }
                    }
                    else
                    {
                        foreach (var t in ex8KanaboTethers)
                            if (!ReferenceEquals(t.Player, viewer))
                                yield return new($"ex8/kanabo/{t.Enemy.BirthOrder}", rule.Component, ex8KanaboAct,
                                    new FanTemplate(45f, 60f * MathConstants.DegToRad), t.Enemy.Actor.Position with { Y = 0f },
                                    SbExAngleFromDirection(t.Player.Actor.Position.X - t.Enemy.Actor.Position.X, t.Player.Actor.Position.Z - t.Enemy.Actor.Position.Z));
                    }
                    if (mySlot >= 0 && (ex8KanaboMask & (1UL << mySlot)) != 0)
                        yield return new("ex8/kanabo/edge", rule.Component, ex8KanaboAct,
                            new CircleTemplate(rad), StormbloodExtremeCatalog.SeiryuCenter, 0f);
                }
                break;
            case "GreatTyphoonCone":
                if (sbExSampleRadius > 20f)
                    foreach (var c in Casts)
                        if (c.Rule == rule)
                            yield return new($"ex8/typhoon/cone/{c.Generation}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                break;
            case "GreatTyphoonDonut":
                if (sbExSampleRadius > 20f && ex8GreatTyphoonDonut != null)
                    yield return new($"ex8/typhoon/donut/{ex8GreatTyphoonDonut.Generation}", rule.Component,
                        ex8GreatTyphoonDonut.Activation, ex8GreatTyphoonDonut.Shape, ex8GreatTyphoonDonut.Origin, 0f);
                break;
            case "ArenaChanges":
                if (sbExSampleRadius > 20f)
                    yield return new("ex8/arena/water", rule.Component, DateTime.MaxValue,
                        new SbExInvertedCircleSdfTemplate(StormbloodExtremeCatalog.SeiryuCenter, 19f),
                        StormbloodExtremeCatalog.SeiryuCenter, 0f);
                break;
            case "CoursingRiverForceOfNature":
                var kbCount = ex8CoursingKbs.Count;
                if (kbCount != 0)
                {
                    var k0 = ex8CoursingKbs[0];
                    var slot = SbExSlot(viewer);
                    if (kbCount == 2)
                    {
                        var k1 = ex8CoursingKbs[1];
                        var (s, c) = MathF.SinCos(k1.Direction);
                        var dirX = 25f * s;
                        var dirZ = 25f * c;
                        if (!ImmuneAt(slot, k0.Activation))
                            yield return new("ex8/coursing/both", rule.Component, k0.Activation,
                                new SbExKnockbackInCircleFixedAndAwaySdfTemplate(StormbloodExtremeCatalog.SeiryuCenter, k0.Origin, dirX, dirZ, 10f, 19f),
                                StormbloodExtremeCatalog.SeiryuCenter, 0f);
                        else
                            yield return new("ex8/coursing/imm", rule.Component, k0.Activation,
                                new SbExKnockbackInCircleFixedSdfTemplate(StormbloodExtremeCatalog.SeiryuCenter, dirX, dirZ, 19f),
                                StormbloodExtremeCatalog.SeiryuCenter, 0f);
                    }
                    else
                    {
                        var (s, c) = MathF.SinCos(k0.Direction);
                        yield return new("ex8/coursing/single", rule.Component, k0.Activation,
                            new SbExKnockbackInCircleFixedSdfTemplate(StormbloodExtremeCatalog.SeiryuCenter, 25f * s, 25f * c, 19f),
                            StormbloodExtremeCatalog.SeiryuCenter, 0f);
                    }
                }
                break;
            case "SerpentAscending":
                foreach (var z in SbExTowerNavigation(viewer, rule, ex8SerpentTowers, "ex8/serpent")) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaZone> Ex8BaitStackNavigation(BozjaActor viewer, BozjaRule rule,
        (BozjaActor Source, BozjaActor Target, DateTime Activation, ulong ForbiddenMask, float Range, float HalfWidth)[] baits)
    {
        if (baits.Length == 0) yield break;
        var vSlot = SbExSlot(viewer);
        var isTarget = baits.Any(b => ReferenceEquals(b.Target, viewer));
        var invShapes = new List<ISbExDistanceTemplate>();
        for (var i = 0; i < baits.Length; ++i)
        {
            var b = baits[i];
            if (b.Source.Actor.Dead) continue;
            var origin = b.Source.Actor.Position with { Y = 0f };
            var rot = SbExAngleFromDirection(b.Target.Actor.Position.X - origin.X, b.Target.Actor.Position.Z - origin.Z);
            var (s, c) = MathF.SinCos(rot);
            if (!ReferenceEquals(b.Target, viewer) && !isTarget)
            {
                if (vSlot >= 0 && (b.ForbiddenMask & (1UL << vSlot)) == 0)
                    invShapes.Add(new SbExInvertedRectSdfTemplate(origin, s, c, b.Range, 0f, b.HalfWidth));
                else
                    yield return new($"ex8/{rule.Component}/avoid/{i}", rule.Component, b.Activation,
                        RayRectangleTemplate.Symmetric(b.HalfWidth * 2f, b.Range), origin, rot);
            }
            else if (!ReferenceEquals(b.Target, viewer) && isTarget)
            {
                yield return new($"ex8/{rule.Component}/sep/{i}", rule.Component, b.Activation,
                    RayRectangleTemplate.Symmetric(b.HalfWidth * 4f, b.Range), origin, rot);
            }
            else if (ReferenceEquals(b.Target, viewer))
            {
                var partnerCircles = new List<ISbExDistanceTemplate>();
                foreach (var (ps, p) in SbExLivingParty(true))
                {
                    if (ReferenceEquals(p, viewer) || (b.ForbiddenMask & (1UL << ps)) != 0 || baits.Any(x => ReferenceEquals(x.Target, p)))
                        continue;
                    partnerCircles.Add(new SbExInvertedCircleSdfTemplate(p.Actor.Position with { Y = 0f }, 2f));
                }
                if (partnerCircles.Count != 0)
                    yield return new($"ex8/{rule.Component}/target", rule.Component, b.Activation,
                        new SbExIntersectionSdfTemplate([.. partnerCircles]), origin, 0f);
            }
        }
        if (invShapes.Count != 0)
        {
            yield return new($"ex8/{rule.Component}/share", rule.Component, baits[0].Activation,
                invShapes.Count == 1 ? (GeometryTemplate)invShapes[0] : new SbExUnionSdfTemplate([.. invShapes]),
                baits[0].Source.Actor.Position with { Y = 0f }, 0f);
        }
    }

    private IEnumerable<BozjaDamage> Ex8Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SerpentDescendingSpread":
                foreach (var d in SbExSpreadDamage(ex8Spreads)) yield return d;
                break;
            case "Cursekeeper":
                if (ex8CurseBait is { } cb && Primary != null && !Primary.Actor.Dead
                    && SbExSlot(cb.Target) is >= 0 and var cs)
                    yield return new(1UL << cs, cb.Activation, "Tankbuster");
                break;
            case "KarmicCurse":
                if (ex8KarmicAct != default)
                    yield return new(PartyMask(_ => true), ex8KarmicAct, "Raidwide");
                break;
            case "ForbiddenArts":
                if (ex8ForbiddenArts.Count > 0 && Primary != null && !Primary.Actor.Dead)
                {
                    ulong mask = 0;
                    var act = DateTime.MaxValue;
                    foreach (var fa in ex8ForbiddenArts)
                    {
                        mask |= ulong.MaxValue & ~fa.ForbiddenMask;
                        if (fa.Activation < act) act = fa.Activation;
                    }
                    if (mask != 0)
                        yield return new(mask, act, "Stack");
                }
                break;
            case "BlueBolt":
                if (ex8BlueBolts.Count > 0)
                {
                    ulong mask = 0;
                    var act = DateTime.MaxValue;
                    foreach (var bb in ex8BlueBolts)
                    {
                        if (bb.Enemy.Actor.Dead) continue;
                        mask |= ulong.MaxValue & ~bb.ForbiddenMask;
                        if (bb.Activation < act) act = bb.Activation;
                    }
                    if (mask != 0)
                        yield return new(mask, act, "Stack");
                }
                break;
            case "RedRush":
                if (ex8RedRushBaits.Count > 0 && !ex8RedRushBaits[0].Source.Actor.Dead)
                {
                    ulong mask = 0;
                    foreach (var b in ex8RedRushBaits)
                        if (SbExSlot(b.Target) is >= 0 and var slot)
                            mask |= 1UL << slot;
                    if (mask != 0)
                        yield return new(mask, ex8RedRushBaits[0].Activation, "Raidwide");
                }
                break;
            case "SerpentAscending":
                foreach (var d in SbExTowerDamage(ex8SerpentTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool StopAfterWall)> Ex8Movements(BozjaActor viewer, BozjaRule rule)
    {
        var pos = viewer.Actor.Position with { Y = 0f };
        switch (rule.Component)
        {
            case "RedRushKnockback":
                var vSlot = SbExSlot(viewer);
                if (vSlot is >= 0 and < 8 && ex8RedRushKbs[vSlot] is { } rkb && !ImmuneAt(vSlot, rkb.Activation))
                {
                    var dx = pos.X - rkb.Origin.X;
                    var dz = pos.Z - rkb.Origin.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len > 0f)
                    {
                        var dir = new Vector3(dx / len, 0f, dz / len);
                        yield return (pos, pos + 18f * dir, false);
                    }
                }
                break;
            case "CoursingRiverForceOfNature":
                var slot = SbExSlot(viewer);
                foreach (var kb in ex8CoursingKbs)
                {
                    if (!kb.IgnoreImmunes && ImmuneAt(slot, kb.Activation)) continue;
                    Vector3 dir;
                    if (kb.DirForward)
                    {
                        var (s, c) = MathF.SinCos(kb.Direction);
                        dir = new Vector3(s, 0f, c);
                    }
                    else
                    {
                        var dx = pos.X - kb.Origin.X;
                        var dz = pos.Z - kb.Origin.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len <= 0f) continue;
                        dir = new Vector3(dx / len, 0f, dz / len);
                    }
                    var to = pos + kb.Distance * dir;
                    yield return (pos, to, false);
                    pos = to;
                }
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject)> Ex8DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false);
        foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid is 0x25F1u or 0x25F2u).OrderBy(a => a.BirthOrder))
            yield return (a, false);
    }

    private IEnumerable<BozjaActor> Ex8ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "SerpentDescendingSpread")
            foreach (var s in ex8Spreads) if (!ReferenceEquals(s.Target, viewer)) yield return s.Target;
        else if (rule.Component == "Cursekeeper" && ex8CurseBait is { } cb && !ReferenceEquals(cb.Target, viewer))
            yield return cb.Target;
        else if (rule.Component == "ForbiddenArts")
            foreach (var fa in ex8ForbiddenArts) if (!ReferenceEquals(fa.Target, viewer)) yield return fa.Target;
        else if (rule.Component == "BlueBolt")
            foreach (var bb in ex8BlueBolts) if (!ReferenceEquals(bb.Target, viewer)) yield return bb.Target;
        else if (rule.Component == "RedRush")
            foreach (var b in ex8RedRushBaits) if (!ReferenceEquals(b.Target, viewer)) yield return b.Target;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ex8ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SerpentDescendingSpread":
                if (ex8Spreads.Any(s => ReferenceEquals(s.Target, viewer)))
                    yield return (SbExMakeCast(rule, viewer, new CircleTemplate(5f), viewer.Actor.Position, 0f, default), false);
                break;
            case "Cursekeeper":
                if (ex8CurseBait is { } cb && Primary != null && !Primary.Actor.Dead && ReferenceEquals(cb.Target, viewer))
                    yield return (SbExMakeCast(rule, Primary, new CircleTemplate(4f), viewer.Actor.Position, 0f, cb.Activation), false);
                break;
            case "ForbiddenArts":
                if (Primary != null && !Primary.Actor.Dead)
                    foreach (var fa in ex8ForbiddenArts)
                        if (ReferenceEquals(fa.Target, viewer))
                            yield return (SbExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(8f, 84.4f),
                                Primary.Actor.Position, SbExAngleFromDirection(viewer.Actor.Position.X - Primary.Actor.Position.X, viewer.Actor.Position.Z - Primary.Actor.Position.Z), fa.Activation), false);
                break;
            case "BlueBolt":
                foreach (var bb in ex8BlueBolts)
                    if (!bb.Enemy.Actor.Dead && ReferenceEquals(bb.Target, viewer))
                        yield return (SbExMakeCast(rule, bb.Enemy, RayRectangleTemplate.Symmetric(5f, 83f),
                            bb.Enemy.Actor.Position, SbExAngleFromDirection(viewer.Actor.Position.X - bb.Enemy.Actor.Position.X, viewer.Actor.Position.Z - bb.Enemy.Actor.Position.Z), bb.Activation), false);
                break;
            case "RedRush":
                foreach (var b in ex8RedRushBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                        yield return (SbExMakeCast(rule, b.Source, RayRectangleTemplate.Symmetric(5f, 82.6f),
                            b.Source.Actor.Position, SbExAngleFromDirection(viewer.Actor.Position.X - b.Source.Actor.Position.X, viewer.Actor.Position.Z - b.Source.Actor.Position.Z), b.Activation), false);
                break;
            case "Kanabo":
                foreach (var t in ex8KanaboTethers)
                    if (ReferenceEquals(t.Player, viewer))
                        yield return (SbExMakeCast(rule, t.Enemy, new FanTemplate(45f, 60f * MathConstants.DegToRad),
                            t.Enemy.Actor.Position, SbExAngleFromDirection(viewer.Actor.Position.X - t.Enemy.Actor.Position.X, viewer.Actor.Position.Z - t.Enemy.Actor.Position.Z), ex8KanaboAct), false);
                break;
            case "SerpentAscending":
                var slot = SbExSlot(viewer);
                foreach (var t in ex8SerpentTowers)
                {
                    var forbidden = slot >= 0 && (t.ForbiddenMask & (1UL << slot)) != 0;
                    var count = SbExLivingParty(true).Count(p => (t.ForbiddenMask & (1UL << p.Slot)) == 0 && SbExInCircle(p.Actor.Actor.Position, t.Position, t.Radius));
                    yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation),
                        !forbidden && count >= t.MinSoakers && count <= t.MaxSoakers);
                }
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ex8ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "BlueBoltStretch")
        {
            foreach (var (player, enemy) in ex8BlueStretchTethers)
                if (ReferenceEquals(player, viewer))
                {
                    var safe = DistanceSquared(player.Actor.Position, enemy.Actor.Position) >= 25f * 25f;
                    yield return (player.Actor.Position, enemy.Actor.Position, safe);
                }
        }
        else if (rule.Component == "Kanabo")
        {
            foreach (var t in ex8KanaboTethers)
                if (ReferenceEquals(t.Player, viewer))
                    yield return (t.Player.Actor.Position, t.Enemy.Actor.Position, true);
        }
    }
}
