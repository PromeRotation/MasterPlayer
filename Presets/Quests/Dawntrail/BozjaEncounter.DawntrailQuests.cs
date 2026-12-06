using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDawntrailQuestBatch => DawntrailQuestCatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal bool IsDawntrailQuest => IsFatherFirst || IsDawntrailQuestBatch || IsQuestControl;
    internal bool IsBrotherhood => Definition.Key == "TheFeatOfBrotherhood";
    internal bool IsGwyddrud => Definition.Key == "Gwyddrud";
    internal bool IsTturuhhetso => Definition.Key == "Tturuhhetso";
    internal bool IsViperQuest => Definition.Key == "VengeanceOfTheViper";
    internal bool HasDawntrailQuestDrawing => IsDawntrailQuestBatch && Primary != null && !Completed;
    internal DawntrailDualStrike BrotherhoodDual { get; private set; } = new([37310, 37311, 37179, 37180], [37183]);
    internal BrotherhoodRoaringStar BrotherhoodStar { get; private set; } = new();
    internal BrotherhoodSublimeHeat BrotherhoodHeat { get; private set; } = new();
    internal BrotherhoodNobleTrail BrotherhoodTrail { get; private set; } = new();
    internal GwyddrudVioletVoltage GwyddrudVoltage { get; private set; } = new();
    internal TturuhhetsoFlameBlast TturuhhetsoFlames { get; private set; } = new();
    internal ViperSwoopingFrenzy ViperSwoop { get; private set; } = new();
    internal ViperConcentric ViperCycle { get; private set; } = new(false);
    internal ViperConcentric ViperStorm { get; private set; } = new(true);
    internal ViperFervidPulse ViperPulse { get; private set; } = new();
    internal int BrotherhoodLayCasts { get; private set; }
    internal int TturuhhetsoFinishedSpreads { get; private set; }
    internal int TturuhhetsoLineCastCounter { get; private set; }
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> dawntrailViews = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<uint, List<BozjaActor>> dawntrailEnemies = [];
    internal BozjaCast? TturuhhetsoTankbuster { get; private set; }
    internal IEnumerable<BozjaActor> TturuhhetsoOrbs => IsTturuhhetso && Active
        ? DawntrailEnemies(0x463A).Where(a => a.Tether is { Id: not 0 }) : [];
    private List<BozjaActor> DawntrailEnemies(uint oid)
    {
        if (!dawntrailEnemies.TryGetValue(oid, out var list))
            dawntrailEnemies.Add(oid, list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList());
        return list;
    }

    private void ClearDawntrailQuests()
    {
        if (!IsDawntrailQuestBatch) return;
        BrotherhoodDual = new([37310, 37311, 37179, 37180], [37183]);
        BrotherhoodStar = new();
        BrotherhoodHeat = new();
        BrotherhoodTrail = new();
        BrotherhoodLayCasts = 0;
        GwyddrudVoltage = new();
        TturuhhetsoFlames = new();
        ViperSwoop = new();
        ViperCycle = new(false);
        ViperStorm = new(true);
        ViperPulse = new();
        dawntrailViews.Clear();
        dawntrailEnemies.Clear();
        TturuhhetsoTankbuster = null;
        TturuhhetsoFinishedSpreads = 0;
        TturuhhetsoLineCastCounter = 0;
    }

    private void BeginDawntrailQuests()
    {
        if (!IsDawntrailQuestBatch) return;
        if (IsGwyddrud)
        {
            Array.Clear(immunity);
            foreach (var actor in Actors.Values)
                foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        }
        // Component activation replays existing ActorCreated before current casts.
        if (IsTturuhhetso)
            foreach (var actor in Actors.Values.Where(a => a.NativeNpc))
                TturuhhetsoFlames.Created(actor.Actor.Oid, actor.Actor.Position, actor.Actor.Rotation, Now);
    }

    private void DawntrailQuestCreated(BozjaActor actor)
    {
        if (IsDawntrailQuestBatch) dawntrailEnemies.GetValueOrDefault(actor.Actor.Oid)?.Add(actor);
        if (Active && IsTturuhhetso && actor.NativeNpc)
            TturuhhetsoFlames.Created(actor.Actor.Oid, actor.Actor.Position, actor.Actor.Rotation, Now);
    }

    private void DawntrailQuestDestroyed(BozjaActor actor)
        => dawntrailEnemies.GetValueOrDefault(actor.Actor.Oid)?.Remove(actor);

    private bool StartDawntrailQuest(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDawntrailQuestBatch) return false;
        var spell = actor.Cast!;
        if (IsTturuhhetso && rule.Kind == BozjaRuleKind.SeekerLine)
        {
            if (Actors.GetValueOrDefault(spell.TargetId) is { } marked)
                SeekerLines.Add(new(++serial, rule, actor, default, 0, Activation(actor)) { Target = marked });
            return true;
        }
        if (IsBrotherhood && rule.Component == "LayOfTheSun")
        {
            var target = Actors.GetValueOrDefault(spell.TargetId)
                ?? throw new InvalidOperationException("LayOfTheSun target is unavailable in the event world.");
            Casts.Add(new(++serial, rule, actor, default, 0, Activation(actor)) { Target = target, Action = spell.ActionId });
            return true;
        }
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "DualPyresSteelfoldStrike":
                BrotherhoodDual.Start(spell.ActionId, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor));
                break;
            case "NobleTrail": BrotherhoodTrail.Start(spell.ActionId, actor.Actor.Position, spell.Location, Activation(actor)); break;
            case "HeartOfTural":
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                break;
            case "CandescentRayTB":
                TturuhhetsoTankbuster = new(++serial, rule, actor, default, 0, Activation(actor))
                    { Target = Actors.GetValueOrDefault(spell.TargetId) };
                break;
            case "VioletVoltage": GwyddrudVoltage.Start(spell.ActionId, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor, 6d)); break;
            case "SwoopingFrenzy2": ViperSwoop.Start(spell.ActionId, spell.Location, Activation(actor, 1.5d)); break;
            case "FirestormCycle": ViperCycle.Start(spell.ActionId, spell.Location, Activation(actor)); break;
            case "StormkissedFlames": ViperStorm.Start(spell.ActionId, spell.Location, Activation(actor)); break;
            case "FervidPulse": ViperPulse.Start(spell.ActionId, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)); break;
        }
        return true;
    }

    private bool FinishDawntrailQuest(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsDawntrailQuestBatch) return false;
        if (IsBrotherhood && rule.Component == "LayOfTheSun") return true;
        if (IsTturuhhetso && rule.Component == "TriceraSnare") return true;
        if (IsTturuhhetso && rule.Kind == BozjaRuleKind.SeekerLine)
        {
            if (actor.NativeNpc && spell.ActionId == 40572)
            {
                if (SeekerLines.Count == 1 && SeekerLines[0].Target!.Actor.Id != spell.TargetId
                    && Actors.GetValueOrDefault(spell.TargetId) is { } replacement)
                    SeekerLines[0].Target = replacement;
                if (++TturuhhetsoLineCastCounter == 1)
                {
                    var index = SeekerLines.FindIndex(c => c.Target!.Actor.Id == spell.TargetId);
                    if (index >= 0)
                    {
                        SeekerLines.RemoveAt(index);
                        TturuhhetsoLineCastCounter = 0;
                    }
                }
            }
            return true;
        }
        if (rule.Kind != BozjaRuleKind.Artillery) return false;
        if (!actor.NativeNpc) return true;
        switch (rule.Component)
        {
            case "DualPyresSteelfoldStrike": BrotherhoodDual.Finish(spell.ActionId); break;
            case "SublimeHeat": BrotherhoodHeat.Finish(spell.ActionId); break;
            case "NobleTrail": BrotherhoodTrail.Finish(spell.ActionId); break;
            case "FlameBlast": TturuhhetsoFlames.Finish(spell.ActionId); break;
            case "FirestormCycle": ViperCycle.Finish(spell.ActionId, spell.Location, Now); break;
            case "StormkissedFlames": ViperStorm.Finish(spell.ActionId, spell.Location, Now); break;
            case "HeartOfTural":
                if (spell.ActionId == 37195)
                {
                    var index = Casts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                    if (index >= 0) Casts.RemoveAt(index);
                }
                break;
            case "CandescentRayTB":
                if (ReferenceEquals(TturuhhetsoTankbuster?.Source, actor)) TturuhhetsoTankbuster = null;
                break;
        }
        return true;
    }

    private void DawntrailQuestEffect(BozjaActor caster, uint action, ulong target)
    {
        if (IsBrotherhood)
        {
            BrotherhoodStar.Effect(action);
            BrotherhoodHeat.Effect(action, caster.Actor.Position, Now);
            if (action is >= 37207 and <= 37215 or >= 40065 and <= 40073)
            {
                if (++BrotherhoodLayCasts == 9)
                {
                    Casts.RemoveAll(c => c.Rule.Component == "LayOfTheSun");
                    BrotherhoodLayCasts = 0;
                }
            }
        }
        if (IsGwyddrud) GwyddrudVoltage.Effect(action);
        if (IsViperQuest)
        {
            ViperSwoop.Effect(action);
            ViperPulse.Effect(action, Now);
        }
        if (IsTturuhhetso && action == 40574)
        {
            var index = Casts.FindIndex(c => c.Rule.Component == "TriceraSnare" && c.Target?.Actor.Id == target);
            if (index < 0) index = Casts.FindIndex(c => c.Rule.Component == "TriceraSnare");
            if (index >= 0)
            {
                Casts.RemoveAt(index);
                ++TturuhhetsoFinishedSpreads;
            }
        }
    }

    private void UpdateDawntrailQuests()
    {
        if (!Active) return;
        if (IsTturuhhetso)
            Casts.RemoveAll(c => c.Rule.Component == "TriceraSnare" && c.Target is { Actor.Dead: true });
        if (!IsViperQuest) return;
        ViperCycle.Update();
        ViperStorm.Update();
        ViperPulse.Update(Now);
    }

    private IEnumerable<BozjaAoe> DawntrailQuestVisible(BozjaRule rule)
    {
        if (!IsDawntrailQuestBatch) yield break;
        if (IsBrotherhood && rule.Component == "HeartOfTural")
        {
            foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true, true);
            yield break;
        }
        var values = rule.Component switch
        {
            "DualPyresSteelfoldStrike" => BrotherhoodDual.Visible(),
            "RoaringStarRect" => BrotherhoodStar.Aoes,
            "SublimeHeat" => BrotherhoodHeat.Visible(),
            "NobleTrail" => BrotherhoodTrail.Visible(Primary?.Actor.Targetable == true),
            "VioletVoltage" => GwyddrudVoltage.Visible(),
            "FlameBlast" => TturuhhetsoFlames.Visible(),
            "SwoopingFrenzy2" => ViperSwoop.Visible(),
            "FirestormCycle" => ViperCycle.Aoes,
            "StormkissedFlames" => ViperStorm.Aoes,
            "FervidPulse" => ViperPulse.Aoes,
            _ => Enumerable.Empty<SuperiorFlightAoe>(),
        };
        foreach (var aoe in values)
        {
            if (!dawntrailViews.TryGetValue(aoe, out var cast))
                dawntrailViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape });
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    private bool DawntrailTimewindowVisible(BozjaRule rule, BozjaCast[] list, int i)
        => !IsTturuhhetso || rule.Component != "Firestorm"
            || list[i].Activation < list[0].Activation.AddSeconds(1d);

    private IEnumerable<BozjaHint> DawntrailQuestHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsBrotherhood && rule.Component == "HeartOfTural"
            && Casts.FirstOrDefault(c => c.Rule == rule) is { } heart)
            yield return new("Wait in safe area!", !heart.Contains(viewer.Actor.Position));
        if (IsTturuhhetso && rule.Component == "CandescentRayTB" && TturuhhetsoTankbuster?.Target != null)
            yield return new("Stack with Wuk Lamat!");
        if (IsGwyddrud && rule.Component == "RoaringBoltKB"
            && AllianceSimpleMovements(viewer, rule).Any(m => Casts.Any(c => c.Rule.Component == "RoaringBolt" && c.Contains(m.To))))
            yield return new("About to be knocked into danger!");
    }

    private IEnumerable<BozjaZone> DawntrailQuestNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDawntrailQuestBatch) yield break;
        foreach (var aoe in DawntrailQuestVisible(rule).Where(a => a.Risky))
        {
            var shape = aoe.Cast.Shape;
            if (rule.Component == "HeartOfTural")
                yield return new($"dt/heart/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    new BozjaSeekerStackTemplate([aoe.Cast]), default, 0, Goal: true);
            else yield return new($"dt/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        }
        if (IsGwyddrud && rule.Component == "RoaringBoltKB" && Casts.FirstOrDefault(c => c.Rule == rule) is { } kb)
            foreach (var circle in Casts.Where(c => c.Rule.Component == "RoaringBolt"))
            {
                var delta = circle.Origin - kb.Origin;
                yield return new($"dt/bolt/{circle.Generation}", rule.Component, kb.Activation,
                    new FanTemplate(100, 2 * (float)Math.Asin(6f / MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z))),
                    kb.Origin, MathF.Atan2(delta.X, delta.Z));
            }
        if (IsTturuhhetso && rule.Component == "CandescentRayTB" && TturuhhetsoTankbuster is { Target: not null } tb)
        {
            var origin = Primary!.Actor.Position;
            if (DawntrailEnemies(0x4630).FirstOrDefault() is { } koana)
            {
                var delta = koana.Actor.Position - origin;
                yield return new("dt/tb/koana", rule.Component, tb.Activation,
                    new FanTemplate(100, 2 * (float)Math.Asin(4f / MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z))),
                    origin, MathF.Atan2(delta.X, delta.Z));
            }
            if (DawntrailEnemies(0x4631).FirstOrDefault() is { } wuk)
            {
                var delta = wuk.Actor.Position - origin;
                var line = tb with { Origin = origin, Rotation = MathF.Atan2(delta.X, delta.Z) };
                yield return new("dt/tb/wuk", rule.Component, tb.Activation,
                    new BozjaSeekerStackTemplate([line]), default, 0, Goal: true);
            }
        }
        if (IsTturuhhetso && rule.Component == "OrbCollecting")
        {
            var centers = TturuhhetsoOrbs.Select(a =>
            {
                var (sin, cos) = Math.SinCos(a.Actor.Rotation);
                return a.Actor.Position + .5f * new Vector3((float)sin, 0, (float)cos);
            }).ToArray();
            if (centers.Length != 0)
                yield return new("dt/orbs", rule.Component, DateTime.MaxValue,
                    new TturuhhetsoOrbTemplate(centers), default, 0);
        }
    }

    private void DawntrailQuestIcon(BozjaActor actor, uint icon)
    {
        if (!Active || !IsTturuhhetso || icon != 140) return;
        var rule = Definition.Rules.Single(r => r.Component == "TriceraSnare");
        Casts.Add(new(++serial, rule, actor, default, 0, Now.AddSeconds(4.7f)) { Target = actor });
    }

    internal IEnumerable<BozjaActor> DawntrailQuestDrawEnemies()
    {
        if (!HasDawntrailQuestDrawing) yield break;
        IEnumerable<BozjaActor> enemies = IsBrotherhood
            ? new[] { Primary! }.Concat(DawntrailEnemies(0x4229))
            : IsGwyddrud ? DawntrailEnemies(0x4349).Concat(DawntrailEnemies(0x39C4)).Concat(DawntrailEnemies(0x434A))
            : IsTturuhhetso ? new[] { Primary! }.Concat(DawntrailEnemies(0x4648))
            : DawntrailEnemies(0x42A7).Concat(DawntrailEnemies(0x4423)).Concat(DawntrailEnemies(0x4424));
        foreach (var actor in enemies.Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            yield return actor;
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> DawntrailQuestPriorityPlayers(BozjaActor viewer)
    {
        if (!Active || !IsDawntrailQuestBatch) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var spread = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor));
            var stack = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor))
                || SeekerLines.Any(c => ReferenceEquals(c.Target, actor))
                || ReferenceEquals(TturuhhetsoTankbuster?.Target, actor);
            if (spread || stack) yield return (member.Slot, actor, spread);
        }
    }

    internal Vector3 DawntrailQuestMarkerPoint(Vector3 point)
    {
        if (Arena is AllianceArenaGeometry polygon) return polygon.MarkerPoint(point);
        var rectangle = (RectangleGeometry)Arena;
        var (sin, cos) = Math.SinCos(rectangle.Rotation);
        var dx = point.X - Center.X;
        var dz = point.Z - Center.Z;
        var x = Math.Clamp(dx * (float)cos - dz * (float)sin, -19.75f, 19.75f);
        var z = Math.Clamp(dx * (float)sin + dz * (float)cos, -19.75f, 19.75f);
        return new(Center.X + x * (float)cos + z * (float)sin, point.Y,
            Center.Z - x * (float)sin + z * (float)cos);
    }
}
