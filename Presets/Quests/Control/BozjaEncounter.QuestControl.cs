using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsQuestControl => IsArdbert || IsVariantDrakes || IsMagitekVanguard || IsPhronesis || IsImmaculateWarrior || IsZenosP2 || IsQuestActorBatch || IsRoleDefense || QuestControlCatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal bool IsHunterQuest => Definition.Key == "AHunterTrue";
    internal bool IsAndromalius => Definition.Key == "Andromalius";
    internal bool IsScarmiglioneP2 => Definition.PrimaryOid == 0x39B7 && IsQuestControl;
    internal bool IsTerminusVanquisher => Definition.Key == "TerminusVanquisher";
    internal bool HasQuestControlDrawing => IsQuestControl && Primary != null && !Completed;
    internal int ControlPhase { get; private set; }
    internal int ControlArenaChanges { get; private set; }
    internal int HunterLineCasts { get; private set; }
    internal DateTime ControlRaidwide { get; private set; }
    internal BozjaCast? ControlShield { get; private set; }
    internal BozjaCast? ControlArenaWarning { get; private set; }
    internal HunterDawnlitBolt HunterBolt { get; private set; } = new();
    internal AndromaliusStraightSpindle ControlSpindle { get; private set; } = new();
    private readonly Dictionary<uint, List<BozjaActor>> controlEnemies = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> controlViews = new(ReferenceEqualityComparer.Instance);

    private List<BozjaActor> ControlEnemies(uint oid)
    {
        if (!controlEnemies.TryGetValue(oid, out var list))
            controlEnemies.Add(oid, list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
        return list;
    }

    private void ClearQuestControl()
    {
        if (!IsQuestControl) return;
        ControlPhase = ControlArenaChanges = HunterLineCasts = 0;
        ControlRaidwide = default;
        ControlShield = ControlArenaWarning = null;
        HunterBolt = new();
        ControlSpindle = new();
        controlEnemies.Clear();
        controlViews.Clear();
        ClearRoleDefense();
        ClearQuestActors();
        ClearImmaculateWarrior();
        ClearPhronesis();
        ClearVanguard();
        ClearVariantDrakes();
        ClearArdbert();
    }

    private void BeginQuestControlRule(BozjaRule rule, BozjaActor actor)
    {
        // ActivateComponent replays one component over the actor collection,
        // then proceeds to the next component. Created and cast callbacks must
        // retain this order, including RushBait's initial tether callback.
        ControlCreatedForRule(actor, rule);
        if (IsRoleDefense && rule.Component == "Fractures")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) RoleDefenseStatus(actor, status, true);
        if (IsDreams && rule.Component == "Daggerflight" && actor.ObservedTether.Target != 0)
            RoleDefenseTether(actor, actor.ObservedTether, false);
        if (rule.Kind == BozjaRuleKind.ChargeTether && actor.ObservedTether.Id != 0)
            CavalryTethered(actor, actor.ObservedTether);
        if (IsPhronesis && actor.ObservedTether.Id != 0)
        {
            if (rule.Component == "HollowTether") SeekerTether(actor, actor.ObservedTether, false);
            if (rule.Component == "LightningGlobe") PhronesisTether(actor, actor.ObservedTether);
        }
        if (actor.Cast != null) Start(actor, rule);
        if (IsSoroban && rule.Component == "ExplosiveTataru" && actor.ObservedTether.Id != 0)
            SorobanTether(actor, actor.ObservedTether);
        if (rule.Kind == BozjaRuleKind.AllianceKnockback)
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
    }

    private void QuestControlCreated(BozjaActor actor)
    {
        if (!IsQuestControl) return;
        controlEnemies.GetValueOrDefault(actor.Actor.Oid)?.Add(actor);
        if (Active)
            foreach (var rule in ActiveRules) ControlCreatedForRule(actor, rule);
    }

    private void ControlCreatedForRule(BozjaActor actor, BozjaRule rule)
    {
        if (!actor.NativeNpc) return;
        ImmaculateCreated(actor, rule);
        if (IsAndromalius && actor.Actor.Oid == 0x1EB87A)
        {
            if (rule.Component == "VoidEvocation") ControlRaidwide = Now.AddSeconds(5.1d);
            if (rule.Component == "Shield")
                ControlShield = new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, default);
        }
        if (IsScarmiglioneP2 && actor.Actor.Oid == 0x1EB762 && rule.Component == "Shield")
            ControlShield = new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, default);
    }

    private bool StartQuestControl(BozjaActor actor, BozjaRule rule)
    {
        if (!IsQuestControl) return false;
        if (StartArdbert(actor, rule)) return true;
        if (StartImmaculate(actor, rule)) return true;
        if (StartVanguard(actor, rule)) return true;
        if (StartRoleDefense(actor, rule)) return true;
        var spell = actor.Cast!;
        if (IsSoroban && rule.Component == "ExplosiveTataru") SorobanStart(actor);
        if (IsHunterQuest && rule.Kind == BozjaRuleKind.SeekerLine) return true;
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "NinefoldCurse" when spell.ActionId == 37081:
                ControlRaidwide = Activation(actor, 2d);
                break;
            case "CursedNoise" when spell.ActionId == 30026:
                ControlRaidwide = Activation(actor, .1d);
                break;
            case "ArenaChange" when ControlArenaChanges == 0:
                ControlArenaWarning = new(++serial, rule, actor, Center, 0, Activation(actor, .7d))
                    { ShapeOverride = new DonutTemplate(18, 20) };
                break;
            case "DawnlitBolt":
                HunterBolt.Start(spell.ActionId, spell.Location, Activation(actor));
                break;
            case "StraightSpindle":
                ControlSpindle.Start(actor.Actor.Id, spell.ActionId, spell.Location,
                    spell.Rotation ?? 0, Activation(actor));
                break;
            case "Decay":
                Casts.Add(new(++serial, rule, actor, spell.Location, 0, Activation(actor)));
                break;
        }
        return true;
    }

    private bool FinishQuestControl(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsQuestControl) return false;
        if (FinishImmaculate(actor, rule, spell)) return true;
        if (FinishRoleDefense(actor, rule, spell)) return true;
        if (IsHunterQuest && rule.Kind == BozjaRuleKind.SeekerLine) return true;
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (!actor.NativeNpc) return true;
        if (rule.Component == "StraightSpindle") ControlSpindle.Finish(actor.Actor.Id, spell.ActionId);
        if (rule.Component == "Shield" && IsAndromalius && spell.ActionId == 31823) ControlShield = null;
        if (rule.Component == "Decay" && spell.ActionId == 32857)
        {
            var index = Casts.FindIndex(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
            if (index >= 0) Casts.RemoveAt(index);
        }
        return true;
    }

    private void QuestControlEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsQuestControl) return;
        RoleDefenseEffect(caster, action);
        VanguardEffect(caster, action);
        ImmaculateEffect(caster, action, target, position);
        if (IsSoroban && action == 11513) SorobanShield = null;
        if (IsHunterQuest)
        {
            if (action == 37082) ControlRaidwide = default;
            if (position is { } point) HunterBolt.Effect(action, point);
            if (action == 37054 && Actors.GetValueOrDefault(target) is { } marked)
            {
                var rule = Definition.Rules.Single(r => r.Component == "RushLineStack");
                SeekerLines.Add(new(++serial, rule, caster, default, 0, Now.AddSeconds(4.9d)) { Target = marked });
            }
            if (action == 37088 && ++HunterLineCasts >= 1 && SeekerLines.Count != 0)
            {
                SeekerLines.RemoveAt(0);
                --HunterLineCasts;
            }
        }
        if (IsAndromalius && action == 31823 || IsScarmiglioneP2 && action == 30027)
            ControlRaidwide = default;
    }

    internal void ControlEState(ulong source, ushort state)
    {
        if (Active && IsSoroban && state == 2 && Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EA9C7 } shield)
            SorobanShield = shield;
        if (Active && IsScarmiglioneP2 && state == 4
            && Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EB762 })
            ControlShield = null;
    }

    private void QuestControlMap(byte index, uint state)
    {
        if (!Active || !IsScarmiglioneP2 || ControlArenaChanges != 0 || index != 1 || state != 0x00020001) return;
        ++ControlArenaChanges;
        ControlArenaWarning = null;
        Arena = QuestControlArenas.ScarmiglioneP2Shrunk;
        Center = QuestControlArenas.ScarmiglioneP2ShrunkCenter;
    }

    private void UpdateQuestControl()
    {
        UpdateVariantDrakes();
        UpdateArdbert();
        if (IsMagitekVanguard && Active)
        {
            if (Primary is { } vanguard && PrimaryPhaseComplete(vanguard))
            {
                ClearVanguard();
                Casts.Clear();
                Active = false;
                Completed = true;
            }
            else VanguardTimeline?.Update();
        }
        UpdateRoleDefense();
        UpdateImmaculateWarrior();
        UpdatePhronesis();
        if (!Active || !IsTerminusVanquisher) return;
        if (ControlPhase == 0 && Primary is { } primary && PrimaryPhaseComplete(primary))
        {
            ControlPhase = 1;
            Casts.Clear();
            // P2 constructs a new Knockback component. Cached immunity from
            // P1's former occupants must not survive a party slot exchange.
            Array.Clear(immunity);
            foreach (var rule in ActiveRules)
                foreach (var actor in Actors.Values) BeginQuestControlRule(rule, actor);
        }
        // The source's lazy BossP2 accessor indexes its first entry. Do not
        // substitute another enemy or complete on HP0 in the second phase.
        if (ControlPhase == 1 && ControlEnemies(0x35EF)[0] is { } second
            && (second.Destroyed || second.Actor.Dead))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
        }
    }

    private IEnumerable<BozjaAoe> QuestControlVisible(BozjaRule rule)
    {
        if (!IsQuestControl) yield break;
        foreach (var aoe in ArdbertVisible(rule)) yield return aoe;
        foreach (var aoe in PhronesisVisible(rule)) yield return aoe;
        foreach (var aoe in ImmaculateVisible(rule)) yield return aoe;
        foreach (var aoe in RoleDefenseVisible(rule)) yield return aoe;
        if (rule.Component == "Shield" && ControlShield is { } shield)
            yield return new(shield, false, true, true);
        if (rule.Component == "ArenaChange" && ControlArenaWarning is { } warning)
            yield return new(warning, false, true);
        var values = rule.Component == "DawnlitBolt" ? HunterBolt.Aoes
            : rule.Component == "StraightSpindle" ? ControlSpindle.Visible : Enumerable.Empty<SuperiorFlightAoe>();
        foreach (var aoe in values)
        {
            if (!controlViews.TryGetValue(aoe, out var cast))
                controlViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape });
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    internal IEnumerable<BozjaCast> ControlCleaves(BozjaRule rule)
    {
        if (!Active || !IsTerminusVanquisher || rule.EnemyOid == 0) yield break;
        foreach (var enemy in ControlEnemies(rule.EnemyOid))
        {
            if (enemy.Actor.Dead || !enemy.Actor.Targetable || enemy.RawCast != null
                || Actors.GetValueOrDefault(enemy.Actor.TargetId) is not { } target) continue;
            var from = DungeonEncounter.QuantizedDungeonPosition(enemy.Actor.Position);
            var delta = target.Actor.Position - enemy.Actor.Position;
            yield return new(-enemy.BirthOrder, rule, enemy, from, MathF.Atan2(delta.X, delta.Z), default) { Target = target };
        }
    }

    private IEnumerable<BozjaHint> QuestControlHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsQuestControl) yield break;
        foreach (var hint in RoleDefenseHints(viewer, rule)) yield return hint;
        foreach (var hint in PhronesisHints(viewer, rule)) yield return hint;
        if (IsSoroban && rule.Component == "ExplosiveTataru" && SorobanTataru is { } tataru
            && DistanceSquared(viewer.Actor.Position, tataru.Actor.Position) <= 36)
            yield return new("GTFO from Tataru!");
        if (rule.Component == "Shield" && ControlShield is { } shield)
            yield return new("Go under shield!", !shield.Contains(viewer.Actor.Position));
        if (ControlCleaves(rule).Any(c => !ReferenceEquals(c.Target, viewer)
            && (c with { Origin = c.Source.Actor.Position with { Y = 0 } })
                .Contains(DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position))))
            yield return new("GTFO from cleave!");
    }

    private bool ControlGenericNavigation(BozjaRule rule)
    {
        if (IsHunterQuest && rule.Component == "FallingDusk")
            return ControlEnemies(0x4204).FirstOrDefault() is { Actor.Dead: false };
        if (IsScarmiglioneP2 && rule.Component == "BlightedSwathe")
            return ControlEnemies(0x39BB).Any(a => a.Actor.Dead);
        return true;
    }

    private IEnumerable<BozjaZone> QuestControlNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsQuestControl) yield break;
        foreach (var zone in RoleDefenseNavigation(viewer, rule)) yield return zone;
        foreach (var zone in QuestActorNavigation(rule)) yield return zone;
        foreach (var aoe in VanguardVisible(viewer, rule))
            yield return new($"vanguard/mine/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        foreach (var zone in PhronesisHollowNavigation(rule)) yield return zone;
        foreach (var aoe in QuestControlVisible(rule).Where(a => a.Risky && !(IsPhronesis && rule.Component == "Hollow") && !(IsRoleDefense && rule.Component is "CradleOfTheSleepless" or "MagitekMissile")))
            yield return rule.Component == "Shield"
                ? new($"control/shield/{aoe.Cast.Generation}", rule.Component, default, null, default, 0, [aoe.Cast.Origin], 5)
                : new($"control/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Kind == BozjaRuleKind.AllianceKnockback && Casts.FirstOrDefault(c => c.Rule == rule) is { } kb)
        {
            if (IsZenosP2)
                yield return new("control/swell", rule.Component, default, null, default, 0, [Center], 8);
            if (IsHunterQuest)
                yield return new("control/pull", rule.Component, kb.Activation, new CircleTemplate(18.5f), kb.Origin, 0);
            if (IsScarmiglioneP2)
                yield return new("control/kb", rule.Component, kb.Activation, null, default, 0, [kb.Origin], 13);
        }
        foreach (var cleave in ControlCleaves(rule))
        {
            if (!ReferenceEquals(cleave.Target, viewer))
                yield return new($"control/cleave/{cleave.Generation}", rule.Component, default, cleave.Shape, cleave.Origin, cleave.Rotation);
            else
                foreach (var member in Party.OrderBy(p => p.Slot))
                {
                    if (Actors.GetValueOrDefault(member.EntityId) is not { Actor.Dead: false } other || ReferenceEquals(other, viewer)) continue;
                    var delta = other.Actor.Position - cleave.Source.Actor.Position;
                    yield return new($"control/cleave/{cleave.Generation}/{member.Slot}", rule.Component, default,
                        new FanTemplate(100, ((FanTemplate)cleave.Shape).AngleRadians), cleave.Origin, MathF.Atan2(delta.X, delta.Z));
                }
        }
    }

    private int? ControlTargetPriority(ReplayActorState actor)
    {
        if (IsVariantDrakes) return VariantDrakesPriority(actor);
        if (IsScarmiglioneP2) return actor.Oid == 0x39BB ? 1 : 0;
        if (!IsAndromalius) return null;
        if (actor.Cast?.ActionId == 32857) return 5;
        var zero = ControlEnemies(0x3D80).FirstOrDefault(a => a.Statuses.Any(s => s?.Id == 2056));
        return zero != null && actor.TargetId == zero.Actor.Id ? 5 : null;
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> QuestControlPriorityPlayers(BozjaActor viewer)
    {
        if (!Active || !IsQuestControl) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor))
                || IsPhronesis && ReferenceEquals(SeekerPartner(viewer), actor);
            var interesting = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor))
                || IsImmaculateWarrior && Casts.Any(c => c.Rule.Kind == BozjaRuleKind.CircleBait
                    && !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor))
                || SeekerLines.Any(c => !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor))
                || SteelBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || IsMightiest && SeekerBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor));
            if (danger || interesting) yield return (member.Slot, actor, danger);
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Object)> QuestControlDrawEnemies()
    {
        if (!IsQuestControl || Primary == null || Completed) yield break;
        if (IsVariantDrakes)
        {
            foreach (var actor in VariantDrakesEnemies()) yield return (actor, false);
            yield break;
        }
        if (IsZenosP2)
            foreach (var oid in new uint[] { 0x2760, 0x275F, 0x2692 })
                foreach (var actor in ControlEnemies(oid)) yield return (actor, false);
        if (IsMagitekVanguard || IsImmaculateWarrior || Definition.Key == "LostSophrosyne")
        {
            foreach (var actor in Actors.Values.Where(a => a.Actor.Kind == 2 && (a.Actor.IsEnemy ?? a.Actor.Hostile)))
                yield return (actor, false);
            yield break;
        }
        uint[] ids = IsHunterQuest ? [0x41FE, 0x41FF, 0x4200, 0x4201, 0x4203, 0x4204]
            : IsAndromalius ? [0x3EE4, 0x3D78, 0x3D77, 0x3EA6, 0x3D79, 0x3EA5, 0x3D77, 0x3D7D, 0x3D7D]
            : IsScarmiglioneP2 ? [0x39BB] : [];
        if (IsDreams) ids = [0x4481, 0x4482, 0x4483, 0x456D, 0x456C, 0x4484, 0x4587, 0x4485, 0x456F, 0x456E, 0x44A1];
        if (IsMightiest) ids = [0x43C7, 0x43CF, 0x43CB, 0x43C9, 0x43CD, 0x43D0, 0x43CE, 0x43CC, 0x43CA, 0x43C8, 0x43E0, 0x43E3];
        if (!IsHunterQuest && !IsRoleDefense) yield return (Primary, false);
        foreach (var oid in ids)
            foreach (var actor in ControlEnemies(oid))
                yield return (actor, oid is 0x4204 or 0x39BB);
        if (IsTerminusVanquisher) yield return (ControlEnemies(0x35EF)[0], false);
    }
}
