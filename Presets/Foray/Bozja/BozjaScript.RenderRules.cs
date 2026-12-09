using System.Numerics;
using ECommons.DalamudServices;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.MechanicHost;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Settings;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using PromeRotation.LogSystem;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

// Foreground viewer previews, grouped by the encounter families whose rules they draw.
public abstract partial class BozjaScript
{
    private void DrawRulesFromRoleDefense(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsRoleDefense && rule.Component == "Daggerflight")
        {
            var tetherIndex = 0;
            foreach (var line in encounter.DefenseTetherLines())
            {
                var key = $"bozja/defense/tether/{tetherIndex++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, line.Enemy.Actor.Position with { Y = player!.Position.Y },
                    line.Player.Actor.Position with { Y = player!.Position.Y }, line.Safe));
            }
        }
        if (encounter.IsMightiest && rule.Component == "Fractures")
        {
            foreach (var actor in encounter.DefenseParryActors())
                f.Preview($"bozja/defense/add/{actor.BirthOrder}", new CircleGeometry(
                    ((AllianceArenaGeometry)encounter.Arena).MarkerPoint(actor.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new Vector4(1, 0, 0, 1));
            foreach (var arc in encounter.DefenseParryArcs())
                for (var i = 1; i < arc.Points.Length; ++i)
                {
                    var key = $"bozja/{arc.Key}/{i}";
                    var from = arc.Points[i - 1] with { Y = player!.Position.Y };
                    var to = arc.Points[i] with { Y = player!.Position.Y };
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, from, to, false));
                }
        }
        foreach (var cleave in encounter.ControlCleaves(rule))
            f.Preview($"bozja/control/cleave/{cleave.Generation}", cleave.Shape.Resolve(
                cleave.Origin with { Y = player!.Position.Y }, cleave.Rotation, null), outline: true);
        if (encounter.IsAlthyk && rule.Component == "Petrai"
            && encounter.AlthykPetrai.Source != null && encounter.AlthykPetrai.Target is { } petraiTarget)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            f.Preview("bozja/althyk/petrai", new CircleGeometry(petraiTarget.Actor.Position with { Y = player!.Position.Y }, 6),
                safe: tank && !ReferenceEquals(petraiTarget, viewer), outline: tank);
            if (!ReferenceEquals(petraiTarget, viewer) && petraiTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true })
                f.Preview("bozja/althyk/petrai/target", new CircleGeometry(encounter.AlthykMarkerPoint(petraiTarget.Actor.Position)
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        if (encounter.IsAlthyk && rule.Component == "Hydrostasis")
        {
            var index = 0;
            foreach (var movement in encounter.AlthykMovements(viewer))
            {
                var key = $"bozja/althyk/knockback/{index++}";
                if (encounter.ZelessProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, player!.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (ReferenceEquals(rule, encounter.ActiveRules.FirstOrDefault()))
            foreach (var (slot, target) in encounter.NophicaPriorityPlayers(viewer))
                f.Preview($"bozja/nophica/priority/{slot}", new CircleGeometry(
                    encounter.NophicaMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        if (encounter.IsBruteNormal && rule.Component == "BrutalSmashTB" && encounter.BruteTankArea is { } bruteTank)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            f.Preview("bozja/brute/tank/area", bruteTank.Shape.Resolve(bruteTank.Origin with { Y = player!.Position.Y }, 0, null),
                safe: tank && !ReferenceEquals(encounter.BruteTankTarget, viewer), outline: tank);
            if (encounter.BruteTankTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } bruteTarget
                && !ReferenceEquals(bruteTarget, viewer) && encounter.Arena.Contains(bruteTarget.Actor.Position, 0))
                f.Preview("bozja/brute/tank/target", new CircleGeometry(bruteTarget.Actor.Position
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        if (encounter.IsBruteNormal && rule.Component == "AbominableBlink")
            foreach (var bait in encounter.BruteActiveBaits)
            {
                var target = bait.Target!;
                f.Preview($"bozja/brute/bait/{bait.Generation}", new CircleGeometry(target.Actor.Position
                    with { Y = player!.Position.Y }, 24), outline: target.Actor.Id == viewer.Actor.Id);
                if (target.Actor.Id != viewer.Actor.Id && target is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }
                    && encounter.Arena.Contains(target.Actor.Position, 0))
                    f.Preview($"bozja/brute/bait/target/{bait.Generation}", new CircleGeometry(target.Actor.Position
                        with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
            }
        if (encounter.IsBruteNormal && rule.Component == "NeoBombarianSpecialKB")
        {
            var bruteIndex = 0;
            foreach (var movement in encounter.BruteMovements(viewer))
            {
                var key = $"bozja/brute/movement/{bruteIndex++}";
                if (encounter.BruteProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsSugarNormal && rule.Component is "WarmBomb" or "CoolBomb")
            foreach (var bait in encounter.SugarBaitViews(viewer, rule))
            {
                var cast = bait.Cast;
                f.Preview($"bozja/sugar/bait/{rule.Component}/{cast.Generation}",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, 0, null),
                    outline: bait.Outline);
            }
        if (encounter.IsDaringNormal && rule.Component == "HotImpact" && encounter.DaringTankArea is { } daringTank)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            f.Preview("bozja/daring/tank/area", daringTank.Shape.Resolve(daringTank.Origin with { Y = player!.Position.Y }, 0, null),
                safe: tank && !ReferenceEquals(encounter.DaringTankTarget, viewer), outline: tank);
            if (encounter.DaringTankTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } daringTarget
                && !ReferenceEquals(daringTarget, viewer) && encounter.Arena.Contains(daringTarget.Actor.Position, 0))
                f.Preview("bozja/daring/tank/target", new CircleGeometry(daringTarget.Actor.Position
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        if (encounter.IsDaringNormal && rule.Component is "DeepImpact" or "CutbackBlazeBait")
            foreach (var bait in encounter.DaringBaitViews(viewer, rule))
            {
                var cast = bait.Cast;
                f.Preview($"bozja/daring/bait/{rule.Component}/{cast.Generation}",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    outline: bait.Outline);
            }
        if (encounter.IsDaringNormal && rule.Component == "SickSwellKB")
        {
            var daringIndex = 0;
            foreach (var movement in encounter.DaringMovements(viewer))
            {
                var key = $"bozja/daring/movement/{daringIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsBlackCatNormal && rule.Component == "Overshadow")
            foreach (var bait in encounter.BlackCatOvershadowViews(rule))
            {
                var cast = bait.Cast;
                f.Preview($"bozja/blackcat/bait/{cast.Generation}",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    safe: !ReferenceEquals(bait.Cast.Target, viewer), outline: ReferenceEquals(bait.Cast.Target, viewer));
            }
        if (encounter.IsBlackCatNormal && rule.Component is "ElevateAndEviscerate" or "Shockwave")
        {
            var catIndex = 0;
            foreach (var movement in encounter.BlackCatMovements(viewer, rule))
            {
                var key = $"bozja/blackcat/movement/{rule.Component}/{catIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsTyrantNormal && rule.Component is "RawSteelTankBuster" or "GreatWallOfFire"
            && encounter.TyrantTankArea(rule) is { } tyrantTank)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            var tyrantTarget = tyrantTank.Target;
            f.Preview($"bozja/tyrant/tank/{rule.Component}/area",
                tyrantTank.Shape.Resolve(tyrantTank.Origin with { Y = player!.Position.Y }, tyrantTank.Rotation, null),
                safe: tank && !ReferenceEquals(tyrantTarget, viewer), outline: tank);
            if (tyrantTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }
                && !ReferenceEquals(tyrantTarget, viewer) && encounter.Arena.Contains(tyrantTarget.Actor.Position, 0))
                f.Preview($"bozja/tyrant/tank/{rule.Component}/target", new CircleGeometry(tyrantTarget.Actor.Position
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        if (encounter.IsTyrantNormal && rule.Component == "ForegoneFatality")
        {
            var tetherIndex = 0;
            foreach (var (enemy, target, area) in encounter.TyrantTetherViews(rule))
            {
                var lineKey = $"bozja/tyrant/tether/{tetherIndex++}";
                wanted.Add(lineKey); order.Add(lineKey);
                var p0 = enemy.Actor.Position with { Y = player!.Position.Y };
                var p1 = target.Actor.Position with { Y = player.Position.Y };
                publish.Add(() => Draw.AddLinePreview(lineKey, p0, p1, BozjaEncounter.AlthykTank(target)));
                f.Preview(lineKey + "/area", area.Shape.Resolve(area.Origin with { Y = player.Position.Y }, 0, null),
                    safe: false, outline: ReferenceEquals(target, viewer));
            }
        }
        if (encounter.IsTyrantNormal && rule.Component is "FlatlinerKnockUp" or "ExplosionKnockUp")
        {
            var tyrantKbIndex = 0;
            foreach (var movement in encounter.TyrantMovements(viewer, rule))
            {
                var key = $"bozja/tyrant/movement/{rule.Component}/{tyrantKbIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsLindwurmNormal && rule.Component == "DirectedGrotesquerie")
            foreach (var bait in encounter.LindwurmDirectedViews(rule))
            {
                var cast = bait.Cast;
                f.Preview($"bozja/lindwurm/bait/{cast.Generation}",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    safe: false, outline: ReferenceEquals(bait.Cast.Target, viewer));
            }
        if (encounter.IsLindwurmNormal && rule.Component == "FleshTele")
        {
            var lindIndex = 0;
            foreach (var movement in encounter.LindwurmMovements(viewer))
            {
                var key = $"bozja/lindwurm/movement/{lindIndex++}";
                if (encounter.LindwurmProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsShantoto && rule.Component == "Vidohunir" && encounter.ShantotoTankArea(rule) is { } shantotoTank)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            var shantotoTarget = shantotoTank.Target;
            f.Preview("bozja/shantoto/tank/area",
                shantotoTank.Shape.Resolve(shantotoTank.Origin with { Y = player!.Position.Y }, shantotoTank.Rotation, null),
                safe: tank && !ReferenceEquals(shantotoTarget, viewer), outline: tank);
            if (shantotoTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true }
                && !ReferenceEquals(shantotoTarget, viewer) && encounter.Arena.Contains(shantotoTarget.Actor.Position, 0))
                f.Preview("bozja/shantoto/tank/target", new CircleGeometry(shantotoTarget.Actor.Position
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
    }
    private void DrawRulesFromShantoto(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsShantoto && rule.Component == "AeroDynamics")
        {
            var shantotoKbIdx = 0;
            foreach (var movement in encounter.ShantotoMovements(viewer, rule))
            {
                var key = $"bozja/shantoto/movement/{shantotoKbIdx++}";
                if (encounter.ShantotoProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsAlexanderA32 && rule.Component == "DivineBolt")
            foreach (var (cast, _) in encounter.AlexanderBoltViews(rule))
                f.Preview($"bozja/alexander/bolt/{cast.Generation}",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    safe: false, outline: ReferenceEquals(cast.Target, viewer));
        if (encounter.IsPromathia && rule.Component == "FalseGenesis")
        {
            var platIdx = 0;
            foreach (var (platOrigin, platRot) in encounter.PromathiaFalseGenesisPlatforms(rule))
                f.Preview($"bozja/promathia/platform/{platIdx++}",
                    new RectangleGeometry(platOrigin with { Y = player!.Position.Y }, platRot, 13f, 13f),
                    safe: true);
        }
        if (encounter.IsPromathia && rule.Component == "EmptySeed")
        {
            var promathiaKbIdx = 0;
            foreach (var movement in encounter.PromathiaMovements(viewer, rule))
            {
                var key = $"bozja/promathia/movement/{promathiaKbIdx++}";
                if (encounter.PromathiaProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsShinryuParadox && rule.Component == "DarkNova")
        {
            var shinryuNovaIdx = 0;
            foreach (var (origin, radius, filled) in encounter.ShinryuDarkNovaOutlines(rule))
                f.Preview($"bozja/shinryu/darknova/{shinryuNovaIdx++}", new CircleGeometry(origin with { Y = player!.Position.Y }, radius), outline: !filled);
        }
        if (encounter.IsUltimaOmega && rule.Component == "TrajectoryProjection")
        {
            var ultimaProjIdx = 0;
            foreach (var (origin, radius, filled) in encounter.UltimaTrajectoryOutlines(rule))
                f.Preview($"bozja/ultima/traj/{ultimaProjIdx++}", new CircleGeometry(origin with { Y = player!.Position.Y }, radius), outline: !filled);
        }
        if (encounter.IsUltimaOmega && rule.Component == "TractorBeam")
        {
            var ultimaKbIdx = 0;
            foreach (var movement in encounter.UltimaMovements(viewer, rule))
            {
                var key = $"bozja/ultima/movement/{ultimaKbIdx++}";
                if (encounter.Arena.Contains(movement.To, 0))
                    f.ProjectedActor(key + "/actor", (movement.To, viewer.Actor.Rotation, true), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsKamlanaut && rule.Component == "PrincelyBlow")
        {
            var kamlanautBaitIdx = 0;
            foreach (var (origin, rot, halfW, len, filled) in encounter.KamlanautPrincelyRects(viewer, rule))
                f.Preview($"bozja/kamlanaut/princely/{kamlanautBaitIdx++}",
                    RayRectangleTemplate.Symmetric(halfW * 2f, len).Resolve(origin with { Y = player!.Position.Y }, rot, null),
                    outline: !filled);
        }
        if (encounter.IsKamlanaut && rule.Component is "ShieldBash" or "PrincelyBlowKB")
        {
            var kamlanautKbIdx = 0;
            foreach (var movement in encounter.KamlanautMovements(viewer, rule))
            {
                var key = $"bozja/kamlanaut/movement/{rule.Component}/{kamlanautKbIdx++}";
                if (encounter.KamlanautProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsEaldnarche && rule.Component is "UranosCascade" or "OmegaJavelinSpread" or "StellarBurst")
        {
            var ealdBaitIdx = 0;
            foreach (var (origin, radius, filled) in encounter.EaldBaitOutlines(viewer, rule))
                f.Preview($"bozja/eald/bait/{rule.Component}/{ealdBaitIdx++}",
                    new CircleGeometry(origin with { Y = player!.Position.Y }, radius), outline: !filled);
        }
        if (encounter.IsEaldnarche && rule.Component == "TornadoPull")
        {
            var ealdKbIdx = 0;
            foreach (var movement in encounter.EaldMovements(viewer, rule))
            {
                var key = $"bozja/eald/movement/{ealdKbIdx++}";
                if (encounter.Arena.Contains(movement.To, 0))
                    f.ProjectedActor(key + "/actor", (movement.To, viewer.Actor.Rotation, true), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsPrishe && rule.Component == "AuroralUppercut")
        {
            var prisheKbIdx = 0;
            foreach (var (lineFrom, lineTo) in encounter.PrisheMovements(viewer, rule))
            {
                var key = $"bozja/prishe/movement/{prisheKbIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsPrishe && rule.Component == "AsuranFists" && encounter.PrisheTowerInfo() is { } prisheTower)
            f.Preview("bozja/prishe/tower", new CircleGeometry(prisheTower.Origin with { Y = player!.Position.Y }, 6f),
                outline: true, safe: prisheTower.NumInside >= 24);
        if (encounter.IsPrishe && rule.Component == "NullifyingDropkick" && encounter.PrisheDropkickInfo() is { Target: { } dkTarget })
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            f.Preview("bozja/prishe/dropkick", new CircleGeometry(dkTarget.Actor.Position with { Y = player!.Position.Y }, 6f),
                outline: tank, safe: tank && !ReferenceEquals(dkTarget, viewer));
        }
        if (encounter.IsFafnir && rule.Component == "SharpSpike")
        {
            var spikeIdx = 0;
            foreach (var (origin, radius) in encounter.FafnirSpikeViews(viewer, rule))
                f.Preview($"bozja/fafnir/spike/{spikeIdx++}",
                    new CircleGeometry(origin with { Y = player!.Position.Y }, radius), outline: true);
        }
        if (encounter.IsArkAngels && rule.Component is "Cloudsplitter" or "Dragonfall" or "ArroganceIncarnate")
        {
            var arkBaitIdx = 0;
            foreach (var (origin, radius, outlined) in encounter.ArkAngelsBaitOutlines(viewer, rule))
                f.Preview($"bozja/ark/bait/{rule.Component}/{arkBaitIdx++}",
                    new CircleGeometry(origin with { Y = player!.Position.Y }, radius), outline: outlined);
        }
        if (encounter.IsArkAngels && rule.Component == "Utsusemi")
        {
            var arkUtsuIdx = 0;
            foreach (var (clone, utsuPlayer) in encounter.ArkAngelsUtsusemiTethers(viewer))
            {
                var idx = arkUtsuIdx++;
                f.Preview($"bozja/ark/utsu/{idx}", new CircleGeometry(clone.Actor.Position with { Y = player!.Position.Y }, 10f), outline: true);
                var key = $"bozja/ark/utsu/tether/{idx}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, clone.Actor.Position with { Y = player!.Position.Y }, utsuPlayer.Actor.Position with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsArkAngels && rule.Component == "SpiralFinish")
        {
            var arkKbIdx = 0;
            foreach (var (lineFrom, lineTo) in encounter.ArkAngelsMovements(viewer, rule))
            {
                var key = $"bozja/ark/movement/{arkKbIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsShadowLord && rule.Component is "EchoesOfAgony" or "UnbridledRage")
        {
            var slBaitIdx = 0;
            foreach (var (origin, radius, rot, isRect) in encounter.ShadowLordBaitViews(viewer, rule))
            {
                if (!isRect)
                    f.Preview($"bozja/shadowlord/bait/{rule.Component}/{slBaitIdx++}",
                        new CircleGeometry(origin with { Y = player!.Position.Y }, radius), outline: true);
                else
                {
                    var (s, c) = ((float, float))Math.SinCos(rot);
                    var center = origin + (radius * 0.5f) * new Vector3(s, 0f, c);
                    f.Preview($"bozja/shadowlord/bait/{rule.Component}/{slBaitIdx++}",
                        new RectangleGeometry(center with { Y = player!.Position.Y }, rot, 8f, radius), outline: true);
                }
            }
        }
        if (encounter.IsShadowLord && rule.Component == "DamningStrikes")
        {
            var slTowerIdx = 0;
            foreach (var (origin, correct) in encounter.ShadowLordTowerViews())
                f.Preview($"bozja/shadowlord/tower/{slTowerIdx++}",
                    new CircleGeometry(origin with { Y = player!.Position.Y }, 3f), outline: true, safe: correct);
        }
        if (encounter.IsShadowLord && rule.Component == "DarkNebula")
        {
            var slKbIdx = 0;
            foreach (var (lineFrom, lineTo) in encounter.ShadowLordMovements(viewer, rule))
            {
                var key = $"bozja/shadowlord/movement/{slKbIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsAllianceFinish)
        {
            var afIdx = 0;
            foreach (var (origin, radius, safe) in encounter.OschonStackOutlines(viewer, rule))
                f.Preview($"bozja/af/oschon/stack/{rule.Component}/{afIdx++}",
                    new CircleGeometry(origin with { Y = player!.Position.Y }, radius), safe: safe, outline: true);
            foreach (var (cast, safe) in encounter.RedGirlBaitOutlines(viewer, rule))
                f.Preview($"bozja/af/redgirl/bait/{rule.Component}/{afIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, 0f, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo) in encounter.AllianceFinishMovements(viewer, rule))
            {
                var key = $"bozja/af/movement/{rule.Component}/{afIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
        }
    }
    private void DrawRulesFromDrsPart1(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsDrsPart1)
        {
            var drsIdx = 0;
            foreach (var cast in encounter.Drs1ForegroundOutlines(viewer, rule))
                f.Preview($"bozja/drs1/fg/{rule.Component}/{drsIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: false, outline: true);
            foreach (var (cast, safe) in encounter.Drs2ForegroundOutlines(viewer, rule))
                f.Preview($"bozja/drs2/fg/{rule.Component}/{drsIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (cast, safe) in encounter.Drs7ForegroundOutlines(viewer, rule))
                f.Preview($"bozja/drs7/fg/{rule.Component}/{drsIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            if (rule.Component == "BurningChains" && encounter.Drs1Partner(viewer) is { } drs1Partner)
            {
                const string key = "bozja/drs1/chain";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, viewer.Actor.Position with { Y = player!.Position.Y },
                    drs1Partner.Actor.Position with { Y = player.Position.Y }, false));
            }
            foreach (var (tetherFrom, tetherTo) in encounter.Drs2TetherLines(rule))
            {
                var key = $"bozja/drs2/tether/{drsIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, tetherFrom with { Y = player!.Position.Y }, tetherTo with { Y = player.Position.Y }, false));
            }
            foreach (var (lineFrom, lineTo, _) in encounter.DrsPart1Movements(viewer, rule))
            {
                var key = $"bozja/drs/movement/{rule.Component}/{drsIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var imp in encounter.DrsPart1ImportantPlayers(viewer, rule))
                f.Preview($"bozja/drs1/priority/{imp.BirthOrder}",
                    new CircleGeometry(imp.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.IsDrsPart2)
        {
            var drs2Idx = 0;
            foreach (var (cast, safe) in encounter.Drs6ForegroundOutlines(viewer, rule))
                f.Preview($"bozja/drs6/fg/{rule.Component}/{drs2Idx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo, _) in encounter.DrsPart2Movements(viewer, rule))
            {
                var key = $"bozja/drs2/movement/{rule.Component}/{drs2Idx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var (chessFrom, chessTo, chessSafe) in encounter.Drs8ChessMoves(viewer, rule))
            {
                var key = $"bozja/drs8/chess/{drs2Idx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, chessFrom with { Y = player!.Position.Y }, chessTo with { Y = player.Position.Y }, chessSafe));
            }
            foreach (var imp in encounter.DrsPart2ImportantPlayers(viewer, rule))
                f.Preview($"bozja/drs2/priority/{imp.BirthOrder}",
                    new CircleGeometry(imp.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
            if (rule.Component == "CoatOfArms")
                foreach (var arc in encounter.Drs4ParryArcs())
                    for (var i = 1; i < arc.Points.Length; ++i)
                    {
                        var key = $"bozja/{arc.Key}/{i}";
                        var start = arc.Points[i - 1] with { Y = player!.Position.Y };
                        var end = arc.Points[i] with { Y = player.Position.Y };
                        wanted.Add(key); order.Add(key);
                        publish.Add(() => Draw.AddLinePreview(key, start, end, false));
                    }
            if (encounter.IsDrs8 && rule.Component == "MaelstromsBolt")
            {
                foreach (var ball in encounter.Drs8MaelstromBallLightnings())
                    f.Preview($"bozja/drs8/maelstrom/ball/{drs2Idx++}",
                        new CircleGeometry(ball with { Y = player!.Position.Y }, 8f), safe: false, outline: true);
                foreach (var dome in encounter.Drs8MaelstromDomes())
                    f.Preview($"bozja/drs8/maelstrom/dome/{drs2Idx++}",
                        new CircleGeometry(dome with { Y = player!.Position.Y }, 8f), safe: true, outline: true);
            }
        }
        if (encounter.IsStormbloodExtreme)
        {
            var sbExIdx = 0;
            foreach (var (cast, safe) in encounter.StormbloodExtremeForegroundOutlines(viewer, rule))
                f.Preview($"bozja/sbex/fg/{rule.Component}/{sbExIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo, safe) in encounter.StormbloodExtremeForegroundLines(viewer, rule))
            {
                var key = $"bozja/sbex/line/{rule.Component}/{sbExIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (lineFrom, lineTo, _) in encounter.StormbloodExtremeMovements(viewer, rule))
            {
                var key = $"bozja/sbex/movement/{rule.Component}/{sbExIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var imp in encounter.StormbloodExtremeImportantPlayers(viewer, rule))
                f.Preview($"bozja/sbex/priority/{imp.BirthOrder}",
                    new CircleGeometry(imp.Actor.Position with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        }
        if (encounter.IsEndwalkerExtreme)
        {
            var ewExIdx = 0;
            foreach (var (cast, safe) in encounter.EndwalkerExtremeForegroundOutlines(viewer, rule))
                f.Preview($"bozja/ewex/fg/{rule.Component}/{ewExIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo, safe) in encounter.EndwalkerExtremeForegroundLines(viewer, rule))
            {
                var key = $"bozja/ewex/line/{rule.Component}/{ewExIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (lineFrom, lineTo) in encounter.EndwalkerExtremeMovements(viewer, rule))
            {
                var key = $"bozja/ewex/movement/{rule.Component}/{ewExIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var (impActor, impDanger, _) in encounter.EndwalkerExtremeImportantPlayers(viewer, rule))
                f.Preview($"bozja/ewex/priority/{impActor.BirthOrder}/{ewExIdx++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
        }
        if (encounter.IsForkedNormalIndex)
        {
            var idxFg = 0;
            foreach (var (cast, safe) in encounter.ForkedNormalIndexForegroundOutlines(viewer, rule))
                f.Preview($"bozja/ftmn4/fg/{rule.Component}/{idxFg++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (impActor, impDanger, _) in encounter.ForkedNormalIndexImportantPlayers(rule))
                f.Preview($"bozja/ftmn4/priority/{impActor.BirthOrder}/{idxFg++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
        }
        if (encounter.IsEndwalkerMsqSolo)
        {
            var ewFg = 0;
            if (rule.Component == "AkhMorn")
                foreach (var (cast, safe) in encounter.EndwalkerMsqForegroundOutlines(viewer))
                    f.Preview($"bozja/ewmsq/fg/{rule.Component}/{ewFg++}",
                        cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            if (rule.Component == "AfflatusAzem")
            {
                foreach (var (impActor, impDanger, _) in encounter.EndwalkerMsqImportantPlayers(viewer))
                    f.Preview($"bozja/ewmsq/priority/{impActor.BirthOrder}/{ewFg++}",
                        new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
                foreach (var (lineFrom, lineTo, safe) in encounter.EndwalkerMsqForegroundLines())
                {
                    var key = $"bozja/ewmsq/line/{rule.Component}/{ewFg++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
                }
            }
        }
        if (encounter.IsQuestBossWave1)
        {
            var w1Fg = 0;
            foreach (var (cast, safe) in encounter.QuestBossWave1ForegroundOutlines(viewer))
                if (cast.Rule == rule)
                    f.Preview($"bozja/w1/fg/{rule.Component}/{w1Fg++}",
                        cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            if (rule.Component is "Skydrive" or "BlissfulHammer" or "Focus" or "ThePallOfLight" or "Anguish" or "SanctifiedStone")
                foreach (var (impActor, impDanger, _) in encounter.QuestBossWave1ImportantPlayers(viewer))
                    f.Preview($"bozja/w1/priority/{impActor.BirthOrder}/{w1Fg++}",
                        new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
            if (rule.Component is "TargetPriorityHandler" or "BombTether")
                foreach (var (lineFrom, lineTo, safe, _) in encounter.QuestBossWave1ForegroundLines())
                {
                    var key = $"bozja/w1/line/{rule.Component}/{w1Fg++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
                }
        }
        if (encounter.IsQuestBossWave2A)
        {
            var w2aFg = 0;
            foreach (var (cast, safe) in encounter.QuestBossWave2AForegroundOutlines(viewer))
                if (cast.Rule == rule)
                    f.Preview($"bozja/w2a/fg/{rule.Component}/{w2aFg++}",
                        cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            if (rule.Component is "GustFront" or "MiniSupercell")
                foreach (var (impActor, impDanger, _) in encounter.QuestBossWave2AImportantPlayers(viewer))
                    f.Preview($"bozja/w2a/priority/{impActor.BirthOrder}/{w2aFg++}",
                        new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
            foreach (var (lineFrom, lineTo, safe, _) in encounter.QuestBossWave2AForegroundLines())
            {
                var key = $"bozja/w2a/line/{rule.Component}/{w2aFg++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
        }
        if (encounter.IsQuestBossWave2B)
        {
            var w2bFg = 0;
            foreach (var (cast, safe) in encounter.QuestBossWave2BForegroundOutlines(viewer))
                if (cast.Rule == rule)
                    f.Preview($"bozja/w2b/fg/{rule.Component}/{w2bFg++}",
                        cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            if (rule.Component is "SelfDestruct" or "AntiPersonnelMissile" or "GungnirSpread" or "LunarGungnir1" or "LunarGungnir2")
                foreach (var (impActor, impDanger, _) in encounter.QuestBossWave2BImportantPlayers(viewer))
                    f.Preview($"bozja/w2b/priority/{impActor.BirthOrder}/{w2bFg++}",
                        new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
            foreach (var (lineFrom, lineTo, safe, _) in encounter.QuestBossWave2BForegroundLines())
            {
                var key = $"bozja/w2b/line/{rule.Component}/{w2bFg++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
        }
        if (encounter.IsQuestBossWave2C)
        {
            var w2cFg = 0;
            foreach (var (cast, safe) in encounter.QuestBossWave2CForegroundOutlines(viewer))
                if (cast.Rule == rule)
                    f.Preview($"bozja/w2c/fg/{rule.Component}/{w2cFg++}",
                        cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            if (rule.Component is "ZoomIn" or "SanctifiedFireIII" or "TwistedTalent" or "RumblingThunder" or "Thunderbolt" or "CodexOfGravity")
                foreach (var (impActor, impDanger, _) in encounter.QuestBossWave2CImportantPlayers(viewer))
                    f.Preview($"bozja/w2c/priority/{impActor.BirthOrder}/{w2cFg++}",
                        new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
            foreach (var (lineFrom, lineTo, safe, _) in encounter.QuestBossWave2CForegroundLines())
            {
                var key = $"bozja/w2c/line/{rule.Component}/{w2cFg++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
        }
        if (encounter.IsForkedBlood)
        {
            var fbIdx = 0;
            foreach (var (cast, safe) in encounter.ForkedBloodForegroundOutlines(viewer, rule))
                f.Preview($"bozja/fb/fg/{rule.Component}/{fbIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo, safe) in encounter.ForkedBloodForegroundLines(viewer, rule))
            {
                var key = $"bozja/fb/line/{rule.Component}/{fbIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (lineFrom, lineTo) in encounter.ForkedBloodMovements(viewer, rule))
            {
                var key = $"bozja/fb/movement/{rule.Component}/{fbIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var (impActor, impDanger, _) in encounter.ForkedBloodImportantPlayers(viewer, rule))
                f.Preview($"bozja/fb/priority/{impActor.BirthOrder}/{fbIdx++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f), safe: !impDanger);
        }
        if (encounter.IsDawntrailSavage)
        {
            var dtSavIdx = 0;
            foreach (var (cast, safe) in encounter.DawntrailSavageForegroundOutlines(viewer, rule))
                f.Preview($"bozja/dtsav/fg/{rule.Component}/{dtSavIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo, safe) in encounter.DawntrailSavageForegroundLines(viewer, rule))
            {
                var key = $"bozja/dtsav/line/{rule.Component}/{dtSavIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (lineFrom, lineTo) in encounter.DawntrailSavageMovements(viewer, rule))
            {
                var key = $"bozja/dtsav/movement/{rule.Component}/{dtSavIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var (objPos, _, objSafe, objIsObject) in encounter.DawntrailSavageForegroundObjects(viewer, rule))
                f.Preview($"bozja/dtsav/obj/{rule.Component}/{dtSavIdx++}",
                    new CircleGeometry(objPos with { Y = player!.Position.Y }, .5f),
                    color: objSafe ? new Vector4(0, 1, 0, 1) : (objIsObject ? new Vector4(1, 128f / 255f, 0, 1) : new Vector4(1, 0, 0, 1)));
            foreach (var (impActor, impDanger, customColor) in encounter.DawntrailSavageImportantPlayers(viewer, rule))
                f.Preview($"bozja/dtsav/priority/{impActor.BirthOrder}/{dtSavIdx++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f),
                    safe: !impDanger && customColor != true,
                    color: customColor == true ? new Vector4(0, 1, 1, 1) : null);
        }
    }
    private void DrawRulesFromDawntrailChaotic(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsDawntrailChaotic)
        {
            var dtChIdx = 0;
            foreach (var (cast, safe) in encounter.DawntrailChaoticForegroundOutlines(viewer, rule))
                f.Preview($"bozja/dtch/fg/{rule.Component}/{dtChIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true);
            foreach (var (lineFrom, lineTo, safe) in encounter.DawntrailChaoticForegroundLines(viewer, rule))
            {
                var key = $"bozja/dtch/line/{rule.Component}/{dtChIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (lineFrom, lineTo) in encounter.DawntrailChaoticMovements(viewer, rule))
            {
                var key = $"bozja/dtch/movement/{rule.Component}/{dtChIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var (impActor, impDanger, customColor) in encounter.DawntrailChaoticImportantPlayers(viewer, rule))
                f.Preview($"bozja/dtch/priority/{impActor.BirthOrder}/{dtChIdx++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f),
                    safe: !impDanger && customColor != true,
                    color: customColor == true ? new Vector4(0, 1, 1, 1) : null);
        }
        if (encounter.IsStormbloodUltimate)
        {
            var sbUltIdx = 0;
            foreach (var (cast, safe, objectColor) in encounter.StormbloodUltimateForegroundOutlines(viewer, rule))
                f.Preview($"bozja/sbult/fg/{rule.Component}/{sbUltIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    safe: safe && !objectColor, outline: true,
                    color: objectColor ? new Vector4(1, 128f / 255f, 0, 1) : null);
            foreach (var (lineFrom, lineTo, safe, noColor) in encounter.StormbloodUltimateForegroundLines(rule))
            {
                var key = $"bozja/sbult/line/{rule.Component}/{sbUltIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe && !noColor));
            }
            foreach (var (lineFrom, lineTo, safe) in encounter.StormbloodUltimateMovements(viewer, rule))
            {
                var key = $"bozja/sbult/movement/{rule.Component}/{sbUltIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: !safe);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (impActor, impDanger, objectColor, cyanColor) in encounter.StormbloodUltimateImportantPlayers(viewer, rule))
                f.Preview($"bozja/sbult/priority/{impActor.BirthOrder}/{sbUltIdx++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f),
                    safe: !impDanger && !objectColor && !cyanColor,
                    color: objectColor ? new Vector4(1, 128f / 255f, 0, 1) : (cyanColor ? new Vector4(0, 1, 1, 1) : null));
        }
        if (encounter.IsEndwalkerSavage)
        {
            var ewSavIdx = 0;
            foreach (var (cast, safe, dangerColor) in encounter.EndwalkerSavageForegroundOutlines(viewer, rule))
                f.Preview($"bozja/ewsav/fg/{rule.Component}/{ewSavIdx++}",
                    cast.Shape!.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe, outline: true,
                    color: dangerColor ? new Vector4(1, 0, 0, 1) : null);
            foreach (var (lineFrom, lineTo, safe, _) in encounter.EndwalkerSavageForegroundLines(viewer, rule))
            {
                var key = $"bozja/ewsav/line/{rule.Component}/{ewSavIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
            }
            foreach (var (lineFrom, lineTo) in encounter.EndwalkerSavageMovements(viewer, rule))
            {
                var key = $"bozja/ewsav/movement/{rule.Component}/{ewSavIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            foreach (var (projPos, projRot, projDanger) in encounter.EndwalkerSavageForegroundProjectedActors(viewer, rule))
                f.ProjectedActor($"bozja/ewsav/proj/{rule.Component}/{ewSavIdx++}", (projPos, projRot, encounter.Arena.Contains(projPos, 0)), danger: projDanger);
            foreach (var (impActor, impDanger, customColor) in encounter.EndwalkerSavageImportantPlayers(viewer, rule))
                f.Preview($"bozja/ewsav/priority/{impActor.BirthOrder}/{ewSavIdx++}",
                    new CircleGeometry(impActor.Actor.Position with { Y = player!.Position.Y }, .5f),
                    safe: !impDanger && customColor != true,
                    color: customColor == true ? new Vector4(0, 1, 1, 1) : null);
        }
        if (encounter.IsCE115 && rule.Component is "CostOfLiving" or "BuyersRemorseForcedMarch")
        {
            var ce115KbIdx = 0;
            foreach (var (lineFrom, lineTo) in encounter.CE115Movements(viewer, rule))
            {
                var key = $"bozja/ce115/{rule.Component}/movement/{ce115KbIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsBozjaDuel && rule.Component is "WindsPeakKB" or "Backdraft")
        {
            var duelKbIdx = 0;
            foreach (var (lineFrom, lineTo) in encounter.DuelMovements(viewer, rule))
            {
                var key = $"bozja/duel/movement/{duelKbIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, viewer.Actor.Rotation, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsDuel2Lyon && rule.Component == "DynasticFlame")
        {
            var duelBaitIdx = 0;
            foreach (var (baitSrc, baitTgt, radius) in encounter.DuelBaitViews())
            {
                var key = $"bozja/duel/bait/{duelBaitIdx}";
                f.Preview(key, new CircleGeometry(baitTgt.Actor.Position with { Y = player!.Position.Y }, radius), outline: true);
                var tetherKey = $"bozja/duel/bait/tether/{duelBaitIdx++}";
                wanted.Add(tetherKey); order.Add(tetherKey);
                var p1 = baitSrc.Actor.Position with { Y = player.Position.Y };
                var p2 = baitTgt.Actor.Position with { Y = player.Position.Y };
                publish.Add(() => Draw.AddLinePreview(tetherKey, p1, p2, false));
            }
        }
        if (encounter.IsBozjaDuelP2)
        {
            var p2MoveIdx = 0;
            foreach (var (lineFrom, lineTo, lineDir) in encounter.DuelP2Movements(viewer, rule))
            {
                var key = $"bozja/duel/{rule.Component}/movement/{p2MoveIdx++}";
                f.ProjectedActor(key + "/actor", (lineTo, lineDir, encounter.Arena.Contains(lineTo, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
            }
            if (rule.Component == "InfraredHomingMissileBait")
            {
                var p2BaitIdx = 0;
                foreach (var (baitTarget, radius) in encounter.DuelP2BaitOutlines())
                    f.Preview($"bozja/duel/gabriel/bait/{p2BaitIdx++}",
                        new CircleGeometry(baitTarget.Actor.Position with { Y = player!.Position.Y }, radius), outline: true);
            }
            if (rule.Component is "MagitekCannonChase" or "ProactiveMunition")
            {
                var p2ChaseIdx = 0;
                foreach (var (lineFrom, lineTo) in encounter.DuelP2ChaserLines())
                {
                    var key = $"bozja/duel/{rule.Component}/chase/{p2ChaseIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, false));
                }
            }
            var p2TowerIdx = 0;
            foreach (var (tOrigin, tRadius, tSafe, tOutline, tBg) in encounter.DuelP2TowerViews(viewer, rule))
            {
                if (tBg)
                    f.Preview($"bozja/duel/{rule.Component}/tower/{p2TowerIdx}/bg",
                        new CircleGeometry(tOrigin with { Y = player!.Position.Y }, tRadius));
                if (tOutline)
                    f.Preview($"bozja/duel/{rule.Component}/tower/{p2TowerIdx}/outline",
                        new CircleGeometry(tOrigin with { Y = player!.Position.Y }, tRadius), outline: true, safe: tSafe);
                ++p2TowerIdx;
            }
            if (rule.Component == "RightArmRayBuffed")
            {
                var p2SafeIdx = 0;
                foreach (var safeOrigin in encounter.DuelDabogRaySafeCircles())
                    f.Preview($"bozja/duel/dabog/safe/{p2SafeIdx++}",
                        new CircleGeometry(safeOrigin with { Y = player!.Position.Y }, 1f), safe: true, outline: true);
            }
        }
        if (encounter.IsC01Ass)
        {
            var c01FgIdx = 0;
            foreach (var (kbFrom, kbTo, rot, safe) in encounter.SilkieKnockbackMovements(viewer, rule))
            {
                var key = $"bozja/c01ass/silkie/kb/{c01FgIdx++}";
                f.ProjectedActor(key + "/actor", (kbTo, rot, safe), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, kbFrom with { Y = player!.Position.Y }, kbTo with { Y = player.Position.Y }, false));
            }
            foreach (var (puffActor, cat) in encounter.SilkiePuffTrackerActors(rule))
            {
                var col = cat switch
                {
                    "bracing" => new Vector4(0.2f, 1f, 0.2f, 1f),
                    "chilling" => new Vector4(0.2f, 0.6f, 1f, 1f),
                    _ => new Vector4(1f, 0.9f, 0.2f, 1f),
                };
                f.Preview($"bozja/c01ass/silkie/puff/{puffActor.BirthOrder}",
                    new CircleGeometry(puffActor.Actor.Position with { Y = player!.Position.Y }, puffActor.Actor.HitboxRadius > 0f ? puffActor.Actor.HitboxRadius : 1f),
                    color: col);
            }
            foreach (var (tetherFrom, tetherTo) in encounter.SilkiePuffTetherLines(viewer, rule))
            {
                var key = $"bozja/c01ass/silkie/tether/{c01FgIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, tetherFrom with { Y = player!.Position.Y }, tetherTo with { Y = player.Position.Y }, false));
            }
            foreach (var (spActor, same) in encounter.SilkieStaticSpreadRings(viewer, rule))
                f.Preview($"bozja/c01ass/silkie/static/{spActor.BirthOrder}",
                    new CircleGeometry(spActor.Actor.Position with { Y = player!.Position.Y }, 5f),
                    outline: true, strokeThickness: same ? 2 : 1);
            foreach (var (gActor, gRadius, gSafe) in encounter.GladiatorForegroundRings(viewer, rule))
                f.Preview($"bozja/c01ass/gladiator/fg/{gActor.BirthOrder}/{c01FgIdx++}",
                    new CircleGeometry(gActor.Actor.Position with { Y = player!.Position.Y }, gRadius),
                    outline: true, safe: gSafe, strokeThickness: 2);
            foreach (var (origin, rot) in encounter.ShadowcasterFractureOutline(rule))
                f.Preview($"bozja/c01ass/shadow/fracture/{c01FgIdx++}",
                    BozjaEncounter.ShadowCleaveShape.Resolve(origin with { Y = player!.Position.Y }, rot, null), outline: true);
            foreach (var (scActor, scRadius, scSafe, scOutline) in encounter.ShadowcasterForegroundCircles(viewer, rule))
                f.Preview($"bozja/c01ass/shadow/fg/{scActor.BirthOrder}/{c01FgIdx++}",
                    new CircleGeometry(scActor.Actor.Position with { Y = player!.Position.Y }, scRadius > 0f ? scRadius : 1f),
                    safe: scSafe, outline: scOutline);
            foreach (var (pwOrigin, pwRadius) in encounter.ShadowcasterPortalWaveOutlines(viewer, rule))
                f.Preview($"bozja/c01ass/shadow/waveportal/{c01FgIdx++}",
                    new CircleGeometry(pwOrigin with { Y = player!.Position.Y }, pwRadius),
                    safe: true, outline: true, strokeThickness: 2);
            foreach (var (crypticFrom, crypticTo, colorKind) in encounter.ShadowcasterCrypticLines(viewer, rule))
            {
                var key = $"bozja/c01ass/shadow/cryptic/{c01FgIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, crypticFrom with { Y = player!.Position.Y }, crypticTo with { Y = player.Position.Y }, colorKind == 1));
            }
        }
    }
    private void DrawRulesFromC02Amr(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsC02Amr)
        {
            var c02FgIdx = 0;
            foreach (var (scSrc, scTarget) in encounter.C021ShishioSplittingCryBaits(rule))
            {
                var dir = MathF.Atan2(scTarget.Actor.Position.X - scSrc.Actor.Position.X, scTarget.Actor.Position.Z - scSrc.Actor.Position.Z);
                f.Preview($"bozja/c02amr/shishio/split/{c02FgIdx++}",
                    RayRectangleTemplate.Symmetric(14f, 60f).Resolve(scSrc.Actor.Position with { Y = player!.Position.Y }, dir, null),
                    outline: true);
            }
            foreach (var (ghost, gTarget) in encounter.C021ShishioReishoGhosts(rule))
            {
                f.Preview($"bozja/c02amr/shishio/ghost/{ghost.BirthOrder}",
                    new CircleGeometry(ghost.Actor.Position with { Y = player!.Position.Y }, ghost.Actor.HitboxRadius > 0f ? ghost.Actor.HitboxRadius : 2f),
                    color: new(1f, 0.5f, 0f, 1f));
                if (gTarget != null)
                {
                    var key = $"bozja/c02amr/shishio/tether/{c02FgIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, ghost.Actor.Position with { Y = player!.Position.Y }, gTarget.Actor.Position with { Y = player.Position.Y }, false));
                }
            }
            foreach (var (tPos, tSafe) in encounter.C021ShishioVermilionTowers(viewer, rule))
                f.Preview($"bozja/c02amr/shishio/tower/{c02FgIdx++}",
                    new CircleGeometry(tPos with { Y = player!.Position.Y }, 4f), outline: true, safe: tSafe, strokeThickness: 2);
            foreach (var (fActor, fRadius, fSafe) in encounter.C021ShishioForegroundRings(viewer, rule))
                f.Preview($"bozja/c02amr/shishio/fg/{fActor.BirthOrder}/{c02FgIdx++}",
                    new CircleGeometry(fActor.Actor.Position with { Y = player!.Position.Y }, fRadius), outline: true, safe: fSafe, strokeThickness: 2);
            foreach (var (bCaster, bTarget, bShape) in encounter.C022GoraiBaitShapes(viewer, rule))
            {
                var centered = rule.Component is "TorchingTorment" or "WorldlyPursuitBait";
                var origin = centered ? bTarget.Actor.Position : bCaster.Actor.Position;
                var rot = centered ? 0f : MathF.Atan2(bTarget.Actor.Position.X - bCaster.Actor.Position.X, bTarget.Actor.Position.Z - bCaster.Actor.Position.Z);
                f.Preview($"bozja/c02amr/gorai/bait/{c02FgIdx++}",
                    bShape.Resolve(origin with { Y = player!.Position.Y }, rot, null), outline: true);
            }
            foreach (var (gActor, gRadius, gSafe, gOutline) in encounter.C022GoraiForegroundCircles(viewer, rule))
                f.Preview($"bozja/c02amr/gorai/fg/{gActor.BirthOrder}/{c02FgIdx++}",
                    new CircleGeometry(gActor.Actor.Position with { Y = player!.Position.Y }, gRadius),
                    outline: gOutline, safe: gSafe, color: gOutline ? null : new(1f, 0.5f, 0f, 1f));
            foreach (var (tPos, tRadius, tSafe) in encounter.C022GoraiTowerOutlines(viewer, rule))
                f.Preview($"bozja/c02amr/gorai/tower/{c02FgIdx++}",
                    new CircleGeometry(tPos with { Y = player!.Position.Y }, tRadius), outline: true, safe: tSafe, strokeThickness: 2);
            foreach (var (kbStart, kbEnd, kbRot, kbSafe) in encounter.C022GoraiKnockbacks(viewer, rule))
            {
                var key = $"bozja/c02amr/gorai/kb/{c02FgIdx++}";
                f.ProjectedActor(key + "/actor", (kbEnd, kbRot, kbSafe), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, kbStart with { Y = player!.Position.Y }, kbEnd with { Y = player.Position.Y }, false));
            }
            foreach (var (mOrigin, mRot, mShape) in encounter.C023MokoBaitShapes(rule))
                f.Preview($"bozja/c02amr/moko/bait/{c02FgIdx++}",
                    mShape.Resolve(mOrigin with { Y = player!.Position.Y }, mRot, null), outline: true);
            foreach (var (vActor, vRadius, vSafe) in encounter.C023MokoVengeanceRings(viewer, rule))
                f.Preview($"bozja/c02amr/moko/fg/{vActor.BirthOrder}/{c02FgIdx++}",
                    new CircleGeometry(vActor.Actor.Position with { Y = player!.Position.Y }, vRadius), outline: true, safe: vSafe, strokeThickness: 2);
            foreach (var sPos in encounter.C023MokoSafespots(viewer, rule))
                f.Preview($"bozja/c02amr/moko/safe/{c02FgIdx++}",
                    new CircleGeometry(sPos with { Y = player!.Position.Y }, 1f), outline: true, safe: true);
        }
        if (encounter.IsC03Aai)
        {
            var c03FgIdx = 0;
            foreach (var (kbFrom, kbTo, kbRot, kbSafe) in encounter.C031KetudukeKnockbacks(viewer, rule))
            {
                var key = $"bozja/c03aai/ketuduke/kb/{c03FgIdx++}";
                f.ProjectedActor(key + "/actor", (kbTo, kbRot, kbSafe), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, kbFrom with { Y = player!.Position.Y }, kbTo with { Y = player.Position.Y }, false));
            }
            foreach (var (rSrc, rTarget) in encounter.C031KetudukeRoarBaits(rule))
            {
                var dir = MathF.Atan2(rTarget.Actor.Position.X - rSrc.Actor.Position.X, rTarget.Actor.Position.Z - rSrc.Actor.Position.Z);
                f.Preview($"bozja/c03aai/ketuduke/roar/{c03FgIdx++}",
                    new FanTemplate(60f, MathF.PI).Resolve(rSrc.Actor.Position with { Y = player!.Position.Y }, dir, null),
                    outline: true);
            }
            foreach (var (sActor, sSafe) in encounter.C031KetudukeSnakes(viewer, rule))
            {
                f.Preview($"bozja/c03aai/ketuduke/snake/{sActor.BirthOrder}",
                    new CircleGeometry(sActor.Actor.Position with { Y = player!.Position.Y }, sActor.Actor.HitboxRadius > 0f ? sActor.Actor.HitboxRadius : 1.12f),
                    color: new(1f, 0.5f, 0f, 1f));
                if (sSafe)
                    f.Preview($"bozja/c03aai/ketuduke/snake/safe/{sActor.BirthOrder}",
                        new CircleGeometry(sActor.Actor.Position with { Y = player!.Position.Y }, 1f),
                        outline: true, safe: true);
            }
            foreach (var (tPos, tSafe) in encounter.C031KetudukeTowers(viewer, rule))
                f.Preview($"bozja/c03aai/ketuduke/tower/{c03FgIdx++}",
                    new CircleGeometry(tPos with { Y = player!.Position.Y }, 4f), outline: true, safe: tSafe, strokeThickness: 2);
            foreach (var pSpot in encounter.C032LalaPlanarSafeSpots(viewer, rule))
                f.Preview($"bozja/c03aai/lala/planar/{c03FgIdx++}",
                    new CircleGeometry(pSpot with { Y = player!.Position.Y }, 1f), outline: true, safe: true);
            foreach (var (mFrom, mTo, mRot) in encounter.C032LalaMarchMovements(viewer, rule))
            {
                var key = $"bozja/c03aai/lala/march/{c03FgIdx++}";
                f.ProjectedActor(key + "/actor", (mTo, mRot, encounter.Arena.Contains(mTo, 0f)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, mFrom with { Y = player!.Position.Y }, mTo with { Y = player.Position.Y }, false));
            }
            foreach (var (kbFrom, kbTo, kbRot, kbSafe) in encounter.C033StaticeKnockbacks(viewer, rule))
            {
                var key = $"bozja/c03aai/statice/kb/{c03FgIdx++}";
                f.ProjectedActor(key + "/actor", (kbTo, kbRot, kbSafe), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, kbFrom with { Y = player!.Position.Y }, kbTo with { Y = player.Position.Y }, false));
            }
            foreach (var (gFrom, gTo, gRot) in encounter.C033StaticeGlitterMovements(viewer, rule))
            {
                var key = $"bozja/c03aai/statice/glitter/{c03FgIdx++}";
                f.ProjectedActor(key + "/actor", (gTo, gRot, encounter.Arena.Contains(gTo, 0f)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, gFrom with { Y = player!.Position.Y }, gTo with { Y = player.Position.Y }, false));
            }
            foreach (var (fAdd, fFrom, fTo) in encounter.C033StaticeFireworksTethers(viewer, rule))
            {
                if (fAdd != null)
                    f.Preview($"bozja/c03aai/statice/fwadd/{fAdd.BirthOrder}",
                        new CircleGeometry(fAdd.Actor.Position with { Y = player!.Position.Y }, fAdd.Actor.HitboxRadius > 0f ? fAdd.Actor.HitboxRadius : 1f),
                        color: new(1f, 0.5f, 0f, 1f));
                var key = $"bozja/c03aai/statice/fwtether/{c03FgIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, fFrom with { Y = player!.Position.Y }, fTo with { Y = player.Position.Y }, false));
            }
            foreach (var (cFrom, cTo) in encounter.C033StaticeChainLines(viewer, rule))
            {
                var key = $"bozja/c03aai/statice/chain/{c03FgIdx++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, cFrom with { Y = player!.Position.Y }, cTo with { Y = player.Position.Y }, true));
            }
            foreach (var (sPos, sSafe) in encounter.C033StaticeSafespots(viewer, rule))
                f.Preview($"bozja/c03aai/statice/safe/{c03FgIdx++}",
                    new CircleGeometry(sPos with { Y = player!.Position.Y }, 1f),
                    outline: true, safe: sSafe, color: sSafe ? null : new(1f, 0f, 0f, 1f));
        }
        if (encounter.IsEaldnarche && rule.Component == "OrbitalLevin")
            foreach (var source in encounter.EaldLevinSources(viewer))
                f.Preview($"bozja/eald/levin/{source.BirthOrder}",
                    new CircleGeometry(source.Actor.Position with { Y = player!.Position.Y }, source.Actor.HitboxRadius > 0f ? source.Actor.HitboxRadius : 1.5f),
                    outline: true, color: new(1, 128 / 255f, 0, 1), strokeThickness: 2);
        if (encounter.IsHowlingNormal && rule.Component == "GreatDivide" && encounter.HowlingTankArea is { } divide)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            f.Preview("bozja/howling/tank/area", divide.Shape.Resolve(divide.Origin with { Y = player!.Position.Y }, divide.Rotation, null),
                safe: tank && !ReferenceEquals(encounter.HowlingTankTarget, viewer), outline: tank);
            if (encounter.HowlingTankTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } divideTarget
                && !ReferenceEquals(divideTarget, viewer) && encounter.Arena.Contains(divideTarget.Actor.Position, 0))
                f.Preview("bozja/howling/tank/target", new CircleGeometry(divideTarget.Actor.Position
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        if (encounter.IsBomberNormal && rule.Component == "KnuckleSandwich" && encounter.BomberTankArea is { } tankArea)
        {
            var tank = BozjaEncounter.AlthykTank(viewer);
            f.Preview("bozja/bomber/tank/area", tankArea.Shape.Resolve(tankArea.Origin with { Y = player!.Position.Y }, tankArea.Rotation, null),
                safe: tank && !ReferenceEquals(encounter.BomberTankTarget, viewer), outline: tank);
            if (encounter.BomberTankTarget is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } bomberTarget
                && !ReferenceEquals(bomberTarget, viewer) && encounter.Arena.Contains(bomberTarget.Actor.Position, 0))
                f.Preview("bozja/bomber/tank/target", new CircleGeometry(bomberTarget.Actor.Position
                    with { Y = player!.Position.Y }, .5f), color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        if (encounter.IsBomberNormal && rule.Component == "BarbarousBarrageKnockback")
        {
            var bomberIndex = 0;
            foreach (var movement in encounter.BomberMovements(viewer))
            {
                var key = $"bozja/bomber/movement/{bomberIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsMerchantSword)
        {
            var swordIndex = 0;
            foreach (var movement in encounter.SwordMovements(viewer, rule))
            {
                var key = $"bozja/sword/movement/{rule.Component}/{swordIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, movement.Direction, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsMerchantDarya)
        {
            var daryaIndex = 0;
            foreach (var movement in encounter.DaryaMovements(viewer, rule))
            {
                var key = $"bozja/darya/{rule.Component}/{daryaIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, movement.Direction, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsShishuChochin && rule.Component == "Lanterns")
        {
            var lanternIdx = 0;
            foreach (var lantern in encounter.ShishuChochinLanterns())
                f.Preview($"bozja/shishuchochin/lantern/{lanternIdx++}",
                    new CircleGeometry(lantern with { Y = player!.Position.Y }, 5f),
                    safe: true, outline: true, strokeThickness: 5f);
        }
    }
    private void DrawRulesFromC01Amt(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsC01Amt)
        {
            var amtIdx = 0;
            if (encounter.IsC01AmtDarya)
            {
                foreach (var cellCenter in encounter.C011DaryaSpearGridCenters(rule))
                    f.Preview($"bozja/c01amt/darya/grid/{amtIdx++}",
                        new RectangleGeometry(cellCenter with { Y = player!.Position.Y }, 0f, 8f, 8f),
                        color: new(1f, 1f, 1f, 1f), outline: true, strokeThickness: 2f);
                foreach (var movement in encounter.C011DaryaMovements(viewer, rule))
                {
                    var key = $"bozja/c01amt/darya/march/{amtIdx++}";
                    if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                        f.ProjectedActor(key + "/actor", (marker, movement.Direction, encounter.Arena.Contains(movement.To, 0f)), danger: true);
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
                }
                if (rule.Component == "SeaShackles")
                    foreach (var (lineFrom, lineTo, safe) in encounter.C011DaryaShackleLines(viewer))
                    {
                        var key = $"bozja/c01amt/darya/shackle/line/{amtIdx++}";
                        wanted.Add(key); order.Add(key);
                        publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
                    }
                if (rule.Component is "Hydrobullet" or "Tidalspout" or "HydrobulletStack")
                    foreach (var (center, radius, safe) in encounter.C011DaryaOutlines(viewer))
                        f.Preview($"bozja/c01amt/darya/ss/{rule.Component}/{amtIdx++}",
                            new CircleGeometry(center with { Y = player!.Position.Y }, radius), safe: safe, outline: true);
            }
            else if (encounter.IsC01AmtPari)
            {
                foreach (var cellCenter in encounter.C013PariGridCenters(rule))
                    f.Preview($"bozja/c01amt/pari/grid/{amtIdx++}",
                        new RectangleGeometry(cellCenter with { Y = player!.Position.Y }, 0f, 10f, 10f),
                        color: new(1f, 1f, 1f, 1f), outline: true, strokeThickness: 2f);
                if (rule.Component == "FireChains" && encounter.C013PariChainPartner(viewer) is { } pariPartner)
                {
                    var key = "bozja/c01amt/pari/chain/line";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, viewer.Actor.Position with { Y = player!.Position.Y },
                        pariPartner.Actor.Position with { Y = player.Position.Y }, false));
                }
                foreach (var (center, radius, safe, danger) in encounter.C013PariOutlines(viewer, rule))
                    f.Preview($"bozja/c01amt/pari/ss/{rule.Component}/{amtIdx++}",
                        new CircleGeometry(center with { Y = player!.Position.Y }, radius), safe: safe, outline: true,
                        color: danger ? new(1f, 0f, 0f, 1f) : null);
                if (rule.Component == "Doubling")
                    foreach (var (tPos, tSafe) in encounter.C013PariDoublingTowers(viewer))
                        f.Preview($"bozja/c01amt/pari/tower/{amtIdx++}",
                            new CircleGeometry(tPos with { Y = player!.Position.Y }, 4f), outline: true, safe: tSafe, strokeThickness: 2f);
            }
        }
        if (encounter.IsAd01Darya)
        {
            var ad01DaryaIndex = 0;
            foreach (var movement in encounter.Ad01DaryaMovements(viewer, rule))
            {
                var key = $"bozja/ad01darya/{rule.Component}/{ad01DaryaIndex++}";
                if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, movement.Direction, encounter.Arena.Contains(movement.To, 0)), danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
            if (rule.Component == "SeaShackles")
            {
                var shackleIdx = 0;
                foreach (var (lineFrom, lineTo, safe) in encounter.Ad01DaryaShackleLines(viewer))
                {
                    var key = $"bozja/ad01darya/shackle/line/{shackleIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
                }
            }
            if (rule.Component is "Hydrobullet" or "HydrobulletSpread" or "TidalSpout")
            {
                var outlineIdx = 0;
                foreach (var (center, radius, safe) in encounter.Ad01DaryaOutlines(viewer))
                    f.Preview($"bozja/ad01darya/ss/{rule.Component}/{outlineIdx++}",
                        new CircleGeometry(center with { Y = player!.Position.Y }, radius), safe: safe, outline: true);
            }
        }
        if (encounter.IsAd01Pari)
        {
            if (rule.Component == "CharmedChains" && encounter.Ad01PariChainPartner(viewer) is { } chainPartner)
            {
                var key = "bozja/ad01pari/chain/line";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, viewer.Actor.Position with { Y = player!.Position.Y },
                    chainPartner.Actor.Position with { Y = player.Position.Y }, false));
            }
            if (rule.Component == "FellSpark")
            {
                var sparkIdx = 0;
                foreach (var (lineFrom, lineTo, danger) in encounter.Ad01PariSparkLines())
                {
                    var key = $"bozja/ad01pari/spark/line/{sparkIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, !danger));
                }
            }
            if (rule.Component is "CurseOfCompanionshipSolitude" or "FireOfVictory" or "FireWell")
            {
                var outlineIdx = 0;
                foreach (var (center, radius, safe) in encounter.Ad01PariStackSpreadOutlines(viewer))
                    f.Preview($"bozja/ad01pari/ss/{rule.Component}/{outlineIdx++}",
                        new CircleGeometry(center with { Y = player!.Position.Y }, radius), safe: safe, outline: true);
            }
        }
        if (encounter.IsNophica && rule.Component == "FloralHaze")
        {
            var movementIndex = 0;
            foreach (var movement in encounter.NophicaMovements(viewer))
            {
                var key = $"bozja/nophica/march/{movementIndex++}";
                if (NophicaFloralHaze.Project(movement, encounter.Center, encounter.SampleRadius) is { } marker)
                    f.ProjectedActor(key + "/actor", marker);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsFatherFirst && rule.Component == "BrawlEnder")
            foreach (var movement in encounter.FatherMovements(viewer).Where(m => m.From != m.To))
            {
                const string key = "bozja/father/brawl";
                if (encounter.FatherBrawlMarker(movement, viewer.Actor.Rotation) is { } marker)
                    f.ProjectedActor(key + "/actor", marker, danger: true);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        if (ReferenceEquals(rule, encounter.ActiveRules.FirstOrDefault()))
            foreach (var (slot, target, dangerPriority) in encounter.ThaliakPriorityPlayers(viewer))
                f.Preview($"bozja/thaliak/priority/{slot}", new CircleGeometry(
                    encounter.ThaliakMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: dangerPriority ? new(1, 0, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        if (encounter.IsThaliak && rule.Component == "RheognosisKnockback")
            foreach (var movement in encounter.ThaliakMovements(viewer))
            {
                const string key = "bozja/thaliak/knockback";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        if (encounter.IsMenphina && rule.Component == "CeremonialPillar")
            foreach (var enemy in encounter.MenphinaDrawEnemies().Where(e => !ReferenceEquals(e, encounter.Primary)))
                f.Preview($"bozja/menphina/enemy/{enemy.Actor.Id}", new CircleGeometry(
                    encounter.MenphinaMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new Vector4(1, 0, 0, 1));
        if (ReferenceEquals(rule, encounter.ActiveRules.FirstOrDefault()))
            foreach (var (slot, target, dangerPriority) in encounter.HalonePriorityPlayers(viewer))
                f.Preview($"bozja/halone/priority/{slot}", new CircleGeometry(
                    encounter.HaloneMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: dangerPriority ? new(1, 0, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var enemy in encounter.HaloneDrawAdds(rule))
            f.Preview($"bozja/halone/enemy/{enemy.Actor.Id}", new CircleGeometry(
                encounter.HaloneMarkerPoint(enemy.Actor.Position) with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
        foreach (var (slot, point, danger) in encounter.DestroyerPriorityPlayers(viewer, rule))
            f.Preview($"bozja/destroyer/priority/{slot}", new CircleGeometry(
                point with { Y = player!.Position.Y }, .5f),
                color: danger ? new Vector4(1, 0, 0, 1) : new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1));
        if (encounter.IsRhalgrDestroyer && rule.Component == "RhalgrBeaconKnockback")
            foreach (var movement in encounter.DestroyerMovements(viewer))
            {
                const string key = "bozja/destroyer/knockback";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        if (ReferenceEquals(rule, encounter.ActiveRules.FirstOrDefault()))
            foreach (var (slot, target, dangerPriority) in encounter.MenphinaPriorityPlayers(viewer))
                f.Preview($"bozja/menphina/priority/{slot}", new CircleGeometry(
                    encounter.MenphinaMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: dangerPriority ? new(1, 0, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, point) in encounter.AzeymaInterestingPlayers(viewer, rule))
            f.Preview($"bozja/azeyma/interesting/{slot}", new CircleGeometry(
                point with { Y = player!.Position.Y }, .5f),
                color: new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, point, danger) in encounter.NaldthalPriorityPlayers(viewer, rule))
            f.Preview($"bozja/naldthal/priority/{slot}", new CircleGeometry(
                point with { Y = player!.Position.Y }, .5f),
                color: danger ? new Vector4(1, 0, 0, 1) : new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1));
        if (encounter.IsNaldthal && rule.Component == "FortuneFluxKnockback")
        {
            var index = 0;
            foreach (var movement in encounter.NaldthalMovements(viewer))
            {
                var key = $"bozja/naldthal/knockback/{index++}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsByregot && rule.Component == "HammersSpire" && encounter.ByregotSpire?.Safespot is { } byregotSpot)
            f.Preview("bozja/byregot/spire/safe", new RectangleTemplate(10, 10).Resolve(
                byregotSpot with { Y = player!.Position.Y }, 0, null), safe: true, outline: true,
                color: new Vector4(0, 1, 0, 1), strokeThickness: 2);
        if (encounter.IsByregot && rule.Component == "ByregotWard")
            foreach (var (slot, target) in encounter.ByregotInterestingPlayers(viewer))
                f.Preview($"bozja/byregot/interesting/{slot}", new CircleGeometry(
                    encounter.ByregotMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1));
        if (encounter.IsFalseIdol && rule.Component == "LighterNoteBait")
        {
            var index = 0;
            foreach (var point in encounter.FalseLighter.BaitOutlines(encounter.Center, encounter.SampleRadius))
                f.Preview($"bozja/falseidol/lighter/{index++}", new CircleGeometry(point with { Y = player!.Position.Y }, 6), outline: true);
        }
        if (encounter.IsFalseIdol && rule.Component == "ShockwaveKB")
            foreach (var movement in encounter.FalseIdolMovements(viewer))
            {
                const string key = "bozja/falseidol/knockback";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
    }
    private void DrawRulesFromFalseIdol(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var cll3Drawing = f.Cll3Drawing;
        var viewer = f.Viewer!;
        if (encounter.IsFalseIdol && rule.Component == "Distortion" && encounter.FalseDistortion.Eyes.FirstOrDefault() is { } falseEye)
        {
            var danger = FalseIdolDistortion.Danger(falseEye, player!);
            var point = falseEye.Position with { Y = player!.Position.Y };
            f.Preview($"bozja/falseidol/eye/{falseEye.Generation}", eyeSymbol.Resolve(point, 0, null), !danger,
                color: danger ? new(1, .15f, .15f, 1) : new(.2f, 1, .2f, 1));
            f.Preview($"bozja/falseidol/pupil/{falseEye.Generation}", new CircleGeometry(point, .28f), !danger, color: Vector4.One);
            var points = BozjaEncounter.FalseIdolEyeArc(falseEye, player);
            for (var i = 1; i < points.Length; ++i)
            {
                var key = $"bozja/falseidol/eye/{falseEye.Generation}/arc/{i}";
                var from = points[i - 1]; var to = points[i];
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, from, to, false));
            }
        }
        if (rule.Kind == BozjaRuleKind.KnaveLunge)
            foreach (var movement in encounter.KnaveMovements(viewer))
            {
                const string key = "bozja/knave/knockback";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        if (rule.Kind == BozjaRuleKind.CompoundKnockback)
        {
            var index = 0;
            foreach (var movement in encounter.CompoundMovements(viewer, rule))
            {
                var key = $"bozja/compound/knockback/{rule.Component}/{index++}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        }
        if ((encounter.IsRokkonYozakura || encounter.IsAllianceNox || encounter.IsEngels) && rule.Kind == BozjaRuleKind.ArtChase)
            foreach (var chaser in encounter.ArtChasers)
            {
                var key = $"bozja/art/chase/{chaser.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, chaser.Previous with { Y = player!.Position.Y },
                    chaser.Target.Actor.Position with { Y = player.Position.Y }, false));
            }
        if (rule.Kind == BozjaRuleKind.AllianceKnockback)
            foreach (var movement in encounter.AllianceSimpleMovements(viewer, rule))
            {
                if (movement.From == movement.To) continue;
                var key = $"bozja/alliance/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.AlliancePull)
            foreach (var movement in encounter.AlliancePullMovements(viewer))
            {
                var key = $"bozja/alliance/pull/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.CircleBait)
            foreach (var (cast, outline) in encounter.CircleBaitViews(viewer, rule).Where(v => v.Outline))
                f.Preview($"bozja/virtue/wind/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, 0, null), outline: true, strokeThickness: encounter.IsHalone || encounter.IsNophica ? 1 : null);
        if (encounter.IsZeless && rule.Component == "FiresteelFracture")
            foreach (var (cast, outline) in encounter.ZelessBaitViews(viewer).Where(v => v.Outline))
                f.Preview($"bozja/virtue/zeless/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true, strokeThickness: encounter.IsHalone || encounter.IsNophica ? 1 : null);
        if (encounter.IsNaldthal)
            foreach (var (cast, outline, safe, _) in encounter.NaldthalBaitViews(viewer, rule).Where(v => v.Outline))
                f.Preview($"bozja/naldthal/bait/{rule.Component}/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    safe: safe, outline: true, strokeThickness: 1);
        if (encounter.IsSuperiorFlight && rule.Component == "IncendiaryBombingBait")
            foreach (var bait in encounter.SuperiorBait.Active().Where(b => b.Target!.Actor.Id == viewer.Actor.Id))
                f.Preview($"bozja/superior/bait/{bait.Generation}/outline",
                    bait.Shape.Resolve(bait.Target!.Actor.Position with { Y = player!.Position.Y }, 0, null), outline: true);
        if (rule.Kind == BozjaRuleKind.Cll3Water && cll3Drawing)
            foreach (var movement in encounter.Cll3WaterMovements(viewer, rule))
            {
                var key = $"bozja/cll3/water/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.Cll4Wind)
            foreach (var movement in encounter.Cll4Movements(viewer))
            {
                var key = $"bozja/cll4/wind/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind is BozjaRuleKind.GauntletTurbine or BozjaRuleKind.GauntletWind)
            foreach (var movement in encounter.GauntletMovements(viewer, rule))
            {
                var key = $"bozja/gauntlet/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.BurnEscort)
            foreach (var (cast, outline) in encounter.BurnTrackingViews(viewer).Where(v => v.Outline))
                f.Preview($"bozja/burn/tracking/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
        if (encounter.IsCrescentWeb && rule.Component == "ArachnidWeb")
        {
            var lineIndex = 0;
            foreach (var line in encounter.CrescentWebLines())
            {
                var key = $"bozja/crescent/web/line/{lineIndex++}";
                var start = line.From with { Y = player!.Position.Y };
                var end = line.To with { Y = player.Position.Y };
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, start, end, false));
            }
        }
        if (rule.Kind == BozjaRuleKind.GuardParry || encounter.IsCrescentCursed && rule.Component == "MagicBarrierDirectionalParry")
            foreach (var arc in encounter.IsCrescentCursed ? encounter.CrescentCursedArcs() : encounter.IsQuestBossWave2B ? encounter.QuestBossWave2BArcs() : encounter.GuardArcs())
                for (var i = 1; i < arc.Points.Length; ++i)
                {
                    var key = $"bozja/{arc.Key}/{i}";
                    var start = arc.Points[i - 1] with { Y = player!.Position.Y };
                    var end = arc.Points[i] with { Y = player.Position.Y };
                    wanted.Add(key);
                    order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, start, end, false));
                }
        if (encounter.IsMerchantSword)
            foreach (var (cast, outline) in encounter.SwordBaitViews(viewer, rule).Where(v => v.Outline))
                f.Preview($"bozja/sword/{rule.Component}/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
        if (encounter.IsAd01Sword)
        {
            foreach (var (cast, outline) in encounter.Ad01SwordBaitViews(viewer, rule).Where(v => v.Outline))
                f.Preview($"bozja/ad01sword/{rule.Component}/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
            if (rule.Component == "SilentEight" && encounter.Ad01SwordSilentActive)
            {
                Vector3[] corners =
                [
                    encounter.Center - new Vector3(-18f, 0f, -18f),
                    encounter.Center - new Vector3(-18f, 0f, 18f),
                    encounter.Center - new Vector3(18f, 0f, -18f),
                    encounter.Center - new Vector3(18f, 0f, 18f),
                ];
                for (var ci = 0; ci < corners.Length; ++ci)
                    f.Preview($"bozja/ad01sword/silent/corner/{ci}",
                        new CircleGeometry(corners[ci] with { Y = player!.Position.Y }, 2f), outline: true);
            }
            if (rule.Component == "MaleficPortent")
            {
                var pIdx = 0;
                foreach (var (lineFrom, lineTo, safe) in encounter.Ad01SwordPortentLines(viewer))
                {
                    var key = $"bozja/ad01sword/portent/line/{pIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
                }
                var oIdx = 0;
                foreach (var (center, radius, safe) in encounter.Ad01SwordPortentOutlines(viewer))
                    f.Preview($"bozja/ad01sword/portent/outline/{oIdx++}",
                        new CircleGeometry(center with { Y = player!.Position.Y }, radius), safe: safe, outline: true);
            }
            if (rule.Component == "ChainTether")
            {
                var cIdx = 0;
                foreach (var (lineFrom, lineTo, safe) in encounter.Ad01SwordChainLines(viewer))
                {
                    var key = $"bozja/ad01sword/chain/line/{cIdx++}";
                    wanted.Add(key); order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, lineFrom with { Y = player!.Position.Y }, lineTo with { Y = player.Position.Y }, safe));
                }
            }
            if (rule.Component == "NearFarFromHeaven")
            {
                var nIdx = 0;
                foreach (var (center, radius, safe) in encounter.Ad01SwordNearFarOutlines(viewer))
                    f.Preview($"bozja/ad01sword/nearfar/{nIdx++}",
                        new CircleGeometry(center with { Y = player!.Position.Y }, radius), safe: safe, outline: true);
            }
        }
        if (encounter.IsMerchantPuppet && rule.Component == "MagneticRock")
            foreach (var (cast, outline) in encounter.MerchantMagneticViews(viewer).Where(v => v.Outline))
                f.Preview($"bozja/merchant/objects/bait/{cast.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, 0, null), outline: true);
        if (encounter.IsMerchantPuppet && rule.Component == "MagneticRock")
            foreach (var (slot, actor) in encounter.MerchantObjectPriorityPlayers())
                f.Preview($"bozja/merchant/objects/priority/{slot}", new CircleGeometry(
                    encounter.QuestControlMarkerPoint(actor.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new(192f / 255, 192f / 255, 192f / 255, 1));
        if (encounter.IsMerchantObjects && rule.Component is "RockHints" or "GemHints")
        {
            foreach (var rock in encounter.MerchantObjects)
                f.Preview($"bozja/merchant/objects/rock/{rock.BirthOrder}", new CircleGeometry(
                    encounter.QuestControlMarkerPoint(rock.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    color: new(1, 128f / 255, 0, 1));
            if (!encounter.IsMerchantPuppet || ReferenceEquals(viewer, encounter.MerchantMagneticTarget))
                foreach (var rock in encounter.MerchantObjects)
                    f.Preview($"bozja/merchant/objects/safe/{rock.BirthOrder}",
                        new CircleGeometry(rock.Actor.Position with { Y = player!.Position.Y }, 4), safe: true, outline: true);
        }
        if (rule.Kind == BozjaRuleKind.SeekerIconBait)
            foreach (var bait in encounter.SeekerBaits.Where(b => b.Rule == rule && !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.HornView(bait);
                f.Preview($"bozja/seeker/bait/{bait.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true, strokeThickness: encounter.IsNophica || encounter.IsMenphina || encounter.IsThaliak ? 1 : null);
            }
        if (encounter.IsSilkie && rule.Component is "DustBluster" or "WashOut")
            foreach (var (origin, destination) in encounter.SilkieMovements(viewer, rule))
            {
                var key = $"bozja/silkie/knockback/{order.Count}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, origin with { Y = player!.Position.Y }, destination with { Y = player!.Position.Y }, false));
                if (encounter.ForkedNormalAevisProjectedMarker(origin, destination, encounter.SampleRadius) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(destination, 0)), danger: true);
            }
    }
    private void DrawRulesFromZeless(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        if (encounter.IsZeless && rule.Component is "InfernGale" or "InfernWellPull")
            foreach (var (origin, destination) in encounter.ZelessMovements(viewer, rule))
            {
                var key = $"bozja/zeless/knockback/{order.Count}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, origin with { Y = player!.Position.Y }, destination with { Y = player!.Position.Y }, false));
                if (encounter.ZelessProjectedMarker(origin, destination) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(destination, 0)), danger: true);
            }
        if (encounter.IsGeryon && rule.Component is "Intake" or "Shockwave" or "RunawayRunoff")
            foreach (var (origin, destination) in encounter.GeryonMovements(viewer, rule))
            {
                var key = $"bozja/geryon/knockback/{order.Count}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, origin with { Y = player!.Position.Y }, destination with { Y = player!.Position.Y }, false));
                if (encounter.ForkedNormalAevisProjectedMarker(origin, destination, encounter.SampleRadius) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(destination, 0)), danger: true);
            }
        if (encounter.IsRokkonMoko && rule.Component == "YamaKagura")
            foreach (var (origin, destination) in encounter.MokoMovements(viewer))
            {
                var key = $"bozja/moko/knockback/{order.Count}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, origin with { Y = player!.Position.Y }, destination with { Y = player!.Position.Y }, false));
                if (encounter.ForkedNormalAevisProjectedMarker(origin, destination, encounter.SampleRadius) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(destination, 0)), danger: true);
            }
        if (encounter.IsRokkonYozakura && rule.Component == "DriftingPetals")
            foreach (var (origin, destination) in encounter.YozakuraMovements(viewer))
            {
                var key = $"bozja/yozakura/knockback/{order.Count}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, origin with { Y = player!.Position.Y }, destination with { Y = player!.Position.Y }, false));
                if (encounter.ForkedNormalAevisProjectedMarker(origin, destination, encounter.SampleRadius) is { } marker)
                    f.ProjectedActor(key + "/actor", (marker, viewer.Actor.Rotation, encounter.Arena.Contains(destination, 0)), danger: true);
            }
        if (encounter.IsEnenra && rule.Component == "PipeCleaner")
            foreach (var bait in encounter.SeekerBaits.Where(b => b.Rule == rule && !b.Source.Actor.Dead))
            {
                var key = $"bozja/enenra/tether/{bait.Generation}";
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, bait.Source.Actor.Position, bait.Target.Actor.Position, false));
            }
        if (rule.Kind == BozjaRuleKind.SaunionBait)
            foreach (var cast in encounter.Casts.Where(c => c.Rule == rule && !c.Source.Actor.Dead && c.Target!.Actor.Id == viewer.Actor.Id))
            {
                var view = BozjaEncounter.SaunionBaitView(cast);
                f.Preview($"bozja/saunion/bait/{cast.Generation}/outline",
                    view.Shape.Resolve(view.Origin with { Y = player!.Position.Y }, 0, null), outline: true);
            }
        if (rule.Kind == BozjaRuleKind.DiabloOrbs)
            foreach (var orb in encounter.DiabloOrbs)
                f.Preview($"bozja/diablo/orb/{orb.BirthOrder}", new CircleGeometry(orb.Actor.Position with { Y = player!.Position.Y }, 1.5f), safe: true, outline: true);
        if (rule.Kind == BozjaRuleKind.DiabloKnockback)
            foreach (var movement in encounter.DiabloMovements(viewer).Where(m => m.From != m.To))
            {
                var key = $"bozja/diablo/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.SaunionKnockback)
            foreach (var movement in encounter.SaunionMovements(viewer).Where(m => m.From != m.To))
            {
                var key = $"bozja/saunion/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (encounter.IsMagitekVanguard && rule.Component == "MagitekTurret"
            && encounter.VanguardMines.FirstOrDefault(m => ReferenceEquals(m.Target, viewer)) is { } vanguardMine)
        {
            const string key = "bozja/vanguard/mine/line";
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, vanguardMine.Source.Actor.Position with { Y = player!.Position.Y },
                viewer.Actor.Position with { Y = player!.Position.Y }, false));
        }
        if (encounter.IsPhronesis && rule.Component == "LightningGlobe")
            for (var i = 0; i < encounter.PhronesisBalls.Count; ++i)
            {
                var ball = encounter.PhronesisBalls[i];
                var key = $"bozja/phronesis/ball/{i}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, viewer.Actor.Position with { Y = player!.Position.Y },
                    ball.Actor.Position with { Y = player!.Position.Y }, false));
            }
        if (rule.Kind == BozjaRuleKind.SeekerChains && encounter.SeekerPartner(viewer) is { } partner)
        {
            var key = "bozja/seeker/chain";
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, viewer.Actor.Position with { Y = player!.Position.Y },
                partner.Actor.Position with { Y = player!.Position.Y }, false));
        }
        if (rule.Kind is BozjaRuleKind.CrystalSpread or BozjaRuleKind.Spread or BozjaRuleKind.RaidenSpread or BozjaRuleKind.DahuSpit)
        {
            foreach (var spread in encounter.Spreads(rule))
                f.Preview($"bozja/spread/{spread.Generation}/outline", spread.Shape.Resolve(
                    DungeonEncounter.QuantizedDungeonPosition(spread.Target!.Actor.Position)
                        with { Y = player!.Position.Y }, 0, null), outline: true);
            if (encounter.IsCrystalSpreadTarget(viewer))
                foreach (var crystal in encounter.Crystals)
                    f.Preview($"bozja/crystal/{crystal.BirthOrder}/hitbox",
                        new CircleGeometry(crystal.Actor.Position with { Y = player!.Position.Y },
                            crystal.Actor.HitboxRadius), outline: true);
        }
        if (rule.Kind == BozjaRuleKind.Hailfire)
            foreach (var bait in encounter.Hailfires.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.HornView(bait);
                f.Preview($"bozja/hailfire/{bait.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
            }
        if (rule.Component == "GraspingRancor" && encounter.Hand(viewer) is { } hand)
        {
            var key = $"bozja/hand/{hand.Actor.Id}";
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, hand.Actor.Position with { Y = player?.Position.Y ?? 0 },
                viewer.Actor.Position with { Y = player?.Position.Y ?? 0 }, hand.Tether?.Id == 2));
        }
        if (rule.Kind is BozjaRuleKind.Stack or BozjaRuleKind.BombStack)
            foreach (var stack in encounter.Stacks(rule))
                f.Preview($"bozja/stack/{stack.Generation}", stack.Shape.Resolve(
                    BozjaEncounter.StackCenter(stack) with { Y = player?.Position.Y ?? 0 }, 0, null),
                    encounter.StackSafe(stack, viewer), true);
        if (rule.Kind == BozjaRuleKind.Wind)
            foreach (var movement in encounter.WindMovements(viewer))
            {
                var key = $"bozja/wind/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (encounter.IsCrescentTiny && rule.Component == "Comet")
            foreach (var comet in encounter.CrescentTinyComets.Focus)
            {
                f.Preview("bozja/tiny/comet/safe/" + comet.Actor.Id, new CircleGeometry(comet.Actor.Position with { Y = player!.Position.Y }, 2), safe: true, outline: true, strokeThickness: 2);
                f.Preview("bozja/tiny/comet/blast/" + comet.Actor.Id, new CircleGeometry(comet.Actor.Position with { Y = player!.Position.Y }, 60), color: new(1, 0, 0, 1), outline: true, strokeThickness: 1);
            }
        if (encounter.IsForkedNormalSword && rule.Component == "Swordspear")
        {
            if (encounter.ForkedSwordGuide is { } guide)
                f.Preview("bozja/forkedsword/guide", new FanTemplate(6, 30 * (MathF.PI / 180))
                    .Resolve(guide.Center with { Y = player!.Position.Y }, guide.Rotation, null), safe: true, outline: true);
            var swordMovementIndex = 0;
            foreach (var movement in encounter.ForkedSwordMovements(viewer))
            {
                var key = $"bozja/forkedsword/movement/{swordMovementIndex++}";
                if (encounter.ForkedSwordProjectedMarker(movement.From, movement.To) is { } marker)
                    f.Preview(key + "/landing", new CircleGeometry(marker with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                    movement.To with { Y = player.Position.Y }, false));
            }
        }
        var forkedNormalMovementIndex = 0;
        foreach (var movement in encounter.ForkedNormalAevisMovements(viewer, rule))
        {
            var key = $"bozja/forkednormal/aevis/{rule.Component}/movement/{forkedNormalMovementIndex++}";
            if (encounter.ForkedNormalAevisProjectedMarker(movement.From, movement.To) is { } marker)
                f.Preview(key + "/landing", new CircleGeometry(marker with { Y = player!.Position.Y }, .5f), color: new(1, 0, 0, 1));
            wanted.Add(key); order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
        }
        if (encounter.IsForkedNormalAevis && encounter.Active && rule.Component == "StormsBreathKnockback"
            && encounter.HasForkedNormalStorm)
            f.Preview("bozja/forkednormal/aevis/storm-safe", new CircleGeometry(encounter.Center with { Y = player!.Position.Y }, 5), safe: true);
        if (encounter.IsForkedNormalIndex)
        {
            var idxMove = 0;
            foreach (var movement in encounter.ForkedNormalIndexMovements(viewer, rule))
            {
                var key = $"bozja/ftmn4/{rule.Component}/movement/{idxMove++}";
                f.Preview(key + "/landing", new CircleGeometry(movement.To with { Y = player!.Position.Y }, .5f),
                    color: encounter.Arena.Contains(movement.To, 0) ? null : new(1, 0, 0, 1));
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsEndwalkerMsqSolo)
        {
            var ewMove = 0;
            foreach (var movement in encounter.EndwalkerMsqForegroundMovements(viewer, rule))
            {
                var key = $"bozja/ewmsq/{rule.Component}/movement/{ewMove++}";
                f.Preview(key + "/landing", new CircleGeometry(movement.To with { Y = player!.Position.Y }, .5f),
                    color: movement.Unsafe ? new(1, 0, 0, 1) : null);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        if (encounter.IsQuestBossWave2A)
        {
            var w2aMove = 0;
            foreach (var movement in encounter.QuestBossWave2AMovements(viewer, rule))
            {
                var key = $"bozja/w2a/{rule.Component}/movement/{w2aMove++}";
                f.Preview(key + "/landing", new CircleGeometry(movement.To with { Y = player!.Position.Y }, .5f),
                    color: movement.Unsafe ? new(1, 0, 0, 1) : null);
                wanted.Add(key); order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y }, movement.To with { Y = player.Position.Y }, false));
            }
        }
        var crescentMovementIndex = 0;
        foreach (var movement in encounter.CrescentDisplacementDrawing(viewer, rule))
        {
            var key = $"bozja/crescent/displacement/{rule.Component}/movement/{crescentMovementIndex++}";
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                movement.To with { Y = player.Position.Y }, rule.Component == "CircularKnockback"));
        }
        foreach (var spot in encounter.CrescentProjectionSafespots(rule))
            f.Preview("bozja/crescent/safespot/" + rule.Component,
                new CircleGeometry(spot.Origin with { Y = player!.Position.Y }, spot.Radius),
                safe: true, outline: true, strokeThickness: 2);
        foreach (var movement in encounter.CrescentProjectionMovements(viewer, rule))
        {
            var key = "bozja/crescent/movement/" + rule.Component;
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, movement.From with { Y = player!.Position.Y },
                movement.To with { Y = player.Position.Y }, rule.Component == "KnuckleCrusher"));
        }
        if (rule.Kind == BozjaRuleKind.BracingWind)
            foreach (var movement in encounter.BracingMovements(viewer))
            {
                var key = $"bozja/bracing/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
    }
    private void DrawRulesFromTturuhhetso(RenderFrame f, BozjaRule rule)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var towerViews = f.TowerViews;
        var mineViews = f.MineViews;
        var viewer = f.Viewer!;
        if (rule.Kind is BozjaRuleKind.GallowsMarch or BozjaRuleKind.RobotMarch)
        {
            var index = 0;
            foreach (var movement in rule.Kind == BozjaRuleKind.GallowsMarch
                ? encounter.GraveMovements(viewer) : encounter.RobotMovements(viewer))
            {
                var key = $"bozja/{(rule.Kind == BozjaRuleKind.GallowsMarch ? "grave" : "robots")}/march/{index++}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        }
        if (rule.Kind == BozjaRuleKind.CuchMarch)
        {
            var index = 0;
            foreach (var movement in encounter.CuchMovements(viewer))
            {
                var key = $"bozja/cuch/march/{index++}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        }
        if (rule.Kind == BozjaRuleKind.PhantomKnockback)
            foreach (var movement in encounter.PhantomMovements(viewer))
            {
                var key = $"bozja/phantom/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.QueenKnockback)
            foreach (var movement in encounter.QueenMovements(viewer))
            {
                var key = $"bozja/queen/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind is BozjaRuleKind.DahuKnockback or BozjaRuleKind.DahuSavageKnockback)
            foreach (var movement in encounter.DahuMovements(viewer))
            {
                var key = $"bozja/dahu/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind is BozjaRuleKind.ForwardKnockback or BozjaRuleKind.SideKnockback)
            foreach (var movement in encounter.CavalryMovements(viewer, rule))
            {
                var key = $"bozja/knockback/{movement.Cast.Generation}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
            }
        if (rule.Kind == BozjaRuleKind.ChargeTether)
        {
            foreach (var bait in encounter.SteelBaits.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.SteelView(bait);
                if (cast.Drawable) f.Preview($"bozja/steel/{bait.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
            }
            var activeOwn = encounter.SteelBaits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer));
            var bad = encounter.SteelTethers.Contains((viewer, encounter.SteelBadTether));
            var good = encounter.SteelTethers.Contains((viewer, encounter.SteelGoodTether));
            if (activeOwn && (bad || good))
                foreach (var bait in encounter.SteelBaits.Where(b => ReferenceEquals(b.Target, viewer)))
                {
                    var key = $"bozja/steel/{bait.Generation}/tether";
                    wanted.Add(key);
                    order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, bait.Source.Actor.Position with { Y = player!.Position.Y },
                        viewer.Actor.Position with { Y = player.Position.Y }, !bad && good));
                }
        }
        if (encounter.IsTturuhhetso && rule.Component == "CandescentRayTB"
            && encounter.TturuhhetsoTankbuster is { Target: not null } tb)
        {
            var cast = BozjaEncounter.SeekerLineView(tb);
            f.Preview("bozja/dt/tb/outline",
                cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                safe: !ReferenceEquals(tb.Target, viewer), outline: true);
        }
        if (encounter.IsCrescentAppalling && rule.Component == "ChainSafeGuide")
            foreach (var guide in encounter.CrescentAppallingGuides())
                f.Preview("bozja/crescent/chain/" + guide.Key,
                    new CircleGeometry(guide.Point with { Y = player!.Position.Y }, guide.Radius),
                    safe: true, outline: true);
        if (encounter.IsTturuhhetso && rule.Component == "OrbCollecting")
            foreach (var orb in encounter.TturuhhetsoOrbs)
                f.Preview($"bozja/dt/orb/{orb.BirthOrder}", new CircleGeometry(
                    orb.Actor.Position with { Y = player!.Position.Y }, 1), safe: true, outline: true);
        if (rule.Kind == BozjaRuleKind.Tower)
            foreach (var tower in towerViews.Where(t => !(encounter.IsAndromalius || encounter.IsFatherFirst || encounter.IsHalone || encounter.IsVirtue || encounter.IsAllianceNox || encounter.IsCompound) || t.Cast.Rule == rule))
            {
                var shape = new CircleGeometry(tower.Cast.Origin with { Y = player?.Position.Y ?? 0 }, BozjaEncounter.TowerRadius(tower.Cast));
                if (tower.Outline) f.Preview($"bozja/tower/{tower.Cast.Generation}/outline", shape, tower.Safe, true,
            strokeThickness: encounter.IsAndromalius || encounter.IsFatherFirst || encounter.IsHalone || encounter.IsAllianceNox || encounter.IsHeavyFlight || encounter.IsCompound || encounter.IsCrescentCE ? 2 : null);
            }
        if (encounter.IsRokkonGorai && encounter.Active && rule.Component == "MalformedPrayer")
            foreach (var tower in encounter.GoraiTowerViews(viewer).Where(t => t.Outline))
                f.Preview($"bozja/gorai/tower/{tower.Tower.Generation}/outline",
                    new CircleGeometry(tower.Tower.Position with { Y = player!.Position.Y }, 4),
                    safe: tower.Safe, outline: true, strokeThickness: 2);
        if (encounter.IsMateus && encounter.Active && rule.Component == MateusTowers.COMPONENT)
            foreach (var tower in encounter.MateusTowerState.Views(viewer.Actor.Position, encounter.MateusParty().Select(p => p.Position).ToArray()).Where(t => t.Outline))
                f.Preview($"bozja/mateus/tower/{tower.Tower.Generation}/outline",
                    new CircleGeometry(tower.Tower.Position with { Y = player!.Position.Y }, tower.Tower.Radius),
                    safe: tower.Safe, outline: true, strokeThickness: 2);
        if (encounter.IsMateus && encounter.Active && rule.Component == "BlizzardSphere")
        {
            var index = 0;
            foreach (var line in encounter.MateusKite.Lines(viewer))
            {
                var key = $"bozja/mateus/sphere/line/{index++}";
                wanted.Add(key);
                order.Add(key);
                publish.Add(() => Draw.AddLinePreview(key, line.Source.Actor.Position with { Y = player!.Position.Y },
                    line.Target.Actor.Position with { Y = player.Position.Y }, false));
            }
            if (encounter.MateusKite.Highlight(viewer) is { Destroyed: false } sphere)
                f.Preview("bozja/mateus/sphere/source",
                    new CircleGeometry(encounter.RidoranaMarkerPoint(sphere.Actor.Position) with { Y = player!.Position.Y }, .5f),
                    outline: true, color: new(1, 128 / 255f, 0, 1), strokeThickness: 2);
        }
        if (encounter.VirtueTowerSource(viewer, rule) is { } virtueSource)
        {
            var key = $"bozja/virtue/tower/{rule.Component}/line";
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, virtueSource.Actor.Position, player!.Position, false));
            f.Preview($"bozja/virtue/tower/{rule.Component}/source",
                new CircleGeometry(virtueSource.Actor.Position with { Y = player!.Position.Y }, 2), outline: true);
        }
        if (rule.Kind == BozjaRuleKind.LightningRod)
            foreach (var mine in mineViews.Where(m => m.Outline))
                f.Preview($"bozja/mine/{mine.Mine.Generation}/outline",
                    new CircleGeometry(mine.Mine.Position with { Y = player?.Position.Y ?? 0 }, mine.Radius), mine.Safe, true);
        if (rule.Kind == BozjaRuleKind.Rush)
            foreach (var bait in encounter.Rushes.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.RushView(bait);
                if (cast.Drawable) f.Preview($"bozja/rush/{bait.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    outline: true, color: new(1, 0, 0, 1));
            }
        if (encounter.IsMateus && encounter.Active && rule.Component == "Snowpierce"
            && encounter.Rushes.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)))
            foreach (var froth in encounter.MateusEnemies(0x1FA3))
                f.Preview($"bozja/mateus/snowpierce/froth/{froth.Actor.Id}",
                    new CircleGeometry(froth.Actor.Position with { Y = player!.Position.Y }, froth.Actor.HitboxRadius), outline: true);
        if (encounter.IsDrs1 && rule.Component == "MercifulMoon" || encounter.IsAlthyk && rule.Component is "SpinnersWheelArcaneAttraction" or "SpinnersWheelAttractionReversed" || encounter.IsC03AaiLala && rule.Component is "AnalysisRadiance" or "TargetedLight" || encounter.IsDuel1Gabriel && rule.Component == "EnhancedMobilityWeakpoint" || encounter.IsP8S1Hephaistos && rule.Component is "Snake1" or "Snake2" || rule.Kind is BozjaRuleKind.Gaze or BozjaRuleKind.CastGaze or BozjaRuleKind.SeekerMoon or BozjaRuleKind.BurnWeakpoint or BozjaRuleKind.GauntletUnseen or BozjaRuleKind.OwainGaze)
            foreach (var eye in encounter.EyesFor(viewer).Where(e => !(encounter.IsAlthyk || encounter.IsC03AaiLala || encounter.IsP8S1Hephaistos || rule.Kind == BozjaRuleKind.CastGaze) || e.Rule == rule))
            {
                var danger = BozjaEncounter.EyeDanger(eye, player!);
                var eyePosition = eye.Position with { Y = player!.Position.Y };
                f.Preview($"bozja/eye/{eye.Generation}", eyeSymbol.Resolve(eyePosition, 0, null), !danger,
                    color: danger ? new(1, .15f, .15f, 1) : new(.2f, 1, .2f, 1));
                f.Preview($"bozja/pupil/{eye.Generation}", new CircleGeometry(eyePosition, .28f), !danger,
                    color: Vector4.One);
                if (BozjaEncounter.DistanceSquared(eye.Position, player!.Position) > eye.Range * eye.Range) continue;
                var points = BozjaEncounter.EyeArc(eye, player);
                for (var i = 1; i < points.Length; ++i)
                {
                    var key = $"bozja/eye/{eye.Generation}/arc/{i}";
                    var start = points[i - 1];
                    var end = points[i];
                    wanted.Add(key);
                    order.Add(key);
                    publish.Add(() => Draw.AddLinePreview(key, start, end, false));
                }
            }
        if (rule.Kind == BozjaRuleKind.Horn)
            foreach (var bait in encounter.Horns.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.HornView(bait);
                f.Preview($"bozja/horn/{bait.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                    outline: true, color: new(1, 0, 0, 1));
            }
        if (rule.Kind == BozjaRuleKind.DahuBait)
            foreach (var bait in encounter.DahuBaits.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.HornView(bait);
                f.Preview($"bozja/dahu/bait/{bait.Generation}/outline",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
            }
        if (rule.Kind == BozjaRuleKind.DahuBurn)
            foreach (var bait in encounter.DahuBurns.Where(b => !b.Source.Actor.Dead && b.Target!.Actor.Id == viewer.Actor.Id))
            {
                var cast = BozjaEncounter.DahuBurnView(bait);
                f.Preview($"bozja/dahu/burn/{bait.Generation}/outline", cast.Shape.Resolve(
                    cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), outline: true);
            }
        if (rule.Kind == BozjaRuleKind.Cleave)
            foreach (var cleave in encounter.IsMateus ? encounter.MateusCleaves(rule) : encounter.FireCleaves())
                f.Preview(encounter.IsMateus ? $"bozja/mateus/cleave/{rule.Component}/{cleave.Generation}/outline" : $"bozja/cleave/{cleave.Generation}/outline",
                    cleave.Shape.Resolve(DungeonEncounter.QuantizedDungeonPosition(cleave.Origin)
                        with { Y = player!.Position.Y }, cleave.Rotation, null), outline: true);
        if (rule.Kind == BozjaRuleKind.OwainCleave)
            foreach (var cleave in encounter.OwainCleaves())
                f.Preview($"bozja/owain/cleave/{cleave.Generation}/outline", cleave.Shape.Resolve(
                    cleave.Origin with { Y = player!.Position.Y }, cleave.Rotation, null), outline: true);
        if (rule.Kind == BozjaRuleKind.RaidenChains && encounter.RaidenPartner(viewer) is { } raidenPartner)
        {
            var key = $"bozja/raiden/chain/{viewer.Actor.Id}";
            wanted.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, player!.Position, raidenPartner.Actor.Position, false));
        }
        if (rule.Kind == BozjaRuleKind.OwainSpirit && encounter.OwainSpiritTargets.Contains(viewer)
            && encounter.OwainSpiritStack is { Target: { Actor.Dead: false } } spiritStack)
            f.Preview($"bozja/owain/spirit/{spiritStack.Generation}/outline", spiritStack.Shape.Resolve(
                BozjaEncounter.StackCenter(spiritStack) with { Y = player!.Position.Y }, 0, null),
                safe: encounter.OwainSpiritSafe(viewer), outline: true);
    }
}
