using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCrescentCE => CrescentCECatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal bool IsBlackRegiment => Definition.Key == "CE101BlackRegiment";
    internal bool IsTimesBygone => Definition.Key == "CE102FromTimesBygone";
    internal bool IsExtremePrejudice => Definition.Key == "CE103WithExtremePrejudice";
    internal bool IsCalamityBound => Definition.Key == "CE108CalamityBound";
    internal bool HasCrescentCEDrawing => IsCrescentCE && Primary != null && !Completed;
    internal CrescentLockedAoeQueue CrescentBeaks { get; private set; } = new(double.PositiveInfinity);
    internal CrescentLockedAoeQueue CrescentMirrors { get; private set; } = new(5d);
    internal CrescentLockedAoeQueue CrescentSwells { get; private set; } = new(4.8d, true);
    internal CrescentArcaneOrbs CrescentOrbs { get; private set; } = new();
    internal BozjaActor? CrescentBlackStar { get; private set; }
    internal List<BozjaExaflare> CrescentExaflares { get; } = [];
    internal Dictionary<BozjaRule, DateTime> CrescentRaidwides { get; } = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> crescentViews = [];
    private readonly List<BozjaAoe> crescentExaflareViews = [];
    private readonly Dictionary<uint, List<BozjaActor>> crescentEnemies = [];
    private int crescentExaflareVersion;
    private int crescentLastExaflareVersion = -1;
    private int crescentLastExaflareCount = -1;
    private long crescentBaitGeneration;

    private void ClearCrescentCE()
    {
        if (!IsCrescentCE) return;
        ClearCrescentOverrides();
        ClearCrescentProjections();
        ClearCrescentNext();
        ClearCrescentDisplacements();
        ClearCrescentHydra();
        ClearCrescentMage();
        ClearCrescentMouths();
        ClearCrescentHair();
        ClearCrescentCursed();
        ClearCrescentWeb();
        ClearCrescentFolios();
        ClearCrescentAppalling();
        ClearCrescentTiny();
        CrescentBeaks = new(double.PositiveInfinity);
        CrescentMirrors = new(5d);
        CrescentSwells = new(4.8d, true);
        CrescentOrbs = new();
        CrescentBlackStar = null;
        CrescentExaflares.Clear();
        CrescentRaidwides.Clear();
        crescentViews.Clear();
        crescentExaflareViews.Clear();
        crescentEnemies.Clear();
        crescentExaflareVersion = 0;
        crescentLastExaflareVersion = crescentLastExaflareCount = -1;
        crescentBaitGeneration = 0;
    }

    private void CrescentCECreated(BozjaActor actor)
    {
        if (!Active || !IsCalamityBound || !actor.NativeNpc || actor.Actor.Oid != 0x1EBCFC) return;
        var rule = Definition.Rules.Single(r => r.Component == "Seals");
        Casts.Add(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, DateTime.MaxValue));
    }

    private void BeginCrescentCERule(BozjaRule rule, BozjaActor actor)
    {
        if (IsCrescentTiny)
        {
            BeginCrescentTinyRule(rule, actor);
            return;
        }
        if (IsCrescentAppalling)
        {
            BeginCrescentAppallingRule(rule, actor);
            return;
        }
        BeginCrescentOverrideRule(rule, actor);
        BeginCrescentProjectionRule(rule, actor);
        if (rule.Component == "Seals") CrescentCECreated(actor);
        if (actor.Cast != null) Start(actor, rule);
        BeginCrescentProjectionStatuses(rule, actor);
        BeginCrescentNextRule(rule, actor);
        BeginCrescentDisplacementRule(rule, actor);
        BeginCrescentMageRule(rule, actor);
        BeginCrescentHairRule(rule, actor);
        BeginCrescentCursedRule(rule, actor);
        if (IsCrescentWeb && rule.Component == "ArachnidWeb" && actor.ObservedTether.Target != 0)
            CrescentWebTether(actor, actor.ObservedTether, false);
        if (rule.Component == "RockSlideStoneSwell" && actor.ObservedTether.Target != 0)
            CrescentCETether(actor, actor.ObservedTether);
    }

    private bool StartCrescentCE(BozjaActor actor, BozjaRule rule)
    {
        if (IsCrescentFolios && rule.Component == "BookDropTower")
        {
            StartCrescentFolios(actor, rule);
            return true;
        }
        if (!IsCrescentCE || rule.Kind != BozjaRuleKind.Artillery) return false;
        var cast = actor.Cast!;
        StartCrescentOverride(actor, rule);
        StartCrescentProjection(actor, rule);
        StartCrescentNext(actor, rule);
        StartCrescentDisplacement(actor, rule);
        StartCrescentHydra(actor, rule);
        StartCrescentMage(actor, rule);
        StartCrescentMouths(actor, rule);
        StartCrescentHair(actor, rule);
        StartCrescentCursed(actor, rule);
        StartCrescentWeb(actor, rule);
        StartCrescentAppalling(actor, rule);
        StartCrescentTiny(actor, rule);
        StartCrescentFolios(actor, rule);
        switch (rule.Component)
        {
            case "ChocoSlaughter":
                if (cast.ActionId == 41151)
                {
                    var (sin, cos) = Math.SinCos(actor.Actor.Rotation);
                    CrescentExaflares.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, Activation(actor)),
                        new Vector3((float)sin, 0, (float)cos) * 5f, 5, 3, 1.1d));
                }
                break;
            case "ArcaneOrb":
                if (cast.ActionId == 41134) CrescentOrbs.Reset();
                if (cast.ActionId == 41135) CrescentOrbs.Add(cast.Location, Now);
                break;
            case "MythicMirror":
                var shape = cast.ActionId switch
                {
                    41130 => (GeometryTemplate)new CircleTemplate(26),
                    41133 => new FanTemplate(60, 2f * (45f * (MathF.PI / 180f))),
                    _ => new DungeonCrossTemplate(100, 5),
                };
                CrescentMirrors.Add(actor.Actor.Id, shape, cast.Location, cast.Rotation ?? 0, Activation(actor));
                break;
            case "ArcaneLight":
            case "SundersealRoar":
            case "Gigaflare":
                if (cast.ActionId == rule.Actions[0]) CrescentRaidwides[rule] = Activation(actor, .9d);
                break;
            case "AgitatedGroan":
                if (cast.ActionId == 41188) CrescentRaidwides[rule] = Activation(actor, .9d);
                break;
            case "TheGripOfPoison":
                if (cast.ActionId == 41333) CrescentRaidwides[rule] = Activation(actor, .9f);
                break;
        }
        return true;
    }

    private bool FinishCrescentCE(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (IsCrescentFolios && rule.Component == "BookDropTower")
        {
            if (actor.NativeNpc && rule.Actions.Contains(spell.ActionId)) FinishCrescentFolios(actor, rule, spell);
            return true;
        }
        if (!IsCrescentCE || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (IsCompanyOfStone && actor.NativeNpc && rule.Component == "LineOfFireSpiritSlingCageOfFire")
        {
            CrescentKnights.Rects.Finish(actor.Actor.Id);
            return true;
        }
        if (!actor.NativeNpc || !rule.Actions.Contains(spell.ActionId)) return true;
        FinishCrescentOverride(actor, rule, spell);
        FinishCrescentProjection(actor, rule, spell);
        FinishCrescentNext(actor, rule, spell);
        FinishCrescentDisplacement(actor, rule, spell);
        FinishCrescentHydra(actor, rule, spell);
        FinishCrescentMage(actor, rule, spell);
        FinishCrescentMouths(actor, rule, spell);
        FinishCrescentHair(actor, rule, spell);
        FinishCrescentCursed(actor, rule, spell);
        FinishCrescentWeb(actor, rule, spell);
        FinishCrescentAppalling(actor, rule, spell);
        FinishCrescentTiny(actor, rule, spell);
        FinishCrescentFolios(actor, rule, spell);
        if (rule.Component == "ChocoBeak") CrescentBeaks.Finish(actor.Actor.Id);
        if (rule.Component == "MythicMirror") CrescentMirrors.Finish(actor.Actor.Id);
        if (rule.Component == "RockSlideStoneSwell") CrescentSwells.Finish(actor.Actor.Id);
        return true;
    }

    private void CrescentCEEffect(BozjaActor caster, uint action, ulong target, Vector3? position, uint globalSequence, ushort? rotationInt, int targetCount)
    {
        if (!IsCrescentCE) return;
        CrescentNextEffect(caster, action, globalSequence);
        CrescentDisplacementEffect(caster, action, globalSequence, rotationInt);
        CrescentHydraEffect(caster, action, globalSequence);
        CrescentMageEffect(caster, action, globalSequence);
        CrescentMouthsEffect(caster, action, globalSequence);
        CrescentHairEffect(caster, action, position, globalSequence, rotationInt, targetCount);
        CrescentCursedEffect(caster, action, globalSequence);
        CrescentWebEffect(caster, action, target, globalSequence);
        CrescentFoliosEffect(caster, action, globalSequence);
        CrescentAppallingEffect(caster, action, globalSequence, rotationInt);
        CrescentTinyEffect(caster, action, globalSequence);
        CrescentOverrideEffect(action);
        CrescentProjectionEffect(caster, action, target, position);
        if (IsTimesBygone && action == 41136) CrescentOrbs.Effect();
        foreach (var rule in CrescentRaidwides.Keys.ToArray())
            if (rule.Actions[1] == action) CrescentRaidwides.Remove(rule);
        if (!IsBlackRegiment || action is not (41151 or 41152)) return;
        var casterPosition = caster.Actor.Position with { Y = 0 };
        var index = CrescentExaflares.FindIndex(l => AlmostEqual(l.Cast.Origin, casterPosition));
        if (index < 0) return;
        var line = CrescentExaflares[index];
        ++crescentExaflareVersion;
        line.Cast = line.Cast with { Origin = casterPosition + line.Advance, Activation = Now.AddSeconds(line.Interval) };
        if (--line.Left == 0) CrescentExaflares.RemoveAt(index);
    }

    private void CrescentCETimeline(BozjaActor actor, ushort id)
    {
        ForkedMagicExtremeTimeline(actor, id);
        if (Active && IsRebelliousFamiliar) CrescentRuby.Timeline(actor, id, Center);
        if (Active && IsBlackRegiment && id == 0x11D1 && actor.Actor.Oid == 0x46A8)
            CrescentBeaks.Add(actor.Actor.Id, RayRectangleTemplate.Symmetric(4, 50),
                DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(9.1d));
    }

    private void CrescentCETether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        ForkedAevisTether(source, tether);
        CrescentWebTether(source, tether, false);
        CrescentAppallingTether(source, tether);
        CrescentTinyTether(source, tether, false);
        if (Active && IsOnTheHunt && tether.Id == 312) CrescentHunt.Tether(Actors.GetValueOrDefault(tether.Target), Center, Now);
        if (!Active || !IsExtremePrejudice || tether.Id is not (303 or 304 or 306)) return;
        var actor = tether.Id == 306 ? source : Actors.GetValueOrDefault(tether.Target);
        if (actor == null) return;
        CrescentSwells.Add(actor.Actor.Id, tether.Id == 304 ? new DungeonCrossTemplate(40, 5) : new CircleTemplate(16),
            DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), tether.Id == 306 ? 0 : actor.Actor.Rotation,
            Now.AddSeconds(6.1d));
    }

    private void CrescentCEAnimation(ulong source, uint state)
    {
        CrescentAppallingAnimation(source, state);
        if (Active && IsRebelliousFamiliar && Actors.GetValueOrDefault(source) is { } wall)
            CrescentRuby.Animation(wall, state, Center, Now);
        if (Active && IsCrawlingDeath && Actors.GetValueOrDefault(source) is { } claw)
            CrescentClaws.Animation(claw, state, Now);
        if (!Active || !IsCalamityBound || state != 0x00040008
            || Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EBCFC } actor) return;
        var position = actor.Actor.Position with { Y = 0 };
        var index = Casts.FindIndex(c => c.Rule.Component == "Seals" && c.Origin == position);
        if (index >= 0) Casts.RemoveAt(index);
    }

    private void UpdateCrescentCE()
    {
        if (!IsCrescentCE) return;
        if (!Active) return;
        UpdateCrescentNext();
        UpdateCrescentDisplacements();
        UpdateCrescentHydra();
        UpdateCrescentMage();
        UpdateCrescentMouths();
        UpdateCrescentHair();
        UpdateCrescentCursed();
        UpdateCrescentWeb();
        UpdateCrescentFolios();
        UpdateCrescentAppalling();
        UpdateCrescentTiny();
        if (IsCompanyOfStone && !CrescentEnemies(0x471E).Any(a => !a.Destroyed)
            && (CrescentMegaloknight == null || CrescentMegaloknight.Destroyed || CrescentMegaloknight.Actor.Dead))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
            ClearCrescentCE();
            return;
        }
        if (IsCompanyOfStone)
        {
            CrescentMegaloknight ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x4720);
            CrescentKnights.Update(Now, ref serial);
        }
        // StateMachine.Update runs before UpdateModule and component Update.
        // An unresolved BlackStar cache therefore satisfies the source's null
        // completion branch before the first active module update.
        if (IsBlackRegiment && !CrescentEnemies(0x46A8).Any(a => !a.Destroyed)
            && (CrescentBlackStar == null || CrescentBlackStar.Destroyed || CrescentBlackStar.Actor.Dead))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
            ClearCrescentCE();
            return;
        }
        if (IsBlackRegiment) CrescentBlackStar ??= Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x46A5);
        if (IsTimesBygone)
            foreach (var cast in Casts.Where(c => c.Rule.Component is "LotsCastSpread" or "LotsCastTB"))
                if (cast.Target is { } old && Actors.GetValueOrDefault(old.Actor.Id) is { } current)
                    cast.Target = current;
        if (crescentLastExaflareCount != CrescentExaflares.Count || crescentLastExaflareVersion != crescentExaflareVersion)
        {
            crescentExaflareViews.Clear();
            BozjaExaflarePublication.Publish(CrescentExaflares, Now, crescentExaflareViews, ref serial);
            crescentLastExaflareCount = CrescentExaflares.Count;
            crescentLastExaflareVersion = crescentExaflareVersion;
        }
    }

    private IEnumerable<BozjaAoe> CrescentCEVisible(BozjaRule rule, BozjaActor? viewer = null)
    {
        if (!IsCrescentCE) yield break;
        if (rule.Component == "ChocoSlaughter")
            foreach (var aoe in crescentExaflareViews) yield return aoe;
        IEnumerable<SuperiorFlightAoe> values = rule.Component switch
        {
            "ChocoBeak" => CrescentBeaks.Visible,
            "MythicMirror" => CrescentMirrors.Visible,
            "RockSlideStoneSwell" => CrescentSwells.Visible,
            "ArcaneOrb" => CrescentOrbs.Visible,
            _ => CrescentOverrideVisible(rule),
        };
        foreach (var live in CrescentDisplacementLiveViews(rule)) yield return live;
        foreach (var live in CrescentMouthsLiveViews(rule)) yield return live;
        foreach (var live in CrescentCursedLiveViews(rule)) yield return live;
        foreach (var live in CrescentAppallingLiveViews(rule)) yield return live;
        foreach (var live in CrescentTinyVisible(rule)) yield return live;
        values = values.Concat(CrescentNextVisible(rule, viewer)).Concat(CrescentDisplacementVisible(rule))
            .Concat(CrescentHydraVisible(rule)).Concat(CrescentMageVisible(rule)).Concat(CrescentMouthsVisible(rule))
            .Concat(CrescentHairVisible(rule)).Concat(CrescentCursedVisible(rule)).Concat(CrescentWebVisible(rule)).Concat(CrescentFoliosVisible(rule, viewer));
        foreach (var aoe in values)
        {
            if (IsNoiseComplaint && rule.Component == "RushingRumbleRampage" && CrescentNoise.ShowBait)
            {
                if (crescentBaitGeneration == 0) crescentBaitGeneration = ++serial;
                yield return new(new(crescentBaitGeneration, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape }, aoe.Danger, aoe.Risky);
                continue;
            }
            if (!crescentViews.TryGetValue(aoe, out var cast))
                crescentViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape });
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    private IEnumerable<BozjaZone> CrescentCENavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentCE) yield break;
        foreach (var aoe in CrescentCEVisible(rule, viewer).Where(a => a.Risky && rule.Component != "UnbowedSpirit"
            && !CrescentDisplacementOwnNavigation(rule) && !(IsCrescentMouths && rule.Component == "VenomPuddles")
            && !(IsCrescentCursed && rule.Component == "ZombieGas")
            && !(IsCrescentFolios && rule.Component == "BasicAOEs")
            && !(IsCrescentAppalling && rule.Component == "AppallingAOEs")
            && !(IsCrescentTiny && rule.Component == "DiminutiveDualcast")))
            yield return new($"crescent/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (IsTimesBygone && rule.Component == "ArcaneOrb" && CrescentOrbs.Count != 0)
            yield return new("crescent/orb/center", rule.Component, Now.AddSeconds(8d), new CircleTemplate(6.6f), Center, 0);
        foreach (var zone in CrescentNextNavigation(rule)) yield return zone;
        foreach (var zone in CrescentDisplacementNavigation(viewer, rule)) yield return zone;
        foreach (var zone in CrescentMageNavigation(rule)) yield return zone;
        foreach (var zone in CrescentHairNavigation(rule)) yield return zone;
        foreach (var zone in CrescentCursedNavigation(viewer, rule)) yield return zone;
        foreach (var zone in CrescentFoliosBasicNavigation(rule)) yield return zone;
        foreach (var zone in CrescentAppallingNavigation(viewer, rule)) yield return zone;
        foreach (var zone in CrescentTinyNavigation(rule)) yield return zone;
        if (IsCrescentWeb && rule.Component == "LethalBoundary")
            yield return new("crescent/web/boundary", rule.Component, default, new DonutTemplate(19.5f, 30), Center, 0);
        if (IsCrescentMouths && rule.Component == "VenomSpread")
            foreach (var zone in CrescentVenom.FinalNavigation(rule.Component)) yield return zone;
        if (IsCrescentMouths && rule.Component == "VenomPuddles")
            foreach (var aoe in CrescentMouthsLiveViews(rule))
                yield return new("crescent/puddle/" + aoe.Cast.Generation, rule.Component, default,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, Obstacle: true);
        foreach (var zone in CrescentOverrideNavigation(rule)) yield return zone;
        foreach (var zone in CrescentProjectionNavigation(viewer, rule)) yield return zone;
    }

    internal IEnumerable<BozjaActor> CrescentCEDrawEnemies()
    {
        if (!HasCrescentCEDrawing) yield break;
        if (IsAlabasterGuardian)
        {
            if (Primary != null) yield return Primary;
            foreach (var add in CrescentEnemies(0x4BBF)) yield return add;
            yield break;
        }
        if (IsCrescentTiny)
        {
            if (Primary != null) yield return Primary;
            foreach (var oid in new uint[] { 0x4C74, 0x4C73 })
                foreach (var enemy in CrescentEnemies(oid)) yield return enemy;
            yield break;
        }
        var oids = IsBlackRegiment ? new uint[] { 0x46A7, 0x46A6, 0x46A9 }
            : IsCompanyOfStone ? [0x471Eu, 0x471Fu] : IsSharkAttack ? [0x4705u]
            : IsExtremePrejudice ? [0x46E2u] : IsCalamityBound ? [0x46CBu]
            : IsCrescentAppalling ? [0x4D90u] : IsCrescentFolios ? [0x4BD6u, 0x4BD5u, 0x4BD4u, 0x4BD7u] : IsCrescentWeb ? [0x4DFBu] : IsCrescentCursed ? [0x4C48u] : IsCrescentMouths ? [0x4BCCu] : IsCrescentHair ? [0x4BB9u, 0x4BBAu] : [];
        foreach (var oid in oids)
            foreach (var enemy in CrescentEnemies(oid)) yield return enemy;
        if (IsBlackRegiment)
        {
            if (CrescentBlackStar != null) yield return CrescentBlackStar;
        }
        else if (IsCompanyOfStone)
        {
            if (CrescentMegaloknight != null) yield return CrescentMegaloknight;
        }
        else if (Primary != null) yield return Primary;
    }

    private List<BozjaActor> CrescentEnemies(uint oid)
    {
        if (!crescentEnemies.TryGetValue(oid, out var list))
            crescentEnemies.Add(oid, list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
        return list;
    }

    private int? CrescentCETargetPriority(ReplayActorState actor)
    {
        if (IsCrescentTiny && actor.Oid == 0x4C74 && CrescentTinyComets.Focus.Any(a => a.Actor.Id == actor.Id)) return 2;
        if (IsCrescentWeb) return actor.Oid == 0x4DFB ? 1 : 0;
        if (IsAlabasterGuardian) return actor.Oid == 0x4BBF ? 1 : 0;
        if (IsExtremePrejudice) return actor.Oid == 0x46E2 ? 1 : 0;
        if (IsCalamityBound) return actor.Oid == 0x46CB ? 1 : 0;
        if (IsCrescentHair)
        {
            if (actor.Oid == 0x4BBA) return -1;
            if (actor.Oid == 0x4BB9) return CrescentGarrotes.Contains(actor.Id) ? 3 : -1;
        }
        return null;
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> CrescentCEPriorityPlayers(BozjaActor viewer)
    {
        if (!Active || !IsTimesBygone) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => c.Rule.Component == "LotsCastSpread" && ReferenceEquals(c.Target, actor));
            if (danger || Casts.Any(c => c.Rule.Component == "LotsCastTB" && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor, danger);
        }
    }
}
