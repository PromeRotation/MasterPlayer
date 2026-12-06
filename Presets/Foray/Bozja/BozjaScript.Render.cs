using System.Numerics;
using ECommons.DalamudServices;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.MechanicHost;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Settings;
using MasterPlayer.Spatial;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using PromeRotation.LogSystem;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

// Render passes extracted from BozjaScript.Render: component backgrounds and per-player priority markers.
public abstract partial class BozjaScript
{
    private sealed class RenderFrame(ScriptDrawApi draw, ReplayActorState? player, BozjaActor? viewer,
        HashSet<string> wanted, List<string> order, List<Action> publish)
    {
        internal SafeZoneRuntime Runtime { get; set; } = null!;
        internal BozjaEncounter Encounter { get; set; } = null!;
        internal ReplayActorState? Player => player;
        internal BozjaActor? Viewer => viewer;
        internal bool Enabled { get; set; }
        internal bool Navigating { get; set; }
        internal HashSet<string> Wanted => wanted;
        internal List<string> Order => order;
        internal List<Action> Publish => publish;
        internal bool Cll3Drawing { get; set; }
        internal string[] GlobalHints { get; set; } = [];
        internal BozjaAoe[] Visible { get; set; } = [];
        internal BozjaTowerView[] TowerViews { get; set; } = [];
        internal BozjaMineView[] MineViews { get; set; } = [];

        internal void Preview(string key, IGeometryShape shape, bool safe = false, bool outline = false, Vector4? color = null, float? strokeThickness = null)
        {
            wanted.Add(key);
            order.Add(key);
            publish.Add(() => draw.AddAoePreview(key, shape, safe, outline, .5f, color: color, strokeThickness: strokeThickness));
        }

        internal void ProjectedActor(string key, (Vector3 Position, float Direction, bool Inside) marker, bool danger = false)
        {
            var (sin, cos) = Math.SinCos(marker.Direction);
            var direction = new Vector3((float)sin, 0, (float)cos);
            var right = new Vector3(direction.Z, 0, -direction.X);
            var point = marker.Position with { Y = player!.Position.Y };
            Preview(key, new WorldPolygonGeometry([
                point + .7f * direction,
                point - .35f * direction + .433f * right,
                point - .35f * direction - .433f * right]),
                outline: !marker.Inside, color: danger ? new(1, 0, 0, 1) : null);
        }
    }

