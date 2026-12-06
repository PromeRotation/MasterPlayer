using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsGluttonousCursefiend => Definition.Key == "CE205GluttonousCursefiend";
    internal bool IsRebelliousFamiliar => Definition.Key == "CE206RebelliousFamiliar";
    internal bool IsIslandKidnapper => Definition.Key == "CE207IslandKidnapper";
    internal bool IsCrescentDisplacementBatch => IsGluttonousCursefiend || IsRebelliousFamiliar || IsIslandKidnapper;
    internal CrescentAlgolDrawIn CrescentAlgol { get; private set; } = new();
    internal CrescentRubyReflection CrescentRuby { get; private set; } = new();
    internal CrescentGemstoneKnockbacks CrescentGemstone { get; private set; } = new();
    internal CrescentKidnapper CrescentKidnapper { get; private set; } = new();
    private CrescentValidatedAoes crescentDisplacementAoes = new();
    private CrescentOppositeSlashes crescentClawTail = new();
    private readonly List<SuperiorFlightAoe> crescentBoundary = [];
    private readonly Dictionary<(BozjaActor Actor, string Component), BozjaCast> crescentDisplacementLive = [];

    private void ClearCrescentDisplacements()
    {
        CrescentAlgol = new();
        CrescentRuby = new();
        CrescentGemstone = new();
        CrescentKidnapper = new();
        crescentDisplacementAoes = new();
        crescentClawTail = new();
        crescentBoundary.Clear();
        crescentDisplacementLive.Clear();
    }

    private bool CrescentDisplacementAccepts(BozjaRule rule, uint action)
        => IsCrescentMage && rule.Component == "HellwardBound" && (action & 0xFFFF) == 0xBCD7
            || IsRebelliousFamiliar && rule.Component is "CircularKnockback" or "KnockAside"
            && rule.Actions.Contains(action & 0xFFFF);

    private void BeginCrescentDisplacementRule(BozjaRule rule, BozjaActor actor)
    {
        if (!IsCrescentDisplacementBatch) return;
        if (rule.Component is "AlgolDrawIn" or "CircularKnockback" or "KnockAside" or "HurricaneKnockbacks" or "GustKnockback")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        if (rule.Component == "WindBloomAOEs") _ = CrescentEnemies(0x4BE3);
        if (rule.Component is "HurricaneHazards" or "HurricaneKnockbacks") _ = CrescentEnemies(0x4BE2);
        if (crescentBoundary.Count != 0) return;
        if (rule.Component == "MiasmaBoundary")
            crescentBoundary.Add(new(new DonutTemplate(23.5f, 30), Center, 0, default));
        if (rule.Component == "WindBoundary")
            crescentBoundary.Add(new(new DonutTemplate(23, 30), Center, 0, default));
        if (rule.Component == "LethalBoundary")
            for (var i = 0; i < 4; ++i)
            {
                var (sin, cos) = Math.SinCos(i * 90f * (MathF.PI / 180f));
                var normal = new Vector3((float)sin, 0, (float)cos);
                crescentBoundary.Add(new(new RectangleTemplate(1, 40), Center + 20f * normal,
                    MathF.Atan2(normal.Z, -normal.X), default, false) { Danger = true });
            }
    }

    private void StartCrescentDisplacement(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        if (rule.Component is "AlgolAOEs" or "TopazRay" or "KidnapperAOEs"
            && CrescentDisplacementCatalog.ShapeFor(cast.ActionId) is { } shape)
            crescentDisplacementAoes.Start(cast.ActionId, actor.Actor.Id, shape,
                CrescentDisplacementCatalog.LocationTargeted(cast.ActionId) ? cast.Location : actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (IsGluttonousCursefiend && rule.Component == "AlgolDrawIn")
            CrescentAlgol.Start(actor, Activation(actor));
        if (IsRebelliousFamiliar)
        {
            if (rule.Component == "RubyReflection") CrescentRuby.Start(cast.ActionId, Now);
            if (rule.Component is "CircularKnockback" or "KnockAside")
                CrescentGemstone.Start(actor, Activation(actor), rule.Component == "CircularKnockback");
            if (rule.Component == "ClawTailCombo" && cast.ActionId is 0xBCA6 or 0xBCA7)
            {
                var claw = cast.ActionId == 0xBCA6;
                crescentClawTail.Start(actor, Activation(actor), Now, claw ? 0xBCA8u : 0xBCA9u,
                    claw ? CrescentDisplacementCatalog.Half45 : CrescentDisplacementCatalog.Half40,
                    claw ? CrescentDisplacementCatalog.Half40 : CrescentDisplacementCatalog.Half45, 2d);
            }
        }
        if (IsIslandKidnapper && rule.Component is "WindBloomAOEs" or "GustKnockback")
            CrescentKidnapper.Start(actor, Activation(actor));
    }

    private void FinishCrescentDisplacement(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (rule.Component is "AlgolAOEs" or "TopazRay" or "KidnapperAOEs")
            crescentDisplacementAoes.Finish(cast.ActionId, actor.Actor.Id, Activation(actor), cast.EffectSeen, Now);
        if (IsGluttonousCursefiend && rule.Component == "AlgolDrawIn")
            CrescentAlgol.Finish(cast.ActionId, actor.Actor.Id);
    }

    private void CrescentDisplacementEffect(BozjaActor actor, uint action, uint sequence, ushort? rotation)
    {
        if (!IsCrescentDisplacementBatch) return;
        if (Definition.Rules.Any(rule => rule.Component is "AlgolAOEs" or "TopazRay" or "KidnapperAOEs"
            && rule.Actions.Contains(action)))
            crescentDisplacementAoes.Effect(action, actor.Actor.Id, sequence, Now);
        if (IsGluttonousCursefiend) CrescentAlgol.Effect(actor, action, rotation, Primary!.Actor.Id, Now);
        if (IsRebelliousFamiliar)
        {
            CrescentGemstone.Effect(action);
            if (action is 0xBCA6 or 0xBCA7 or 0xBCA8 or 0xBCA9)
                crescentClawTail.Effect(action, actor.Actor.Id, sequence, Now);
        }
        if (IsIslandKidnapper) CrescentKidnapper.Effect(action);
    }

    private void CrescentDisplacementDeath(ulong id)
    {
        if (!IsCrescentDisplacementBatch) return;
        crescentDisplacementAoes.RemoveActor(id);
        if (IsRebelliousFamiliar) crescentClawTail.RemoveActor(id);
    }

    private void CrescentDisplacementDestroyed(BozjaActor actor)
    {
        CrescentDisplacementDeath(actor.Actor.Id);
        if (IsGluttonousCursefiend) CrescentAlgol.Destroyed(actor.Actor.Id, Primary?.Actor.Id ?? 0);
        if (IsRebelliousFamiliar) CrescentGemstone.Destroyed(actor.Actor.Id);
        foreach (var key in crescentDisplacementLive.Keys.Where(key => ReferenceEquals(key.Actor, actor)).ToArray())
            crescentDisplacementLive.Remove(key);
        // WindBloom's activation cache intentionally survives ID reuse.
    }

    private void UpdateCrescentDisplacements()
    {
        if (!IsCrescentDisplacementBatch) return;
        crescentDisplacementAoes.Prune(Now);
        CrescentAlgol.Prune(Now);
        CrescentGemstone.Prune(Now);
        CrescentKidnapper.Prune(Now);
        CrescentRuby.Update(Now);
        crescentClawTail.Prune(Now);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentDisplacementVisible(BozjaRule rule)
        => rule.Component switch
        {
            "AlgolAOEs" or "TopazRay" or "KidnapperAOEs" => crescentDisplacementAoes.Visible(Now, double.PositiveInfinity),
            "ClawTailCombo" => crescentClawTail.Visible(Now),
            "MiasmaBoundary" or "LethalBoundary" or "WindBoundary" => crescentBoundary,
            "RubyReflection" => CrescentRuby.Visible,
            _ => [],
        };

    private IEnumerable<BozjaAoe> CrescentDisplacementLiveViews(BozjaRule rule)
    {
        if (!IsIslandKidnapper || rule.Component is not ("WindBloomAOEs" or "HurricaneHazards")) yield break;
        var oid = rule.Component == "WindBloomAOEs" ? 0x4BE3u : 0x4BE2u;
        foreach (var actor in CrescentEnemies(oid).Where(actor => !actor.Destroyed && !actor.Actor.Dead))
        {
            var key = (actor, rule.Component);
            var position = actor.Actor.Position with { Y = 0 };
            var activation = oid == 0x4BE3 ? CrescentKidnapper.BloomClocks.GetValueOrDefault(actor.Actor.Id) : default;
            if (!crescentDisplacementLive.TryGetValue(key, out var cast))
                crescentDisplacementLive[key] = cast = new(++serial, rule, actor, position, 0, activation)
                { ShapeOverride = new CircleTemplate(oid == 0x4BE3 ? 13 : 4.5f) };
            if (cast.Origin != position || cast.Activation != activation)
                crescentDisplacementLive[key] = cast = cast with { Origin = position, Activation = activation };
            yield return new(cast, true, true);
        }
    }

    private static bool CrescentDisplacementOwnNavigation(BozjaRule rule)
        => rule.Component is "LethalBoundary" or "WindBoundary";

    private IEnumerable<BozjaZone> CrescentDisplacementNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentDisplacementBatch) yield break;
        if (rule.Component == "WindBoundary")
            yield return new("crescent/wind-boundary", rule.Component, default, new DonutTemplate(22, 30), Center, 0);
        if (rule.Component == "LethalBoundary")
            for (var i = 0; i < crescentBoundary.Count; ++i)
                yield return new("crescent/lethal-boundary/" + i, rule.Component, default,
                    new RectangleTemplate(2, 40), crescentBoundary[i].Origin, crescentBoundary[i].Rotation);
        if (rule.Component == "AlgolDrawIn")
        {
            if (CrescentAlgol.Normal is { } normal)
                yield return new("crescent/algol/normal", rule.Component, normal.Activation, normal.Shape, normal.Origin, normal.Rotation);
            if (CrescentAlgol.Spinning is { } spin)
            {
                var direction = spin.Rotation;
                var activation = spin.Activation;
                for (var i = 0; i < 3; ++i)
                {
                    yield return new("crescent/algol/spin/" + i, rule.Component, activation, CrescentAlgolDrawIn.HintCone, spin.Origin, direction);
                    direction += CrescentAlgol.EffectiveStep;
                    activation = activation.AddSeconds(.2d);
                }
                var (sin, cos) = Math.SinCos(spin.Rotation - CrescentAlgol.EffectiveStep * 3);
                var point = spin.Origin + new Vector3((float)sin, 0, (float)cos) * 9f;
                yield return new("crescent/algol/goal", rule.Component, default, new CrescentPreferenceTemplate(Center, Definition.SampleRadius, [], [],
                        new("", "", default, new CircleTemplate(4), point, 0), RequireStage: true), Center, 0, Goal: true, GoalPriority: 1);
            }
        }
        if (rule.Component == "KnockAside")
            for (var i = 0; i < CrescentGemstone.Asides.Count; ++i)
            {
                var source = CrescentGemstone.Asides[i];
                yield return new("crescent/aside/" + i, rule.Component, source.Activation,
                    new CrescentGemstoneProjectionTemplate(Center, source.Origin, source.Rotation, 19), Center, 0);
            }
        if (rule.Component == "CircularKnockback")
            for (var i = 0; i < CrescentGemstone.Circles.Count; ++i)
            {
                var source = CrescentGemstone.Circles[i];
                if (CrescentGemstone.Paired(source) is { } aside)
                    yield return new("crescent/gem-circle/" + i, rule.Component, aside.Activation,
                        new CrescentGemstoneProjectionTemplate(Center, aside.Origin, aside.Rotation, 19.5f, source.Origin), Center, 0);
                else
                    yield return new("crescent/gem-circle/" + i, rule.Component, source.Activation,
                        new CompoundKnockbackTemplate(Center, source.Origin, 30, 19.5f), Center, 0);
            }
        if (rule.Component == "GustKnockback")
            for (var i = 0; i < CrescentKidnapper.Gusts.Count; ++i)
            {
                var source = CrescentKidnapper.Gusts[i];
                var (sin, cos) = Math.SinCos(source.Rotation);
                var direction = new Vector3((float)sin, 0, (float)cos);
                yield return new("crescent/gust/" + i, rule.Component, source.Activation,
                    new CrescentGustTemplate(Center, 24f * direction), Center, 0);
                yield return new("crescent/gust/goal/" + i, rule.Component, default,
                    new CrescentPreferenceTemplate(Center, Definition.SampleRadius, [], [],
                        new("", "", default, new CircleTemplate(2), Center - 20.5f * direction, 0), RequireStage: true),
                    Center, 0, Goal: true, GoalPriority: 5);
            }
    }

    private IEnumerable<CrescentDisplacement> CrescentDisplacementSources(BozjaActor viewer, BozjaRule rule)
    {
        if (IsCriterionMonk) return CriterionHydroshotSources(viewer, rule);
        if (IsCrescentTiny) return CrescentTinyKnockback(rule) is { } tiny ? [tiny] : [];
        if (IsCrescentHair)
            return rule.Component switch
            {
                "MaliciousWeavePulls" => CrescentHairPulls.Weaves,
                "HairShearsPulls" => CrescentHairPulls.Shears,
                _ => [],
            };
        if (rule.Component == "AlgolDrawIn") return CrescentAlgol.Sources(Now);
        if (rule.Component == "CircularKnockback") return CrescentGemstone.Circles;
        if (rule.Component == "KnockAside") return CrescentGemstone.AsideSources(viewer.Actor.Position);
        if (rule.Component == "GustKnockback") return CrescentKidnapper.Gusts;
        if (rule.Component == "HurricaneKnockbacks")
            return CrescentEnemies(0x4BE2).Where(actor => !actor.Destroyed && !actor.Actor.Dead).Select(actor =>
                new CrescentDisplacement(actor.Actor.Position with { Y = 0 }, 5, Now.AddSeconds(.25d), new CircleTemplate(10), 0, actor.Actor.Id));
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> CrescentDisplacementMovements(BozjaActor viewer, BozjaRule rule)
    {
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var source in CrescentDisplacementSources(viewer, rule))
        {
            if (WindImmune(viewer, source.Activation)
                || !DungeonSourceGeometry.Contains(source.Shape, source.Origin, source.Rotation, from)) continue;
            Vector3 direction;
            var distance = source.Distance;
            if (source.Kind >= 2)
            {
                var (sin, cos) = Math.SinCos(source.Rotation);
                direction = source.Kind switch
                {
                    2 => new((float)sin, 0, (float)cos),
                    3 => new((float)cos, 0, -(float)sin),
                    _ => new(-(float)cos, 0, (float)sin),
                };
            }
            else
            {
                var delta = source.Kind == 1 ? source.Origin - from : from - source.Origin;
                var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (length == 0) continue;
                direction = delta * (1f / length);
                if (source.Kind == 1) distance = Math.Min(distance, length);
            }
            if (distance <= 0) continue;
            var to = from + distance * direction;
            yield return (from, to);
            from = to;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> CrescentDisplacementDrawing(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentDisplacementBatch && !IsCrescentHair && !IsCrescentTiny && !IsCriterionMonk) yield break;
        if (rule.Component != "CircularKnockback")
        {
            foreach (var movement in CrescentDisplacementMovements(viewer, rule)) yield return movement;
            yield break;
        }
        // Circular's foreground override draws only the first source, including
        // the preceding aside, independently of immunity and the generic hint.
        if (CrescentGemstone.Circles.FirstOrDefault() is not { } circle) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        if (CrescentGemstone.Paired(circle) is { } aside)
        {
            var to = from + 15f * CrescentGemstoneKnockbacks.AsideDirection(from, aside.Origin, aside.Rotation);
            yield return (from, to);
            from = to;
        }
        var away = from - circle.Origin;
        var length = MathF.Sqrt(away.X * away.X + away.Z * away.Z);
        var end = length == 0 ? from : from + circle.Distance * (away * (1f / length));
        if (Vector3.DistanceSquared(from, end) >= .0001f) yield return (from, end);
    }

    internal IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, bool Safe, bool Outline, float Thickness)>
        CrescentDisplacementBackground(BozjaRule rule)
    {
        if (IsCrescentWeb)
        {
            if (rule.Component == "LethalBoundary")
            {
                yield return (new DonutTemplate(19.5f, 30), Center, 0, false, false, 1);
                yield return (new CircleTemplate(25), Center, 0, false, true, 3);
            }
            yield break;
        }
        if (!IsCrescentDisplacementBatch && !IsCrescentMage) yield break;
        if (IsCrescentMage)
        {
            if (rule.Component == "LethalBoundary")
            {
                yield return (new DonutTemplate(24, 25), Center, 0, false, false, 1);
                yield return (new CircleTemplate(25), Center, 0, false, true, 3);
            }
            yield break;
        }
        if (rule.Component == "MiasmaBoundary")
        {
            yield return (new DonutTemplate(22.5f, 23.5f), Center, 0, false, false, 1);
            yield return (new CircleTemplate(23.5f), Center, 0, false, true, 3);
        }
        if (rule.Component == "WindBoundary")
            yield return (new CircleTemplate(23.5f), Center, 0, false, true, 2);
        if (rule.Component != "AlgolDrawIn") yield break;
        if (CrescentAlgol.Normal is { } normal)
            yield return (CrescentAlgolDrawIn.LongCone, normal.Origin, normal.Rotation, false, false, 1);
        if (CrescentAlgol.Spinning is { } spin)
        {
            yield return (CrescentAlgolDrawIn.ShortCone, spin.Origin, spin.Rotation, false, false, 1);
            yield return (CrescentAlgolDrawIn.ShortCone, spin.Origin, spin.Rotation + CrescentAlgol.EffectiveStep, false, true, 1);
            yield return (CrescentAlgolDrawIn.SafeCone, spin.Origin, spin.Rotation - CrescentAlgol.EffectiveStep * 3, true, false, 1);
        }
    }

    private IEnumerable<BozjaHint> CrescentDisplacementHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCrescentDisplacementBatch && !IsCrescentHair && !IsCrescentTiny && !IsCriterionMonk) yield break;
        if (IsCrescentHair && rule.Component == "HairShearsPulls" && CrescentHairPulls.MissingRotation)
            yield return new("录像缺少技能效果方向，无法精确匹配剪发吸引命中");
        if (rule.Component == "AlgolDrawIn" && CrescentAlgol.MissingEffectRotation)
            yield return new("录像缺少技能效果方向，已暂停旋转吸引预测");
        if (CrescentDisplacementMovements(viewer, rule).Any(move => rule.Component == "GustKnockback"
            ? !InCrescentCircle(move.To, Center, 23) : !Arena.Contains(move.To, 0)))
            yield return new("About to be knocked into danger!");
        if (rule.Component == "GustKnockback" && CrescentKidnapper.Gusts.Count != 0
            && Primary != null && Actors.GetValueOrDefault(Primary.Actor.TargetId) is { Destroyed: false, Actor.Dead: false } tank)
        {
            var delta = tank.Actor.Position - Center;
            if (MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z) < 5f)
                yield return new("Main tank in the middle - the gust will push the whole party out of bounds!");
        }
    }

    private static bool InCrescentCircle(Vector3 point, Vector3 center, float radius)
    {
        var delta = point - center;
        return delta.X * delta.X + delta.Z * delta.Z <= radius * radius;
    }
}
