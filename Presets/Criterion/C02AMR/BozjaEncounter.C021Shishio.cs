using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // ArenaChange
    private BozjaCast? shishioArenaBorder;

    // SplittingCry (BaitAwayCast)
    private BozjaActor? shishioSplittingCryCaster;
    private BozjaActor? shishioSplittingCryTarget;
    private DateTime shishioSplittingCryActivation;

    // Slither
    private BozjaActor? shishioSlitherCaster;
    private DateTime shishioSlitherPredictedActivation;

    // RokujoRevel
    private int shishioRokujoNumBreaths;
    private readonly List<BozjaActor> shishioRokujoClouds = [];
    private readonly List<(float Dir, DateTime Activation, long Gen)> shishioRokujoPendingLines = [];
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen)> shishioRokujoPendingCircles = [];

    // CloudToCloud
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, long Gen)> shishioCloudLines = [];

    // NoblePursuit
    private Vector3 shishioNoblePosAfterLastCharge;
    private readonly List<(float Length, Vector3 Origin, float Rotation, DateTime Activation, long Gen)> shishioNobleCharges = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> shishioNobleRings = [];

    // UnnaturalWail
    private readonly List<BozjaActor> shishioWailSpreads = [];
    private readonly List<BozjaActor> shishioWailStacks = [];
    private readonly List<BozjaActor> shishioWailActiveSpreads = [];
    private readonly List<BozjaActor> shishioWailActiveStacks = [];
    private DateTime shishioWailSpreadResolve;
    private DateTime shishioWailStackResolve;

    // HauntingCrySwipes
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> shishioSwipes = [];

    // HauntingCryReisho
    private readonly List<BozjaActor> shishioReishoGhosts = [];
    private DateTime shishioReishoActivation;
    private DateTime shishioReishoIgnoreBefore;

    // HauntingCryVermilionAura / StygianAura
    private readonly List<(BozjaActor Caster, Vector3 Pos, DateTime Activation, long Gen)> shishioVermilionTowers = [];
    private readonly List<(BozjaActor Caster, BozjaActor Target, DateTime Activation, long Gen)> shishioStygianSpreads = [];

    // EyeThunderVortex
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation, long Gen)> shishioEyeVortexAoes = [];

    internal bool ShishioRokujoActive => shishioRokujoPendingLines.Count + shishioRokujoPendingCircles.Count > 0;
    internal bool ShishioCloudToCloudActive => shishioCloudLines.Count > 0;
    internal bool ShishioNoblePursuitActive => shishioNobleCharges.Count + shishioNobleRings.Count > 0;

    private static readonly GeometryTemplate ShishioSplittingShape = RayRectangleTemplate.Symmetric(14f, 60f);
    private static readonly GeometryTemplate ShishioSlitherShape = new FanTemplate(25f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate ShishioRokujoLineShape = new RectangleTemplate(14f, 60f);
    private static readonly CircleTemplate[] ShishioRokujoCircleShapes = [new(8f), new(12f), new(23f)];
    private static readonly float[] ShishioRokujoCircleRadii = [8f, 12f, 23f];
    private static readonly GeometryTemplate ShishioCloudShape1 = RayRectangleTemplate.Symmetric(2f, 100f);
    private static readonly GeometryTemplate ShishioCloudShape2 = RayRectangleTemplate.Symmetric(6f, 100f);
    private static readonly GeometryTemplate ShishioCloudShape3 = RayRectangleTemplate.Symmetric(12f, 100f);
    private static readonly GeometryTemplate ShishioNobleRingShape = new RectangleTemplate(100f, 10f);
    private static readonly GeometryTemplate ShishioSwipeShape = new FanTemplate(40f, 180f * MathConstants.DegToRad);
    private static readonly CircleTemplate ShishioReishoShape = new(6f);
    private static readonly CircleTemplate ShishioEyeCircleShape = new(15f);
    private static readonly DonutTemplate ShishioEyeDonutShape = new(8f, 30f);

    private void ResetC021ShishioState()
    {
        shishioArenaBorder = null;
        shishioSplittingCryCaster = null;
        shishioSplittingCryTarget = null;
        shishioSplittingCryActivation = default;
        shishioSlitherCaster = null;
        shishioSlitherPredictedActivation = default;
        shishioRokujoNumBreaths = 0;
        shishioRokujoClouds.Clear();
        shishioRokujoPendingLines.Clear();
        shishioRokujoPendingCircles.Clear();
        shishioCloudLines.Clear();
        shishioNoblePosAfterLastCharge = default;
        shishioNobleCharges.Clear();
        shishioNobleRings.Clear();
        shishioWailSpreads.Clear();
        shishioWailStacks.Clear();
        shishioWailActiveSpreads.Clear();
        shishioWailActiveStacks.Clear();
        shishioWailSpreadResolve = default;
        shishioWailStackResolve = default;
        shishioSwipes.Clear();
        shishioReishoGhosts.Clear();
        shishioReishoActivation = default;
        shishioReishoIgnoreBefore = default;
        shishioVermilionTowers.Clear();
        shishioStygianSpreads.Clear();
        shishioEyeVortexAoes.Clear();
    }

    private void OnEnterC021ShishioRule(string component)
    {
        switch (component)
        {
            case "SplittingCry":
                shishioSplittingCryCaster = null;
                shishioSplittingCryTarget = null;
                shishioSplittingCryActivation = default;
                break;
            case "Slither":
                shishioSlitherCaster = null;
                shishioSlitherPredictedActivation = default;
                break;
            case "RokujoRevel":
                shishioRokujoNumBreaths = 0;
                shishioRokujoClouds.Clear();
                shishioRokujoClouds.AddRange(Actors.Values
                    .Where(a => !a.Destroyed && a.Actor.Oid is 0x3F49u or 0x3F4Eu)
                    .OrderBy(a => a.BirthOrder));
                shishioRokujoPendingLines.Clear();
                shishioRokujoPendingCircles.Clear();
                break;
            case "CloudToCloud":
                shishioCloudLines.Clear();
                break;
            case "NoblePursuit":
                shishioNoblePosAfterLastCharge = default;
                shishioNobleCharges.Clear();
                shishioNobleRings.Clear();
                break;
            case "UnnaturalWail":
                shishioWailSpreads.Clear();
                shishioWailStacks.Clear();
                shishioWailActiveSpreads.Clear();
                shishioWailActiveStacks.Clear();
                shishioWailSpreadResolve = default;
                shishioWailStackResolve = default;
                break;
            case "HauntingCrySwipes":
                shishioSwipes.Clear();
                break;
            case "HauntingCryReisho":
                shishioReishoGhosts.Clear();
                shishioReishoActivation = default;
                shishioReishoIgnoreBefore = default;
                break;
            case "HauntingCryVermilionAura":
                shishioVermilionTowers.Clear();
                break;
            case "HauntingCryStygianAura":
                shishioStygianSpreads.Clear();
                break;
            case "EyeThunderVortex":
                shishioEyeVortexAoes.Clear();
                break;
        }
    }

    private void OnExitC021ShishioRule(string component)
    {
        switch (component)
        {
            case "SplittingCry":
                shishioSplittingCryCaster = null;
                shishioSplittingCryTarget = null;
                break;
            case "Slither":
                shishioSlitherCaster = null;
                shishioSlitherPredictedActivation = default;
                break;
            case "RokujoRevel":
                shishioRokujoClouds.Clear();
                shishioRokujoPendingLines.Clear();
                shishioRokujoPendingCircles.Clear();
                break;
            case "CloudToCloud":
                shishioCloudLines.Clear();
                break;
            case "NoblePursuit":
                shishioNobleCharges.Clear();
                shishioNobleRings.Clear();
                break;
            case "UnnaturalWail":
                shishioWailActiveSpreads.Clear();
                shishioWailActiveStacks.Clear();
                break;
            case "HauntingCrySwipes":
                shishioSwipes.Clear();
                break;
            case "HauntingCryReisho":
                shishioReishoGhosts.Clear();
                break;
            case "HauntingCryVermilionAura":
                shishioVermilionTowers.Clear();
                break;
            case "HauntingCryStygianAura":
                shishioStygianSpreads.Clear();
                break;
            case "EyeThunderVortex":
                shishioEyeVortexAoes.Clear();
                break;
        }
    }

    private void C021ShishioCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        if ((singleRule == null || singleRule.Component == "NoblePursuit")
            && C02AmrHas("NoblePursuit") && actor.Actor.Oid is 0x3F4Au or 0x3F4Fu)
        {
            if (shishioNobleCharges.Count == 0)
                return;
            var last = shishioNobleCharges[^1];
            var insideLast = PointInFrontRect(actor.Actor.Position, last.Origin, last.Rotation, last.Length, 6f);
            if (!insideLast)
            {
                var nextDirX = actor.Actor.Position.X - shishioNoblePosAfterLastCharge.X;
                var nextDirZ = actor.Actor.Position.Z - shishioNoblePosAfterLastCharge.Z;
                if (MathF.Abs(nextDirX) < 0.1f) nextDirX = 0f;
                if (MathF.Abs(nextDirZ) < 0.1f) nextDirZ = 0f;
                var dLen = MathF.Sqrt(nextDirX * nextDirX + nextDirZ * nextDirZ);
                if (dLen > 0f)
                {
                    nextDirX /= dLen;
                    nextDirZ /= dLen;
                }
                var radius = c02AmrSampleRadius;
                var signX = MathF.Sign(nextDirX);
                var signZ = MathF.Sign(nextDirZ);
                var tsX = Center.X + signX * radius - shishioNoblePosAfterLastCharge.X;
                var tsZ = Center.Z + signZ * radius - shishioNoblePosAfterLastCharge.Z;
                var t = MathF.Min(nextDirX != 0f ? tsX / nextDirX : float.MaxValue,
                    nextDirZ != 0f ? tsZ / nextDirZ : float.MaxValue);
                var nextAct = last.Activation.AddSeconds(1.4d);
                shishioNobleCharges.Add((t, shishioNoblePosAfterLastCharge, MathF.Atan2(nextDirX, nextDirZ), nextAct, ++serial));
                shishioNoblePosAfterLastCharge += new Vector3(nextDirX * t, 0f, nextDirZ * t);
            }
            var cur = shishioNobleCharges[^1];
            shishioNobleRings.Add((actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, cur.Activation.AddSeconds(0.8d), ++serial));
        }
    }

    private void C021ShishioStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (!gain)
            return;
        if ((singleRule == null || singleRule.Component == "UnnaturalWail") && C02AmrHas("UnnaturalWail"))
        {
            switch (status.Id)
            {
                case 3563u:
                    shishioWailSpreads.Add(actor);
                    shishioWailSpreadResolve = status.ExpiresAt;
                    UpdateC021WailMechanic();
                    break;
                case 3564u:
                    shishioWailStacks.Add(actor);
                    shishioWailStackResolve = status.ExpiresAt;
                    UpdateC021WailMechanic();
                    break;
            }
        }
    }

    private void UpdateC021WailMechanic()
    {
        shishioWailActiveStacks.Clear();
        shishioWailActiveSpreads.Clear();
        if (shishioWailStackResolve != default && (shishioWailSpreadResolve == default || shishioWailSpreadResolve > shishioWailStackResolve))
            shishioWailActiveStacks.AddRange(shishioWailStacks);
        if (shishioWailSpreadResolve != default && (shishioWailStackResolve == default || shishioWailStackResolve > shishioWailSpreadResolve))
            shishioWailActiveSpreads.AddRange(shishioWailSpreads);
    }

    private void C021ShishioTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule)
    {
        if (untether || tether.Target == 0)
            return;
        if ((singleRule == null || singleRule.Component == "HauntingCryReisho")
            && C02AmrHas("HauntingCryReisho") && source.Actor.Oid is 0x3F4Cu or 0x3F51u)
        {
            shishioReishoGhosts.Add(source);
            shishioReishoActivation = Now.AddSeconds(5.1d);
        }
    }

    private void C021ShishioMapEffect(byte index, uint state)
    {
        if (state == 0x00020001u)
        {
            if (index == 0x34)
            {
                Arena = C02AmrCatalog.ShishioCircleArena;
                c02AmrSampleRadius = 20f;
                shishioArenaBorder = null;
            }
            else if (index == 0x35)
            {
                Arena = C02AmrCatalog.ShishioDefaultArena;
                c02AmrSampleRadius = 20f;
                shishioArenaBorder = null;
            }
        }
    }

    private bool StartC021Shishio(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                if (aid is 33818u or 33857u && c02AmrSampleRadius > 20f)
                {
                    shishioArenaBorder = new(++serial, rule, actor, Center, 0f, Activation(actor, 0.8d))
                    { ShapeOverride = new RokkonMokoBorderTemplate(Center) };
                }
                else if (aid is 33784u or 33823u)
                {
                    shishioArenaBorder = new(++serial, rule, actor, Center, 0f, Activation(actor, 0.8d))
                    { ShapeOverride = new DonutTemplate(20f, 30f) };
                }
                return true;
            case "SplittingCry":
                shishioSplittingCryCaster = actor;
                shishioSplittingCryTarget = Actors.GetValueOrDefault(cast.TargetId);
                shishioSplittingCryActivation = Activation(actor);
                return true;
            case "Slither":
                if (aid is 33820u or 33859u)
                {
                    shishioSlitherCaster = actor;
                    shishioSlitherPredictedActivation = default;
                }
                else if (aid is 33819u or 33858u)
                {
                    shishioSlitherPredictedActivation = Activation(actor, 4.2f);
                }
                return true;
            case "RokujoRevel":
                if (aid is 33790u or 33829u)
                {
                    var rot = cast.Rotation ?? 0f;
                    var act = Activation(actor);
                    shishioRokujoPendingLines.Add((rot, act, ++serial));
                    var circleR = shishioRokujoNumBreaths is > 0 and <= 3 ? ShishioRokujoCircleRadii[shishioRokujoNumBreaths - 1] : 0f;
                    var hits = shishioRokujoClouds
                        .Where(c => !c.Destroyed && MathF.Abs((c.Actor.Position.X - actor.Actor.Position.X) * MathF.Sin(rot)
                            + (c.Actor.Position.Z - actor.Actor.Position.Z) * MathF.Cos(rot)) <= 30f
                            && MathF.Abs((c.Actor.Position.X - actor.Actor.Position.X) * MathF.Cos(rot)
                            - (c.Actor.Position.Z - actor.Actor.Position.Z) * MathF.Sin(rot)) <= 7f)
                        .ToList();
                    AddC021RokujoHitClouds(hits, act, circleR);
                    shishioRokujoPendingCircles.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                }
                else if (aid is 33791u or 33792u or 33793u or 33830u or 33831u or 33832u)
                {
                    var pos = actor.Actor.Position with { Y = 0 };
                    if (!shishioRokujoPendingCircles.Any(p => DistanceSquared(p.Origin, pos) <= 1f))
                        shishioRokujoPendingCircles.Add((pos, Activation(actor), ++serial));
                }
                return true;
            case "CloudToCloud":
            {
                GeometryTemplate? shape = aid switch
                {
                    33796u or 33835u => ShishioCloudShape1,
                    33797u or 33836u => ShishioCloudShape2,
                    33798u or 33837u => ShishioCloudShape3,
                    _ => null,
                };
                if (shape != null)
                    shishioCloudLines.Add((shape, cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor), ++serial));
                return true;
            }
            case "NoblePursuit":
                if (aid is 33799u or 33838u)
                {
                    var dx = cast.Location.X - actor.Actor.Position.X;
                    var dz = cast.Location.Z - actor.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    shishioNobleCharges.Add((len, actor.Actor.Position with { Y = 0 }, MathF.Atan2(dx, dz), Activation(actor), ++serial));
                    shishioNoblePosAfterLastCharge = cast.Location with { Y = 0 };
                }
                return true;
            case "HauntingCrySwipes":
                if (aid is 33803u or 33804u or 33842u or 33843u)
                    shishioSwipes.Add((cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor), ++serial));
                return true;
            case "HauntingCryVermilionAura":
                if (aid is 33807u or 33846u)
                    shishioVermilionTowers.Add((actor, cast.Location with { Y = 0 }, Activation(actor), ++serial));
                return true;
            case "HauntingCryStygianAura":
                if (aid is 33808u or 33847u && Actors.GetValueOrDefault(cast.TargetId) is { } target)
                    shishioStygianSpreads.Add((actor, target, Activation(actor), ++serial));
                return true;
            case "EyeThunderVortex":
            {
                var pos = cast.Location with { Y = 0 };
                var act = Activation(actor);
                var nextAct = Activation(actor, 4f);
                if (aid is 33811u or 33850u)
                {
                    shishioEyeVortexAoes.Add((ShishioEyeCircleShape, pos, act, ++serial));
                    shishioEyeVortexAoes.Add((ShishioEyeDonutShape, pos, nextAct, ++serial));
                }
                else if (aid is 33813u or 33852u)
                {
                    shishioEyeVortexAoes.Add((ShishioEyeDonutShape, pos, act, ++serial));
                    shishioEyeVortexAoes.Add((ShishioEyeCircleShape, pos, nextAct, ++serial));
                }
                return true;
            }
            default:
                return false;
        }
    }

    private void AddC021RokujoHitClouds(List<BozjaActor> clouds, DateTime timeHit, float radius)
    {
        var explodeTime = timeHit.AddSeconds(1.1d);
        var rSq = radius * radius;
        foreach (var c in clouds)
        {
            var cPos = c.Actor.Position with { Y = 0 };
            var existing = shishioRokujoPendingCircles.FindIndex(p => DistanceSquared(p.Origin, cPos) <= 1f);
            if (existing >= 0 && shishioRokujoPendingCircles[existing].Activation <= explodeTime)
                continue;
            if (existing < 0)
                shishioRokujoPendingCircles.Add((cPos, explodeTime, ++serial));
            else
                shishioRokujoPendingCircles[existing] = (cPos, explodeTime, shishioRokujoPendingCircles[existing].Gen);
            var nearby = shishioRokujoClouds
                .Where(o => !o.Destroyed && !ReferenceEquals(o, c) && DistanceSquared(o.Actor.Position, cPos) <= rSq)
                .ToList();
            AddC021RokujoHitClouds(nearby, explodeTime, radius);
        }
    }

    private bool FinishC021Shishio(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                return true;
            case "SplittingCry":
                if (spell.ActionId is 33819u or 33858u)
                {
                    shishioSplittingCryCaster = null;
                    shishioSplittingCryTarget = null;
                    c02AmrCounts["SplittingCry"] = C02AmrCount("SplittingCry") + 1;
                }
                return true;
            case "Slither":
                if (spell.ActionId is 33820u or 33859u)
                {
                    shishioSlitherCaster = null;
                    c02AmrCounts["Slither"] = C02AmrCount("Slither") + 1;
                }
                return true;
            case "CloudToCloud":
                if (spell.ActionId is 33796u or 33797u or 33798u or 33835u or 33836u or 33837u)
                {
                    c02AmrCounts["CloudToCloud"] = C02AmrCount("CloudToCloud") + 1;
                    shishioCloudLines.RemoveAll(a => DistanceSquared(a.Origin, actor.Actor.Position) <= 1f);
                }
                return true;
            case "HauntingCrySwipes":
                if (spell.ActionId is 33803u or 33804u or 33842u or 33843u)
                {
                    c02AmrCounts["HauntingCrySwipes"] = C02AmrCount("HauntingCrySwipes") + 1;
                    if (shishioSwipes.Count > 0)
                        shishioSwipes.RemoveAt(0);
                }
                return true;
            case "HauntingCryVermilionAura":
                if (spell.ActionId is 33807u or 33846u)
                {
                    c02AmrCounts["HauntingCryVermilionAura"] = C02AmrCount("HauntingCryVermilionAura") + 1;
                    shishioVermilionTowers.RemoveAll(t => ReferenceEquals(t.Caster, actor));
                }
                return true;
            case "HauntingCryStygianAura":
                if (spell.ActionId is 33808u or 33847u)
                {
                    c02AmrCounts["HauntingCryStygianAura"] = C02AmrCount("HauntingCryStygianAura") + 1;
                    shishioStygianSpreads.RemoveAll(s => ReferenceEquals(s.Caster, actor));
                }
                return true;
            case "NoblePursuit":
            case "RokujoRevel":
            case "UnnaturalWail":
            case "HauntingCryReisho":
            case "EyeThunderVortex":
                return true;
            default:
                return false;
        }
    }

    private void C021ShishioEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C02AmrHas("RokujoRevel"))
        {
            switch (action)
            {
                case 33785u or 33786u or 33824u or 33825u:
                    ++shishioRokujoNumBreaths;
                    break;
                case 33787u or 33826u:
                    shishioRokujoClouds.Remove(caster);
                    break;
                case 33790u or 33829u:
                    if (shishioRokujoPendingLines.Count > 0)
                        shishioRokujoPendingLines.RemoveAt(0);
                    c02AmrCounts["RokujoRevel"] = C02AmrCount("RokujoRevel") + 1;
                    break;
                case 33791u or 33792u or 33793u or 33830u or 33831u or 33832u:
                    shishioRokujoPendingCircles.RemoveAll(p => DistanceSquared(p.Origin, caster.Actor.Position) <= 1f);
                    c02AmrCounts["RokujoRevel"] = C02AmrCount("RokujoRevel") + 1;
                    break;
            }
        }
        if (C02AmrHas("NoblePursuit"))
        {
            switch (action)
            {
                case 33799u or 33800u or 33838u or 33839u:
                    if (shishioNobleCharges.Count > 0)
                        shishioNobleCharges.RemoveAt(0);
                    c02AmrCounts["NoblePursuit"] = C02AmrCount("NoblePursuit") + 1;
                    break;
                case 33801u or 33840u:
                    shishioNobleRings.RemoveAll(r => DistanceSquared(r.Origin, caster.Actor.Position) <= 1f);
                    break;
            }
        }
        if (C02AmrHas("UnnaturalWail"))
        {
            if (action is 33816u or 33855u && shishioWailSpreadResolve != default)
            {
                shishioWailSpreadResolve = default;
                c02AmrCounts["UnnaturalWail"] = C02AmrCount("UnnaturalWail") + 1;
                UpdateC021WailMechanic();
            }
            else if (action is 33817u or 33856u && shishioWailStackResolve != default)
            {
                shishioWailStackResolve = default;
                c02AmrCounts["UnnaturalWail"] = C02AmrCount("UnnaturalWail") + 1;
                UpdateC021WailMechanic();
            }
        }
        if (C02AmrHas("HauntingCryReisho") && action is 33805u or 33844u && Now > shishioReishoIgnoreBefore)
        {
            c02AmrCounts["HauntingCryReisho"] = C02AmrCount("HauntingCryReisho") + 1;
            shishioReishoActivation = Now.AddSeconds(2.1f);
            shishioReishoIgnoreBefore = Now.AddSeconds(1d);
        }
        if (C02AmrHas("EyeThunderVortex") && action is 33811u or 33812u or 33813u or 33814u or 33850u or 33851u or 33852u or 33853u)
        {
            if (shishioEyeVortexAoes.Count > 0)
                shishioEyeVortexAoes.RemoveAt(0);
            c02AmrCounts["EyeThunderVortex"] = C02AmrCount("EyeThunderVortex") + 1;
        }
    }

    private void UpdateC021Shishio() { }

    private IEnumerable<BozjaAoe> C021ShishioVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                if (shishioArenaBorder != null)
                    yield return new(shishioArenaBorder, false);
                yield break;
            case "Slither":
                if (shishioSlitherCaster?.Cast != null)
                    yield return new(new BozjaCast(-700101, rule, shishioSlitherCaster,
                        shishioSlitherCaster.Actor.Position with { Y = 0 },
                        shishioSlitherCaster.Cast.Rotation ?? 0f, Activation(shishioSlitherCaster))
                    { ShapeOverride = ShishioSlitherShape }, false);
                else if (shishioSlitherPredictedActivation != default && Primary != null)
                    yield return new(new BozjaCast(-700102, rule, Primary,
                        Primary.Actor.Position with { Y = 0 },
                        Primary.Actor.Rotation + MathF.PI, shishioSlitherPredictedActivation)
                    { ShapeOverride = ShishioSlitherShape }, false);
                yield break;
            case "RokujoRevel":
            {
                if (shishioRokujoPendingLines.Count > 1 && Primary != null)
                {
                    var line2 = shishioRokujoPendingLines[1];
                    yield return new(new BozjaCast(line2.Gen, rule, Primary, Center, line2.Dir, line2.Activation)
                    { ShapeOverride = ShishioRokujoLineShape }, false, Risky: false);
                }
                var circleShape = shishioRokujoNumBreaths is > 0 and <= 3 ? ShishioRokujoCircleShapes[shishioRokujoNumBreaths - 1] : null;
                if (shishioRokujoPendingCircles.Count > 0 && circleShape != null && Primary != null)
                {
                    var firstFutureAct = shishioRokujoPendingCircles[0].Activation.AddSeconds(1d);
                    var firstFutureIndex = shishioRokujoPendingCircles.FindIndex(p => p.Activation >= firstFutureAct);
                    if (firstFutureIndex >= 0)
                    {
                        var lastFutureAct = shishioRokujoPendingCircles[firstFutureIndex].Activation.AddSeconds(1.5d);
                        for (var i = firstFutureIndex; i < shishioRokujoPendingCircles.Count; ++i)
                        {
                            var p = shishioRokujoPendingCircles[i];
                            if (p.Activation > lastFutureAct)
                                break;
                            yield return new(new BozjaCast(p.Gen, rule, Primary, p.Origin, 0f, p.Activation)
                            { ShapeOverride = circleShape }, false, Risky: false);
                        }
                    }
                    else
                    {
                        firstFutureIndex = shishioRokujoPendingCircles.Count;
                    }
                    for (var i = 0; i < firstFutureIndex; ++i)
                    {
                        var p = shishioRokujoPendingCircles[i];
                        yield return new(new BozjaCast(p.Gen, rule, Primary, p.Origin, 0f, p.Activation)
                        { ShapeOverride = circleShape }, true, Risky: true);
                    }
                }
                if (shishioRokujoPendingLines.Count > 0 && Primary != null)
                {
                    var line1 = shishioRokujoPendingLines[0];
                    yield return new(new BozjaCast(line1.Gen, rule, Primary, Center, line1.Dir, line1.Activation)
                    { ShapeOverride = ShishioRokujoLineShape }, true, Risky: true);
                }
                yield break;
            }
            case "CloudToCloud":
                if (shishioCloudLines.Count > 0 && Primary != null)
                {
                    var deadline = shishioCloudLines[0].Activation.AddSeconds(1.4d);
                    foreach (var a in shishioCloudLines)
                    {
                        if (a.Activation >= deadline)
                            break;
                        yield return new(new BozjaCast(a.Gen, rule, Primary, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = a.Shape }, false);
                    }
                }
                yield break;
            case "NoblePursuit":
                if (shishioNobleCharges.Count + shishioNobleRings.Count > 0 && Primary != null)
                {
                    var firstAct = shishioNobleCharges.Count > 0 ? shishioNobleCharges[0].Activation : shishioNobleRings[0].Activation;
                    var deadline = firstAct.AddSeconds(2.5d);
                    foreach (var c in shishioNobleCharges)
                        if (c.Activation <= deadline)
                            yield return new(new BozjaCast(c.Gen, rule, Primary, c.Origin, c.Rotation, c.Activation)
                            { ShapeOverride = new RayRectangleTemplate(-6f, 6f, c.Length) }, false);
                    foreach (var r in shishioNobleRings)
                        if (r.Activation <= deadline)
                            yield return new(new BozjaCast(r.Gen, rule, Primary, r.Origin, r.Rotation, r.Activation)
                            { ShapeOverride = ShishioNobleRingShape }, false);
                }
                yield break;
            case "HauntingCrySwipes":
                if (Primary != null)
                    foreach (var s in shishioSwipes)
                        yield return new(new BozjaCast(s.Gen, rule, Primary, s.Origin, s.Rotation, s.Activation)
                        { ShapeOverride = ShishioSwipeShape }, false);
                yield break;
            case "HauntingCryReisho":
                foreach (var g in shishioReishoGhosts)
                    yield return new(new BozjaCast(-700150 - g.BirthOrder, rule, g, g.Actor.Position with { Y = 0 }, 0f, shishioReishoActivation)
                    { ShapeOverride = ShishioReishoShape }, false);
                yield break;
            case "EyeThunderVortex":
                if (shishioEyeVortexAoes.Count > 0 && Primary != null)
                {
                    var e0 = shishioEyeVortexAoes[0];
                    yield return new(new BozjaCast(e0.Gen, rule, Primary, e0.Origin, 0f, e0.Activation)
                    { ShapeOverride = e0.Shape }, false);
                }
                yield break;
            case "HauntingCryVermilionAura" when viewer != null:
                foreach (var t in shishioVermilionTowers)
                {
                    var soaked = C02AmrLivingParty().Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f;
                    if (!isInside && soaked >= 1)
                        yield return new(new BozjaCast(t.Gen, rule, t.Caster, t.Pos, 0f, t.Activation) { ShapeOverride = new CircleTemplate(4f) }, false);
                }
                yield break;
        }
    }

    internal IEnumerable<(BozjaActor Source, BozjaActor Target)> C021ShishioSplittingCryBaits(BozjaRule rule)
    {
        if (IsC02AmrShishio && Active && C02AmrCanonical(rule.Component) == "SplittingCry"
            && shishioSplittingCryCaster != null && shishioSplittingCryTarget is { Actor.Dead: false })
            yield return (shishioSplittingCryCaster, shishioSplittingCryTarget);
    }

    internal IEnumerable<(BozjaActor Ghost, BozjaActor? Target)> C021ShishioReishoGhosts(BozjaRule rule)
    {
        if (!IsC02AmrShishio || !Active || rule.Component != "HauntingCryReisho")
            yield break;
        foreach (var g in shishioReishoGhosts)
            yield return (g, Actors.GetValueOrDefault(g.ObservedTether.Target));
    }

    internal IEnumerable<(Vector3 Pos, bool Safe)> C021ShishioVermilionTowers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrShishio || !Active || C02AmrCanonical(rule.Component) != "HauntingCryVermilionAura")
            yield break;
        foreach (var t in shishioVermilionTowers)
        {
            var count = C02AmrLivingParty().Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
            var inside = DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f;
            var safe = count < 1 || inside && count <= 1;
            if (safe || inside && count > 1)
                yield return (t.Pos, safe);
        }
    }

    internal IEnumerable<(BozjaActor Target, float Radius, bool Safe)> C021ShishioForegroundRings(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrShishio || !Active)
            yield break;
        switch (C02AmrCanonical(rule.Component))
        {
            case "UnnaturalWail":
            {
                var stacks = shishioWailActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                var spreads = shishioWailActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                if (spreads.Any(s => ReferenceEquals(s, viewer)))
                    yield return (viewer, 6f, false);
                else if (stacks.Any(s => ReferenceEquals(s, viewer)))
                    yield return (viewer, 6f, true);
                else if (spreads.Any(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Actor.Position)) <= 36f))
                    foreach (var s in spreads)
                        yield return (s, 6f, false);
                else
                    foreach (var st in stacks)
                        yield return (st, 6f, true);
                break;
            }
            case "HauntingCryStygianAura":
            {
                var active = shishioStygianSpreads.Where(s => !s.Target.Actor.Dead).ToArray();
                if (active.Any(s => ReferenceEquals(s.Target, viewer)))
                    yield return (viewer, 15f, false);
                else if (active.Any(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)) <= 225f))
                    foreach (var s in active)
                        yield return (s.Target, 15f, false);
                break;
            }
        }
    }

    private IEnumerable<BozjaHint> C021ShishioHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "SplittingCry" when shishioSplittingCryCaster != null && shishioSplittingCryTarget != null:
            {
                var src = shishioSplittingCryCaster.Actor.Position;
                var dir = MathF.Atan2(shishioSplittingCryTarget.Actor.Position.X - src.X, shishioSplittingCryTarget.Actor.Position.Z - src.Z);
                if (ReferenceEquals(viewer, shishioSplittingCryTarget))
                {
                    if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && PointInFrontRect(p.Actor.Position, src, dir, 60f, 7f)))
                        yield return new("Bait away from raid!");
                }
                else if (PointInFrontRect(viewer.Actor.Position, src, dir, 60f, 7f))
                {
                    yield return new("GTFO from baited aoe!");
                }
                break;
            }
            case "UnnaturalWail":
            {
                var activeSpreads = shishioWailActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                var activeStacks = shishioWailActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, activeSpreads, 6f, activeStacks, 6f, 2, 2))
                    yield return h;
                break;
            }
            case "HauntingCryVermilionAura" when shishioVermilionTowers.Count > 0:
            {
                var inside = shishioVermilionTowers.FirstOrDefault(t => DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f);
                if (inside.Caster != null)
                {
                    var count = C02AmrLivingParty().Count(p => DistanceSquared(p.Actor.Position, inside.Pos) <= 16f);
                    if (count < 1) yield return new("Too few soakers in the tower!");
                    else if (count > 1) yield return new("Too many soakers in the tower!");
                    else yield return new("Soak the tower!", false);
                }
                else if (shishioVermilionTowers.Any(t => C02AmrLivingParty().Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f) < 1))
                {
                    yield return new("Soak the tower!");
                }
                break;
            }
            case "HauntingCryStygianAura":
            {
                var casts = shishioStygianSpreads.Where(s => !s.Target.Actor.Dead)
                    .Select(s => new BozjaCast(-700160 - s.Target.BirthOrder, rule, s.Caster, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target })
                    .ToArray();
                foreach (var h in UniformSpreadHints(viewer, casts, 15f))
                    yield return h;
                break;
            }
        }
    }

    private IEnumerable<string> C021ShishioGlobalHints(BozjaRule rule)
    {
        if (C02AmrCanonical(rule.Component) == "UnnaturalWail"
            && shishioWailSpreadResolve != default && shishioWailStackResolve != default)
        {
            var order = shishioWailSpreadResolve > shishioWailStackResolve ? "Stack -> Spread" : "Spread -> Stack";
            yield return $"Debuff order: {order}";
        }
    }

    private IEnumerable<BozjaZone> C021ShishioNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
            case "Slither":
            case "RokujoRevel":
            case "CloudToCloud":
            case "NoblePursuit":
            case "HauntingCrySwipes":
            case "HauntingCryReisho":
            case "EyeThunderVortex":
                foreach (var aoe in C021ShishioVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c02amr/shishio/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "SplittingCry" when shishioSplittingCryCaster != null && shishioSplittingCryTarget != null:
            {
                var src = shishioSplittingCryCaster.Actor.Position;
                var rot = MathF.Atan2(shishioSplittingCryTarget.Actor.Position.X - src.X, shishioSplittingCryTarget.Actor.Position.Z - src.Z);
                if (!ReferenceEquals(viewer, shishioSplittingCryTarget))
                    yield return new("c02amr/shishio/splittingcry", rule.Component, shishioSplittingCryActivation,
                        ShishioSplittingShape, src, rot);
                else
                    foreach (var p in C02AmrLivingParty())
                        if (!ReferenceEquals(p, viewer))
                        {
                            var dx = p.Actor.Position.X - src.X;
                            var dz = p.Actor.Position.Z - src.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            yield return new($"c02amr/shishio/splittingcry/own/{p.BirthOrder}", rule.Component, shishioSplittingCryActivation,
                                new FanTemplate(100f, 2f * (float)Math.Asin(7f / len)), src, MathF.Atan2(dx, dz));
                        }
                break;
            }
            case "UnnaturalWail":
            {
                var activeSpreads = shishioWailActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                var activeStacks = shishioWailActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var z in C02AmrStackSpreadNavigation(viewer, "c02amr/shishio/wail", rule,
                    activeSpreads, 6f, shishioWailSpreadResolve, activeStacks, 6f, 2, 2, shishioWailStackResolve))
                    yield return z;
                break;
            }
            case "HauntingCryVermilionAura" when shishioVermilionTowers.Count > 0:
            {
                var inTower = false;
                var missing = false;
                var candidates = new List<Vector3>();
                var avoids = new List<(Vector3 Pos, DateTime Act, long Gen)>();
                foreach (var t in shishioVermilionTowers)
                {
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Pos) <= 16f;
                    var count = C02AmrLivingParty().Count(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
                    if (isInside && count == 1) inTower = true;
                    if (count < 1) missing = true;
                    if (count < 1 || isInside && count == 1)
                        candidates.Add(t.Pos);
                    else if (count > 1 || !isInside && count == 1)
                        avoids.Add((t.Pos, t.Activation, t.Gen));
                }
                if (candidates.Count > 0 && (avoids.Count == 0 || inTower || missing))
                    yield return new("c02amr/shishio/vermilion/join", rule.Component, shishioVermilionTowers[0].Activation,
                        null, default, 0f, [.. candidates], JoinRadius: 4f, Goal: candidates.Count > 1);
                else if (!inTower)
                    foreach (var a in avoids)
                        yield return new($"c02amr/shishio/vermilion/avoid/{a.Gen}", rule.Component, a.Act,
                            new CircleTemplate(4f), a.Pos, 0f);
                break;
            }
            case "HauntingCryStygianAura":
            {
                var casts = shishioStygianSpreads.Where(s => !s.Target.Actor.Dead)
                    .Select(s => new BozjaCast(-700160 - s.Target.BirthOrder, rule, s.Caster, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target })
                    .ToArray();
                foreach (var z in UniformSpreadNavigation(viewer, "c02amr/shishio/stygian", rule, casts, 15f))
                    yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> C021ShishioDamage(BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "SplittingCry" when shishioSplittingCryCaster is { Actor.Dead: false } && shishioSplittingCryTarget != null:
            {
                var mask = PartyMask(p => ReferenceEquals(p, shishioSplittingCryTarget));
                if (mask != 0) yield return new(mask, shishioSplittingCryActivation, "Raidwide");
                break;
            }
            case "UnnaturalWail":
            {
                var spreadMask = PartyMask(a => shishioWailActiveSpreads.Contains(a));
                if (spreadMask != 0) yield return new(spreadMask, shishioWailSpreadResolve, "Raidwide");
                break;
            }
            case "HauntingCryVermilionAura" when shishioVermilionTowers.Count > 0:
            {
                ulong mask = 0;
                foreach (var t in shishioVermilionTowers)
                    mask |= PartyMask(p => DistanceSquared(p.Actor.Position, t.Pos) <= 16f);
                yield return new(mask, shishioVermilionTowers[0].Activation, "");
                break;
            }
        }
    }
}