    private void DrawComponentBackgrounds(RenderFrame f)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var visible = f.Visible;
        var towerViews = f.TowerViews;
        var mineViews = f.MineViews;
        var viewer = f.Viewer;
        foreach (var rule in encounter.ActiveRules)
        {
            if (encounter.IsCriterionAloaloFront && rule.Component == "Twister")
                foreach (var twister in encounter.CriterionTwisters)
                    f.Preview($"bozja/criterion/twister/{twister.BirthOrder}",
                        new CircleGeometry(twister.Actor.Position with { Y = player!.Position.Y }, 6));
            if (encounter.IsTturuhhetso && rule.Component == "CandescentRayTB"
                && encounter.TturuhhetsoTankbuster is { Target: not null } tb
                && viewer != null && !JobRoleHelper.IsTank(viewer.Actor.ClassJob))
            {
                var cast = BozjaEncounter.SeekerLineView(tb);
                f.Preview("bozja/dt/tb/background",
                    cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
            }
            if (encounter.IsSuperiorFlight && rule.Component == "ManeuverHighPoweredLaser" && viewer != null)
                foreach (var bait in encounter.SuperiorLines.Active())
                {
                    var cast = SuperiorFlightLines.View(bait);
                    f.Preview($"bozja/superior/line/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                        safe: encounter.SuperiorLines.SafeBackground(bait, viewer));
                }
            if (rule.Kind == BozjaRuleKind.GauntletDonut && viewer != null)
                foreach (var cast in encounter.GauntletDonuts)
                    f.Preview($"bozja/gauntlet/donut/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, 0, null));
            if (encounter.IsMerchantPuppet && viewer != null && rule.Component == "MagneticRock")
                foreach (var (cast, outline) in encounter.MerchantMagneticViews(viewer).Where(v => !v.Outline))
                    f.Preview($"bozja/merchant/objects/bait/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, 0, null));
            if (encounter.IsMerchantSword && viewer != null)
                foreach (var (cast, outline) in encounter.SwordBaitViews(viewer, rule).Where(v => !v.Outline))
                    f.Preview($"bozja/sword/{rule.Component}/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
            if (encounter.IsAd01Sword && viewer != null)
                foreach (var (cast, outline) in encounter.Ad01SwordBaitViews(viewer, rule).Where(v => !v.Outline))
                    f.Preview($"bozja/ad01sword/{rule.Component}/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
            if (rule.Kind == BozjaRuleKind.SeekerIconBait && viewer != null)
                foreach (var bait in encounter.SeekerBaits.Where(b => b.Rule == rule && !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.HornView(bait);
                    f.Preview($"bozja/seeker/bait/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
                }
            if (encounter.IsFafnir && rule.Component == "BalefulBreath" && viewer != null)
            {
                var balefulIdx = 0;
                foreach (var (cast, safe) in encounter.FafnirBalefulViews(viewer, rule))
                    f.Preview($"bozja/fafnir/baleful/{balefulIdx++}",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null), safe: safe);
            }
            if (rule.Kind == BozjaRuleKind.SeekerLine && viewer != null)
                foreach (var bait in encounter.SeekerLines.Where(b => !b.Source.Actor.Dead))
                {
                    var cast = BozjaEncounter.SeekerLineView(bait, true);
                    var own = encounter.SeekerLines.Any(b => !b.Source.Actor.Dead && b.Target!.Actor.Id == viewer.Actor.Id);
                    f.Preview($"bozja/seeker/stack/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                        safe: !own || bait.Target!.Actor.Id == viewer.Actor.Id);
                }
            if (rule.Kind == BozjaRuleKind.Time)
                for (var i = 0; i < encounter.TimeSafeSpots.Count; ++i)
                    f.Preview($"bozja/time/safe/{i}", BozjaEncounter.TimeEruptionShape.Resolve(
                        encounter.TimeSafeSpots[i] with { Y = player?.Position.Y ?? 0 }, 0, null), safe: true);
            if (rule.Kind == BozjaRuleKind.Hailfire && viewer != null)
                foreach (var bait in encounter.Hailfires.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.HornView(bait);
                    f.Preview($"bozja/hailfire/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
                }
            if (rule.Kind == BozjaRuleKind.ChargeTether && viewer != null)
                foreach (var bait in encounter.SteelBaits.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.SteelView(bait);
                    if (cast.Drawable) f.Preview($"bozja/steel/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
                }
            if (encounter.IsZeless && rule.Component == "FiresteelFracture" && viewer != null)
                foreach (var (cast, outline) in encounter.ZelessBaitViews(viewer).Where(v => !v.Outline))
                    f.Preview($"bozja/zeless/bait/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
            if (rule.Kind == BozjaRuleKind.CircleBait && viewer != null)
                foreach (var (cast, outline) in encounter.CircleBaitViews(viewer, rule).Where(v => !v.Outline))
                    f.Preview($"bozja/virtue/wind/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, 0, null));
            if (encounter.IsNaldthal && viewer != null)
                foreach (var (cast, outline, safe, safeColor) in encounter.NaldthalBaitViews(viewer, rule).Where(v => !v.Outline))
                {
                    // A zero source vector collapses the displayed rectangle
                    // to one point. Keep its raw AI predicate and damage;
                    // there is no filled contour to submit to the renderer.
                    if (cast.Shape is NaldthalChargeTemplate { Line.Direction.X: 0, Line.Direction.Z: 0 }) continue;
                    f.Preview($"bozja/naldthal/bait/{rule.Component}/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null),
                        safe: safe || safeColor);
                }
            if (encounter.IsSoroban && rule.Component == "ShieldHint" && encounter.SorobanShield is { } sorobanShield)
                f.Preview("bozja/control/soroban/shield", new CircleGeometry(sorobanShield.Actor.Position with { Y = player!.Position.Y }, 7), safe: true);
            if (encounter.IsSoroban && rule.Component == "ExplosiveTataru" && encounter.SorobanTataru is { } tataru)
                f.Preview("bozja/control/soroban/tataru", new CircleGeometry(tataru.Actor.Position with { Y = player!.Position.Y }, 6),
                    outline: true, color: new(1, 0, 0, 1));
            var crescentBackgroundIndex = 0;
            if (encounter.IsC01Ass && viewer != null)
            {
                var c01BgIdx = 0;
                foreach (var (sOrigin, sRot, sLen) in encounter.SilkieChargeSafeRects(rule))
                {
                    var (s, c) = ((float, float))Math.SinCos(sRot);
                    f.Preview($"bozja/c01ass/silkie/charge/{c01BgIdx++}",
                        new RectangleGeometry(new Vector3(sOrigin.X + sLen * 0.5f * s, player!.Position.Y, sOrigin.Z + sLen * 0.5f * c), sRot, 10f, sLen),
                        safe: true);
                }
                foreach (var (tShape, tOrigin, tRot) in encounter.SilkiePuffTetherBackground(viewer, rule))
                    f.Preview($"bozja/c01ass/silkie/tetherbg/{c01BgIdx++}",
                        tShape.Resolve(tOrigin with { Y = player!.Position.Y }, tRot, null));
                foreach (var (gShape, gOrigin, gRot, gSafe) in encounter.GladiatorCustomBackground(viewer, rule))
                    f.Preview($"bozja/c01ass/gladiator/bg/{c01BgIdx++}",
                        gShape.Resolve(gOrigin with { Y = player!.Position.Y }, gRot, null), safe: gSafe);
                foreach (var (sShape, sOrigin, sRot, sSafe) in encounter.ShadowcasterCustomBackground(viewer, rule))
                    f.Preview($"bozja/c01ass/shadow/bg/{c01BgIdx++}",
                        sShape.Resolve(sOrigin with { Y = player!.Position.Y }, sRot, null), safe: sSafe);
            }
            if (encounter.IsC02Amr && viewer != null)
            {
                var c02BgIdx = 0;
                foreach (var (gShape, gOrigin, gRot, gSafe) in encounter.C022GoraiCustomBackground(viewer, rule))
                    f.Preview($"bozja/c02amr/gorai/bg/{c02BgIdx++}",
                        gShape.Resolve(gOrigin with { Y = player!.Position.Y }, gRot, null), safe: gSafe);
            }
            if (encounter.IsC03Aai && viewer != null)
            {
                var c03BgIdx = 0;
                foreach (var (sOrigin, sWidth) in encounter.C031KetudukeFlukeSafeZones(viewer, rule))
                    f.Preview($"bozja/c03aai/ketuduke/safe/{c03BgIdx++}",
                        new RectangleGeometry(sOrigin with { Y = player!.Position.Y }, 0f, sWidth, sWidth), safe: true);
                if (encounter.C032LalaArcanePointSafeSpot(viewer, rule) is { } apSpot)
                    f.Preview($"bozja/c03aai/lala/safe/{c03BgIdx++}",
                        new RectangleGeometry(apSpot with { Y = player!.Position.Y }, 0f, 8f, 8f), safe: true);
                foreach (var (dShape, dOrigin, dRot, dSafe) in encounter.C033StaticeDartboardBackground(viewer, rule))
                    f.Preview($"bozja/c03aai/statice/dart/{c03BgIdx++}",
                        dShape.Resolve(dOrigin with { Y = player!.Position.Y }, dRot, null), safe: dSafe);
            }
            foreach (var background in encounter.CrescentDisplacementBackground(rule))
                f.Preview($"bozja/crescent/displacement/{rule.Component}/background/{crescentBackgroundIndex++}",
                    background.Shape.Resolve(background.Origin with { Y = player!.Position.Y }, background.Rotation, null),
                    safe: background.Safe, outline: background.Outline, strokeThickness: background.Thickness,
                    color: rule.Component is "MiasmaBoundary" or "WindBoundary"
                        || (encounter.IsCrescentMage || encounter.IsCrescentWeb) && rule.Component == "LethalBoundary" ? new Vector4(1, 0, 0, 1) : null);
            foreach (var aoe in visible.Where(a => a.Cast.Rule == rule
                && !(encounter.IsMerchantSword && rule.Component is "HeavensConfluenceIcon" or "UnyieldingWill")
                && !(encounter.IsAd01Sword && rule.Component is "UnyieldingWill" or "SilentEight")
                && !(encounter.IsCrescentDisplacementBatch && rule.Component is "MiasmaBoundary" or "WindBoundary")
                && !((encounter.IsCrescentMage || encounter.IsCrescentWeb) && rule.Component == "LethalBoundary")))
            {
                var cast = aoe.Cast;
                if (cast.Shape == null && encounter.IsVirtue) continue;
                if (encounter.IsCrescentTiny && rule.Component == "ElectricBoundary") continue;
                if (!cast.Drawable) continue;
                if (encounter.IsRokkonShishio && rule.Component == "Reisho2" && !encounter.ShishioGhostOutput) continue;
                var shape = cast.Rule.Kind == BozjaRuleKind.SeekerBlade
                    ? encounter.SeekerBladeDrawing(cast, player?.Position.Y ?? 0)
                    : cast.Shape!.Resolve(cast.Origin with { Y = player?.Position.Y ?? 0 }, cast.Rotation, null);
                var aoeKey = encounter.IsXun ? $"bozja/xun/{rule.Component}/{cast.Generation}" : encounter.IsAllianceFinish ? $"bozja/af/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsDrsPart1 ? $"bozja/drs/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsDrsPart2 ? $"bozja/drs2/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsStormbloodExtreme ? $"bozja/sbex/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsEndwalkerExtreme ? $"bozja/ewex/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsForkedBlood ? $"bozja/fb/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsDawntrailSavage ? $"bozja/dtsav/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsDawntrailChaotic ? $"bozja/dtch/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsStormbloodUltimate ? $"bozja/sbult/{rule.Component}/{crescentBackgroundIndex++}" : encounter.IsEndwalkerSavage ? $"bozja/ewsav/{rule.Component}/{crescentBackgroundIndex++}" : $"bozja/aoe/{cast.Generation}";
                f.Preview(aoeKey, shape,
                    safe: cast.Rule.Safe || aoe.SafeColor || aoe.BrightSafeColor,
                    color: aoe.Danger ? new(1, 0, 0, 1) : aoe.FutureColor ? new(1, 0, 1, .5f) : aoe.TrapColor ? new(128f / 255f, 0, 0, 128f / 255f) : null);
            }
            if (rule.Component == "RideTheWaves" && encounter.DancingWaveSafe is { } dancingSafe)
                f.Preview("bozja/dancing/wave/safe", dancingSafe.Shape.Resolve(dancingSafe.Origin with { Y = player?.Position.Y ?? 0 }, 0, null), safe: true);
            if (encounter.IsForkedNormalNecrophobia && encounter.Active && rule.Component == "ElectricBoundary")
                f.Preview("bozja/forkednormal/fence", new CircleGeometry(encounter.Center with { Y = player?.Position.Y ?? 0 }, 23.9f),
                    color: new(1, 0, 0, 1), outline: true, strokeThickness: 3);
            if (encounter.IsCrescentTiny && rule.Component == "ElectricBoundary")
            {
                f.Preview("bozja/tiny/boundary/band", new DonutGeometry(encounter.Center with { Y = player?.Position.Y ?? 0 }, 19, 20), color: new(1, 0, 0, 1));
                f.Preview("bozja/tiny/boundary/fence", new CircleGeometry(encounter.Center with { Y = player?.Position.Y ?? 0 }, 20), color: new(1, 0, 0, 1), outline: true, strokeThickness: 3);
            }
            if (rule.Kind == BozjaRuleKind.BurnEscort && viewer != null)
                foreach (var (cast, outline) in encounter.BurnTrackingViews(viewer).Where(v => !v.Outline))
                    f.Preview($"bozja/burn/tracking/{cast.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
            if (rule.Kind == BozjaRuleKind.Tower)
                foreach (var tower in towerViews.Where(t => t.Background && (!(encounter.IsAndromalius || encounter.IsFatherFirst || encounter.IsHalone || encounter.IsVirtue || encounter.IsAllianceNox || encounter.IsCompound) || t.Cast.Rule == rule)))
                    f.Preview($"bozja/tower/{tower.Cast.Generation}/background", new CircleGeometry(tower.Cast.Origin with { Y = player?.Position.Y ?? 0 }, BozjaEncounter.TowerRadius(tower.Cast)));
            if (encounter.IsRokkonGorai && encounter.Active && rule.Component == "MalformedPrayer" && viewer != null)
                foreach (var tower in encounter.GoraiTowerViews(viewer).Where(t => t.Background))
                    f.Preview($"bozja/gorai/tower/{tower.Tower.Generation}/background",
                        new CircleGeometry(tower.Tower.Position with { Y = player!.Position.Y }, 4));
            if (encounter.IsMateus && encounter.Active && rule.Component == MateusTowers.COMPONENT && viewer != null)
                foreach (var tower in encounter.MateusTowerState.Views(viewer.Actor.Position, encounter.MateusParty().Select(p => p.Position).ToArray()).Where(t => t.Background))
                    f.Preview($"bozja/mateus/tower/{tower.Tower.Generation}/background",
                        new CircleGeometry(tower.Tower.Position with { Y = player!.Position.Y }, tower.Tower.Radius));
            if (rule.Kind == BozjaRuleKind.KnaveLunge && viewer != null)
            {
                var block = 0;
                foreach (var midpoint in encounter.KnaveSafeBlocks(viewer))
                    f.Preview($"bozja/knave/safewall/{block++}",
                        new RectangleGeometry(midpoint with { Y = player!.Position.Y }, 0, 8, 8), safe: true);
            }
            if (rule.Kind == BozjaRuleKind.LightningRod)
                foreach (var mine in mineViews.Where(m => m.Background))
                    f.Preview($"bozja/mine/{mine.Mine.Generation}/background",
                        new CircleGeometry(mine.Mine.Position with { Y = player?.Position.Y ?? 0 }, mine.Radius));
            if (rule.Kind == BozjaRuleKind.Rush && viewer != null)
                foreach (var bait in encounter.Rushes.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.RushView(bait);
                    if (cast.Drawable) f.Preview($"bozja/rush/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
                }
            if (rule.Kind == BozjaRuleKind.Horn && viewer != null)
                foreach (var bait in encounter.Horns.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.HornView(bait);
                    f.Preview($"bozja/horn/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
                }
            if (rule.Kind == BozjaRuleKind.DahuBait && viewer != null)
                foreach (var bait in encounter.DahuBaits.Where(b => !b.Source.Actor.Dead && b.Target.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.HornView(bait);
                    f.Preview($"bozja/dahu/bait/{bait.Generation}/background",
                        cast.Shape.Resolve(cast.Origin with { Y = player!.Position.Y }, cast.Rotation, null));
                }
            if (rule.Kind == BozjaRuleKind.DahuBurn && viewer != null)
                foreach (var bait in encounter.DahuBurns.Where(b => !b.Source.Actor.Dead && b.Target!.Actor.Id != viewer.Actor.Id))
                {
                    var cast = BozjaEncounter.DahuBurnView(bait);
                    f.Preview($"bozja/dahu/burn/{bait.Generation}/background", cast.Shape.Resolve(
                        cast.Origin with { Y = player?.Position.Y ?? 0 }, cast.Rotation, null));
                }
        }
    }

    private void DrawPriorityMarkers(RenderFrame f)
    {
        var encounter = f.Encounter;
        var player = f.Player;
        var wanted = f.Wanted;
        var order = f.Order;
        var publish = f.Publish;
        var viewer = f.Viewer!;
        foreach (var (slot, target, dangerPriority) in encounter.NoxInterestingPlayers(viewer)
            .Select(p => (p.Slot, p.Actor, Danger: false)).Concat(encounter.EngelsPriorityPlayers(viewer)))
        {
            var offset = target.Actor.Position - encounter.Center;
            offset.Y = 0;
            var length = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
            var point = encounter.IsEngels
                ? new Vector3(Math.Clamp(target.Actor.Position.X, encounter.Center.X - 30, encounter.Center.X + 30), 0,
                    Math.Clamp(target.Actor.Position.Z, encounter.Center.Z - 30, encounter.Center.Z + 30))
                : encounter.Center + (length > encounter.SampleRadius ? offset * (encounter.SampleRadius / length) : offset);
            point.Y = player!.Position.Y;
            f.Preview($"bozja/{(encounter.IsEngels ? "engels/priority" : "nox/interesting")}/{slot}",
                new CircleGeometry(point, .5f), !dangerPriority,
                color: dangerPriority ? new(1, 0, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        }
        // Source actor arrows are represented by MP point markers;
        // preserve their filters, source order and arena clamp.
        foreach (var (slot, target, dangerPriority) in encounter.AegisPriorityPlayers(viewer))
            f.Preview($"bozja/aegis/priority/{slot}",
                new CircleGeometry(encounter.AegisMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                safe: !dangerPriority, color: dangerPriority ? new(1, 1, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target, dangerPriority) in encounter.SuperiorPriorityPlayers(viewer))
            f.Preview($"bozja/superior/priority/{slot}",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                safe: !dangerPriority, color: dangerPriority ? new(1, 1, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target) in encounter.HeavyFlightPriorityPlayers(viewer))
            f.Preview($"bozja/heavyflight/priority/{slot}",
                new CircleGeometry(((AllianceArenaGeometry)encounter.Arena).MarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                safe: true, color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target, dangerPriority) in encounter.CompoundPriorityPlayers(viewer))
            f.Preview($"bozja/compound/priority/{slot}",
                new CircleGeometry(encounter.CompoundMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                safe: !dangerPriority, color: dangerPriority ? new(1, 1, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target, dangerPriority) in encounter.KnavePriorityPlayers(viewer))
            f.Preview($"bozja/knave/priority/{slot}",
                new CircleGeometry(encounter.KnaveMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                safe: !dangerPriority, color: dangerPriority ? new(1, 1, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target) in encounter.RidoranaDangerPlayers(viewer))
            f.Preview($"bozja/ridorana/priority/{slot}",
                new CircleGeometry(encounter.RidoranaMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: encounter.IsConstruct7 ? new(1, 0, 0, 1) : new(1, 1, 0, 1));
        foreach (var (slot, target, dangerPriority) in encounter.MateusPriorityPlayers(viewer))
            f.Preview($"bozja/mateus/priority/{slot}",
                new CircleGeometry(encounter.RidoranaMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: dangerPriority ? new(1, 1, 0, 1) : new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target) in encounter.FalseIdolPriorityPlayers(viewer))
            f.Preview($"bozja/falseidol/priority/{slot}",
                new CircleGeometry(encounter.FalseIdolMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(192 / 255f, 192 / 255f, 192 / 255f, 1));
        foreach (var (slot, target) in encounter.AlZahbiPriorityPlayers(viewer))
            f.Preview($"bozja/alzahbi/priority/{slot}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(192f / 255, 192f / 255, 192f / 255, 1));
        foreach (var (slot, target) in encounter.AwaernPriorityPlayers(viewer))
            f.Preview($"bozja/awaern/priority/{slot}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(1, 1, 0, 1));
        foreach (var (slot, target) in encounter.OrbonnePriorityPlayers(viewer))
            f.Preview($"bozja/{encounter.OrbonneMarkerGroup}/priority/{slot}",
                new CircleGeometry((encounter.IsMustadio ? encounter.MustadioMarkerPoint(target.Actor.Position)
                    : encounter.RidoranaMarkerPoint(target.Actor.Position)) with { Y = player!.Position.Y }, .5f),
                color: new(1, 0, 0, 1));
        foreach (var (slot, target) in encounter.EnenraPriorityPlayers(viewer))
            f.Preview($"bozja/enenra/priority/{slot}",
                new CircleGeometry(encounter.QuestControlMarkerPoint(target.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: new(192f / 255, 192f / 255, 192f / 255, 1));
        foreach (var (slot, target) in encounter.C011DaryaPriorityPlayers(viewer))
            f.Preview($"bozja/c01amt/darya/priority/{slot}",
                new CircleGeometry(target.Actor.Position with { Y = player!.Position.Y }, .5f),
                color: new(192f / 255, 192f / 255, 192f / 255, 1));
        var cll1LineIndex = 0;
        foreach (var line in encounter.Cll1InfraredLines())
        {
            var key = $"bozja/cll1/infrared/{cll1LineIndex++}";
            wanted.Add(key); order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, line.From, line.To, line.Safe));
        }
        foreach (var movement in encounter.Cll1MagnetMovements(viewer))
        {
            const string key = "bozja/cll1/magnet/line";
            wanted.Add(key); order.Add(key);
            publish.Add(() => Draw.AddLinePreview(key, movement.From, movement.To, false));
        }
        foreach (var (slot, target) in encounter.DeathgazeGreenPlayers())
        {
            var point = target.Actor.Position with { Y = player!.Position.Y };
            var key = $"bozja/deathgaze/green/{slot}";
            wanted.Add(key); order.Add(key);
            publish.Add(() => Draw.AddAoePreview(key, new CircleGeometry(point, 5), true, true, 1,
                unclipped: true, color: new Vector4(0, 1, 0, 1), strokeThickness: target.Actor.Id == viewer.Actor.Id ? 2 : 1));
            if (target.Actor.Id == viewer.Actor.Id || target.Destroyed || !target.Actor.Targetable) continue;
            // MP renders actor priority as a point marker. Keep the
            // source's own-player exclusion, actor filter and wall clamp.
            var markerPoint = new Vector3(Math.Clamp(point.X, encounter.Center.X - 30, encounter.Center.X + 30),
                point.Y, Math.Clamp(point.Z, encounter.Center.Z - 15, encounter.Center.Z + 15));
            var markerKey = $"bozja/deathgaze/interesting/{slot}";
            wanted.Add(markerKey); order.Add(markerKey);
            publish.Add(() => Draw.AddAoePreview(markerKey, new CircleGeometry(markerPoint, .5f), true, false, 1,
                color: new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)));
        }
        foreach (var marker in encounter.CrescentCEPriorityPlayers(viewer))
            f.Preview($"bozja/crescent/priority/{marker.Slot}", new CircleGeometry(
                encounter.CrescentCEMarkerPoint(marker.Actor.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: marker.Danger ? new Vector4(1, 0, 0, 1) : new Vector4(192f / 255, 192f / 255, 192f / 255, 1));
        foreach (var marker in encounter.QuestControlPriorityPlayers(viewer))
            f.Preview($"bozja/control/priority/{marker.Slot}", new CircleGeometry(
                encounter.QuestControlMarkerPoint(marker.Actor.Actor.Position) with { Y = player!.Position.Y }, .5f),
                color: marker.Danger ? new Vector4(1, 0, 0, 1) : new Vector4(192f / 255, 192f / 255, 192f / 255, 1));
    }
}
