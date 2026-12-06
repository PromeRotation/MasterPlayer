using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // Analysis / AnalysisRadiance / TargetedLight
    private readonly float[] lalaAnalysisSafeDir = new float[4];
    private readonly List<BozjaActor> lalaGlobes = [];
    private bool lalaTargetedActive;
    private readonly int[] lalaTargetedRotCount = new int[4];
    private readonly float[] lalaTargetedRot = new float[4];
    private readonly float[] lalaTargetedSafeDir = new float[4];
    private DateTime lalaTargetedActivation;

    // ArcaneArray / ArcanePlot shared square grid tracking per active rule
    private readonly List<Vector3> lalaArraySafeCenters = [];
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen)> lalaArrayAoes = [];
    private readonly List<Vector3> lalaPlotSafeCenters = [];
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen)> lalaPlotAoes = [];
    private readonly HashSet<ulong> lalaSeenArrows = [];

    // PlanarTactics & PlanarTacticsForcedMarch
    private struct LalaPlanarPlayer
    {
        internal int SubtractiveStacks;
        internal bool StackTarget;
        internal Vector3[]? StartingOffsets;
    }
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> lalaPlanarMines = [];
    private readonly LalaPlanarPlayer[] lalaPlanarPlayers = new LalaPlanarPlayer[4];
    private readonly int[] lalaPlanarRotCount = new int[4];
    private readonly float[] lalaPlanarRot = new float[4];
    private DateTime lalaPlanarMarchPendingAct;
    private readonly List<(float Dir, float Duration, DateTime Activation)>[] lalaPlanarPendingMoves = [[], [], [], []];
    private readonly DateTime[] lalaPlanarForcedEnd = new DateTime[4];
    private int lalaPlanarNumActiveMarches;

    // SymmetricSurge
    private readonly List<BozjaActor> lalaSurgeStacks = [];
    private DateTime lalaSurgeActivation;

    // SpatialTactics
    private readonly List<BozjaActor> lalaFonts = [];
    private readonly int[] lalaSpatialRemaining = new int[4];

    // ArcanePoint
    private int lalaArcanePointCasts;

    // ExplosiveTheorem
    private readonly List<(BozjaActor Caster, BozjaActor Target, DateTime Activation, long Gen)> lalaExplosiveSpreads = [];

    internal int LalaPlanarActiveForcedMarches => lalaPlanarNumActiveMarches;
    internal bool LalaSymmetricSurgeActive => lalaSurgeStacks.Count > 0;

    private static readonly GeometryTemplate LalaGridSquareShape = new RectangleTemplate(8f, 8f);
    private static readonly GeometryTemplate LalaMineRectShape = RayRectangleTemplate.Symmetric(8f, 8f);
    private static readonly DungeonCrossTemplate LalaSpatialCrossShape = new(50f, 4f);

    private void ResetC032LalaState()
    {
        Array.Clear(lalaAnalysisSafeDir);
        lalaGlobes.Clear();
        lalaTargetedActive = false;
        Array.Clear(lalaTargetedRotCount);
        Array.Clear(lalaTargetedRot);
        Array.Clear(lalaTargetedSafeDir);
        lalaTargetedActivation = default;
        lalaArraySafeCenters.Clear();
        lalaArrayAoes.Clear();
        lalaPlotSafeCenters.Clear();
        lalaPlotAoes.Clear();
        lalaSeenArrows.Clear();
        lalaPlanarMines.Clear();
        Array.Clear(lalaPlanarPlayers);
        Array.Clear(lalaPlanarRotCount);
        Array.Clear(lalaPlanarRot);
        lalaPlanarMarchPendingAct = default;
        foreach (var l in lalaPlanarPendingMoves) l.Clear();
        Array.Clear(lalaPlanarForcedEnd);
        lalaPlanarNumActiveMarches = 0;
        lalaSurgeStacks.Clear();
        lalaSurgeActivation = default;
        lalaFonts.Clear();
        Array.Clear(lalaSpatialRemaining);
        lalaArcanePointCasts = 0;
        lalaExplosiveSpreads.Clear();
    }

    private static void InitLalaSafeCenters(List<Vector3> list, Vector3 center)
    {
        list.Clear();
        for (var z = -16; z <= 16; z += 8)
            for (var x = -16; x <= 16; x += 8)
                list.Add(new(center.X + x, 0f, center.Z + z));
    }

    private void OnEnterC032LalaRule(string component)
    {
        switch (component)
        {
            case "Analysis":
                Array.Clear(lalaAnalysisSafeDir);
                break;
            case "AnalysisRadiance":
                lalaGlobes.Clear();
                break;
            case "TargetedLight":
                lalaTargetedActive = false;
                Array.Clear(lalaTargetedRotCount);
                Array.Clear(lalaTargetedRot);
                Array.Clear(lalaTargetedSafeDir);
                lalaTargetedActivation = default;
                break;
            case "ArcaneArray":
                InitLalaSafeCenters(lalaArraySafeCenters, Center);
                lalaArrayAoes.Clear();
                break;
            case "ArcanePlot":
                InitLalaSafeCenters(lalaPlotSafeCenters, Center);
                lalaPlotAoes.Clear();
                break;
            case "PlanarTactics":
                lalaPlanarMines.Clear();
                Array.Clear(lalaPlanarPlayers);
                break;
            case "PlanarTacticsForcedMarch":
                Array.Clear(lalaPlanarRotCount);
                Array.Clear(lalaPlanarRot);
                lalaPlanarMarchPendingAct = default;
                foreach (var l in lalaPlanarPendingMoves) l.Clear();
                Array.Clear(lalaPlanarForcedEnd);
                lalaPlanarNumActiveMarches = 0;
                break;
            case "SymmetricSurge":
                lalaSurgeStacks.Clear();
                lalaSurgeActivation = default;
                break;
            case "SpatialTactics":
                lalaFonts.Clear();
                Array.Clear(lalaSpatialRemaining);
                break;
            case "ArcanePoint":
                lalaArcanePointCasts = 0;
                break;
            case "ExplosiveTheorem":
                lalaExplosiveSpreads.Clear();
                break;
        }
    }

    private void OnExitC032LalaRule(string component) => OnEnterC032LalaRule(component);

    internal void ActivateC032LalaTargetedLight() => lalaTargetedActive = true;

    private static Vector3 OrthoL(Vector3 v) => new(v.Z, 0f, -v.X);
    private static Vector3 OrthoR(Vector3 v) => new(-v.Z, 0f, v.X);

    private void AddLalaArrayAoe(Vector3 pos, DateTime activation)
    {
        lalaArrayAoes.Add((pos with { Y = 0 }, activation, ++serial));
        lalaArraySafeCenters.RemoveAll(c => DungeonSourceGeometry.Contains(LalaGridSquareShape, pos, 0f, c));
    }

    private void AddLalaPlotAoe(Vector3 pos, DateTime activation)
    {
        lalaPlotAoes.Add((pos with { Y = 0 }, activation, ++serial));
        lalaPlotSafeCenters.RemoveAll(c => DungeonSourceGeometry.Contains(LalaGridSquareShape, pos, 0f, c));
    }

    private static void SortLalaAoeList(List<(Vector3 Origin, DateTime Activation, long Gen)> list)
    {
        if (list.Count <= 1)
            return;
        var arr = list.ToArray();
        SortActivations(arr, 0, arr.Length - 1, a => a.Activation);
        list.Clear();
        list.AddRange(arr);
    }

    private void C032LalaCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        var oid = actor.Actor.Oid;
        if (oid is 0x1EB941u or 0x1EB942u)
        {
            if (oid == 0x1EB941u && (singleRule == null || singleRule.Component == "ArcaneArray") && C03AaiHas("ArcaneArray")
                && lalaSeenArrows.Add(actor.Actor.Id))
            {
                var act = Now.AddSeconds(4.6d);
                var pos = actor.Actor.Position with { Y = 0 };
                var (sin, cos) = MathF.SinCos(actor.Actor.Rotation);
                var offset = new Vector3(8f * sin, 0f, 8f * cos);
                for (var i = 0; i < 5; ++i)
                {
                    AddLalaArrayAoe(pos, act);
                    act = act.AddSeconds(1.2d);
                    pos += offset;
                }
                pos -= offset;
                var oL = OrthoL(offset);
                pos += Arena.Contains(pos + oL, 0f) ? oL : OrthoR(offset);
                for (var i = 0; i < 5; ++i)
                {
                    AddLalaArrayAoe(pos, act);
                    act = act.AddSeconds(1.2d);
                    pos -= offset;
                }
                if (lalaArrayAoes.Count > 10)
                    SortLalaAoeList(lalaArrayAoes);
            }
            else if ((singleRule == null || singleRule.Component == "ArcanePlot") && C03AaiHas("ArcanePlot")
                && lalaSeenArrows.Add(actor.Actor.Id))
            {
                var preAdvance = oid == 0x1EB942u;
                var act = Now.AddSeconds(preAdvance ? 8.2d : 4.6d);
                var pos = actor.Actor.Position with { Y = 0 };
                var (sin, cos) = MathF.SinCos(actor.Actor.Rotation);
                var offset = new Vector3(8f * sin, 0f, 8f * cos);
                if (preAdvance)
                    pos += offset;
                do
                {
                    AddLalaPlotAoe(pos, act);
                    act = act.AddSeconds(1.2d);
                    pos += offset;
                } while (Arena.Contains(pos, 0f));
                SortLalaAoeList(lalaPlotAoes);
            }
        }
        else if (oid is 0x4040u or 0x40DEu && (singleRule == null || singleRule.Component == "AnalysisRadiance") && C03AaiHas("AnalysisRadiance"))
        {
            if (!lalaGlobes.Contains(actor))
                lalaGlobes.Add(actor);
        }
        else if (oid is 0x403Fu or 0x40DDu && (singleRule == null || singleRule.Component == "SpatialTactics") && C03AaiHas("SpatialTactics"))
        {
            if (!lalaFonts.Contains(actor))
                lalaFonts.Add(actor);
        }
    }

    private void C032LalaStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        var slot = ViewerSlot(actor);
        if (slot is < 0 or >= 4)
            return;

        if (!gain)
        {
            if ((singleRule == null || singleRule.Component == "SpatialTactics") && C03AaiHas("SpatialTactics") && status.Id == 3725u)
                lalaSpatialRemaining[slot] = 0;
            if ((singleRule == null || singleRule.Component == "PlanarTacticsForcedMarch") && C03AaiHas("PlanarTacticsForcedMarch") && status.Id == 3719u)
            {
                lalaPlanarForcedEnd[slot] = default;
                --lalaPlanarNumActiveMarches;
            }
            return;
        }

        if ((singleRule == null || singleRule.Component == "Analysis") && C03AaiHas("Analysis"))
        {
            float? off = status.Id switch
            {
                3726u => 0f,
                3727u => MathF.PI,
                3728u => 90f * MathConstants.DegToRad,
                3729u => -90f * MathConstants.DegToRad,
                _ => null,
            };
            if (off != null)
                lalaAnalysisSafeDir[slot] = off.Value;
        }
        if ((singleRule == null || singleRule.Component == "TargetedLight") && C03AaiHas("TargetedLight"))
        {
            var count = status.Id switch
            {
                3721u => -1,
                3790u => 1,
                _ => 0,
            };
            if (count != 0)
                lalaTargetedRotCount[slot] = count;
        }
        if ((singleRule == null || singleRule.Component == "PlanarTactics") && C03AaiHas("PlanarTactics"))
        {
            if (status.Id == 3724u)
                lalaPlanarPlayers[slot].SubtractiveStacks = status.Param;
            else if (status.Id == 3723u)
                lalaPlanarPlayers[slot].StackTarget = true;
        }
        if ((singleRule == null || singleRule.Component == "PlanarTacticsForcedMarch") && C03AaiHas("PlanarTacticsForcedMarch"))
        {
            if (status.Id is 3721u or 3790u)
            {
                lalaPlanarMarchPendingAct = status.ExpiresAt;
                lalaPlanarRotCount[slot] = status.Id == 3721u ? -1 : 1;
            }
            else if (status.Id == 3719u)
            {
                lalaPlanarPendingMoves[slot].Clear();
                lalaPlanarForcedEnd[slot] = status.ExpiresAt;
                ++lalaPlanarNumActiveMarches;
            }
        }
        if ((singleRule == null || singleRule.Component == "SymmetricSurge") && C03AaiHas("SymmetricSurge") && status.Id == 3723u)
        {
            if (!lalaSurgeStacks.Contains(actor))
                lalaSurgeStacks.Add(actor);
            lalaSurgeActivation = status.ExpiresAt;
        }
        if ((singleRule == null || singleRule.Component == "SpatialTactics") && C03AaiHas("SpatialTactics") && status.Id == 3725u)
            lalaSpatialRemaining[slot] = status.Param;
    }

    private void C032LalaIcon(BozjaActor actor, uint icon, ulong target)
    {
        var rot = icon switch
        {
            493u => -90f * MathConstants.DegToRad,
            494u => 90f * MathConstants.DegToRad,
            _ => 0f,
        };
        if (rot == 0f || ViewerSlot(actor) is not (>= 0 and < 4))
            return;
        var slot = ViewerSlot(actor);
        if (C03AaiHas("TargetedLight"))
        {
            lalaTargetedRot[slot] = rot * lalaTargetedRotCount[slot];
            lalaTargetedSafeDir[slot] = lalaAnalysisSafeDir[slot] + lalaTargetedRot[slot];
        }
        if (C03AaiHas("PlanarTacticsForcedMarch"))
        {
            lalaPlanarRot[slot] = rot * lalaPlanarRotCount[slot];
            lalaPlanarPendingMoves[slot].Add((lalaPlanarRot[slot], 6f, lalaPlanarMarchPendingAct));
            lalaPlanarPendingMoves[slot].Sort((a, b) => a.Activation.CompareTo(b.Activation));
        }
    }

    private bool StartC032Lala(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (C03AaiCanonical(rule.Component))
        {
            case "TargetedLight":
                if (aid is 36063u or 36065u)
                    lalaTargetedActivation = Activation(actor);
                return true;
            case "PlanarTactics":
                if (aid is 34970u or 35825u)
                {
                    lalaPlanarMines.Add((cast.Location with { Y = 0 }, cast.Rotation ?? 0f, Activation(actor), ++serial));
                    if (lalaPlanarMines.Count == 8)
                        InitLalaPlanarSafespots();
                }
                return true;
            case "ExplosiveTheorem":
                if (aid is 34984u or 35839u && Actors.TryGetValue(cast.TargetId, out var target))
                    lalaExplosiveSpreads.Add((actor, target, Activation(actor), ++serial));
                return true;
        }
        return false;
    }

    private void InitLalaPlanarSafespots()
    {
        Vector3 safeCornerOffset = default;
        for (var i = 0; i < lalaPlanarMines.Count; ++i)
            safeCornerOffset -= lalaPlanarMines[i].Origin + new Vector3(0f, 0f, 4f) - Center;
        var relSouth = (safeCornerOffset + OrthoL(safeCornerOffset)) * (1f / 16f);
        var relWest = OrthoR(relSouth);
        var off1 = 5f * relSouth + 13f * relWest;
        var off2a = 3f * relSouth + 13f * relWest;
        var off2b = -8f * relSouth + 16f * relWest;
        var off3 = 13f * relSouth - 8f * relWest;
        var sumStacks = 0;
        for (var i = 0; i < 4; ++i)
            if (lalaPlanarPlayers[i].StackTarget)
                sumStacks += lalaPlanarPlayers[i].SubtractiveStacks;
        for (var i = 0; i < 4; ++i)
        {
            lalaPlanarPlayers[i].StartingOffsets = (lalaPlanarPlayers[i].SubtractiveStacks, sumStacks) switch
            {
                (1, _) => [off1],
                (2, 3) => [lalaPlanarPlayers[i].StackTarget ? off2b : off2a],
                (2, 4) => [off2a, off2b],
                (2, 5) => [lalaPlanarPlayers[i].StackTarget ? off2a : off2b],
                (3, _) => [off3],
                _ => null,
            };
        }
    }

    private bool FinishC032Lala(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "TargetedLight":
                if (spell.ActionId is 36063u or 36065u)
                    c03AaiCounts["TargetedLight"] = C03AaiCount("TargetedLight") + 1;
                return true;
            case "ExplosiveTheorem":
                if (spell.ActionId is 34984u or 35839u)
                    lalaExplosiveSpreads.RemoveAll(s => ReferenceEquals(s.Caster, actor));
                return true;
        }
        return false;
    }

    private void C032LalaEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C03AaiHas("ArcaneArray") && action is 34961u or 34962u or 35816u or 35817u)
            c03AaiCounts["ArcaneArray"] = C03AaiCount("ArcaneArray") + 1;
        else if (C03AaiHas("ArcanePlot") && action is 34961u or 34962u or 35816u or 35817u)
            c03AaiCounts["ArcanePlot"] = C03AaiCount("ArcanePlot") + 1;

        if (C03AaiHas("AnalysisRadiance") && action is 34964u or 35819u)
        {
            c03AaiCounts["AnalysisRadiance"] = C03AaiCount("AnalysisRadiance") + 1;
            lalaGlobes.Remove(caster);
        }

        if (C03AaiHas("SymmetricSurge") && action is 34974u or 35829u)
            lalaSurgeStacks.Clear();

        if (C03AaiHas("SpatialTactics"))
        {
            if (action is 36127u or 36128u)
                c03AaiCounts["SpatialTactics"] = C03AaiCount("SpatialTactics") + 1;
            else if (action is 34963u or 35818u)
            {
                lalaFonts.Remove(caster);
                c03AaiCounts["SpatialTactics"] = C03AaiCount("SpatialTactics") + 1;
            }
        }

        if (C03AaiHas("ArcanePoint") && action is 34982u or 35837u)
        {
            lalaArcanePointCasts++;
            c03AaiCounts["ArcanePoint"] = lalaArcanePointCasts;
            if (C03AaiHas("ArcanePlot"))
                AddLalaPlotAoe(caster.Actor.Position, default);
        }
    }

    private DateTime LalaGlobeActivation(BozjaActor globe)
    {
        foreach (var aoe in lalaArrayAoes)
            if (DungeonSourceGeometry.Contains(LalaGridSquareShape, aoe.Origin, 0f, globe.Actor.Position))
                return aoe.Activation.AddSeconds(0.2d);
        return default(DateTime).AddSeconds(0.2d);
    }

    private DateTime LalaFontActivation(BozjaActor font)
    {
        foreach (var aoe in lalaArrayAoes)
            if (DungeonSourceGeometry.Contains(LalaGridSquareShape, aoe.Origin, 0f, font.Actor.Position))
                return aoe.Activation.AddSeconds(0.2d);
        return default(DateTime).AddSeconds(0.2d);
    }

    private (BozjaActor? Actor, DateTime Activation) LalaNextGlobe()
    {
        BozjaActor? best = null;
        var bestAct = DateTime.MaxValue;
        foreach (var g in lalaGlobes)
        {
            var act = LalaGlobeActivation(g);
            if (best == null || act < bestAct)
            {
                best = g;
                bestAct = act;
            }
        }
        return (best, best == null ? default : bestAct);
    }

    private IEnumerable<BozjaEye> C032LalaEyes(BozjaActor viewer)
    {
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 4)
            yield break;
        if (C03AaiHas("AnalysisRadiance") && C03AaiHas("Analysis"))
        {
            var (globe, act) = LalaNextGlobe();
            if (globe != null && act != default)
                yield return new(-802100 - globe.BirthOrder, globe.Actor.Position, act, true,
                    globe.Actor.Id, lalaAnalysisSafeDir[slot], true, Rule: C03AaiRule("AnalysisRadiance"));
        }
        if (C03AaiHas("TargetedLight") && lalaTargetedActive)
        {
            yield return new(-802200, Center, lalaTargetedActivation, true,
                0, lalaTargetedSafeDir[slot], true, Rule: C03AaiRule("TargetedLight"));
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Rotation)> C032LalaMarchMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiLala || !Active || rule.Component != "PlanarTacticsForcedMarch")
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 4)
            yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        var dir = viewer.Actor.Rotation;
        if (lalaPlanarForcedEnd[slot] > Now)
        {
            var dist = 4f * (float)(lalaPlanarForcedEnd[slot] - Now).TotalSeconds;
            var (sin, cos) = MathF.SinCos(dir);
            var to = new Vector3(from.X + dist * sin, 0f, from.Z + dist * cos);
            yield return (from, to, dir);
            from = to;
        }
        foreach (var m in lalaPlanarPendingMoves[slot])
        {
            dir += m.Dir;
            var dist = 4f * m.Duration;
            var (sin, cos) = MathF.SinCos(dir);
            var to = new Vector3(from.X + dist * sin, 0f, from.Z + dist * cos);
            yield return (from, to, dir);
            from = to;
        }
    }

    internal IEnumerable<Vector3> C032LalaPlanarSafeSpots(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiLala || !Active || rule.Component != "PlanarTactics")
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 4 || lalaPlanarPlayers[slot].StartingOffsets is not { } offs)
            yield break;
        foreach (var off in offs)
            yield return Center + off;
    }

    internal Vector3? C032LalaArcanePointSafeSpot(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiLala || !Active || rule.Component != "ArcanePoint" || lalaArcanePointCasts > 0 || lalaPlotSafeCenters.Count == 0)
            return null;
        return LalaCurrentSafeSpot(viewer.Actor.Position);
    }

    private Vector3? LalaCurrentSafeSpot(Vector3 pos)
    {
        foreach (var c in lalaPlotSafeCenters)
            if (DungeonSourceGeometry.Contains(LalaGridSquareShape, c, 0f, pos))
                return c;
        return null;
    }

    private List<(BozjaActor Font, DateTime Activation)> LalaNextFonts()
    {
        var list = new List<(BozjaActor, DateTime)>(lalaFonts.Count);
        foreach (var f in lalaFonts)
            list.Add((f, LalaFontActivation(f)));
        list.Sort((a, b) => a.Item2.CompareTo(b.Item2));
        return list;
    }

    private IEnumerable<BozjaAoe> C032LalaVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "ArcaneArray":
                foreach (var a in lalaArrayAoes)
                    yield return new(new BozjaCast(a.Gen, rule, Primary!, a.Origin, 0f, a.Activation)
                        { ShapeOverride = LalaGridSquareShape }, false);
                yield break;
            case "ArcanePlot":
                foreach (var a in lalaPlotAoes)
                    yield return new(new BozjaCast(a.Gen, rule, Primary!, a.Origin, 0f, a.Activation)
                        { ShapeOverride = LalaGridSquareShape }, false);
                yield break;
            case "PlanarTactics":
                foreach (var m in lalaPlanarMines)
                    yield return new(new BozjaCast(m.Gen, rule, Primary!, m.Origin, m.Rotation, m.Activation)
                        { ShapeOverride = LalaMineRectShape }, false);
                yield break;
            case "SpatialTactics" when viewer != null:
            {
                var slot = ViewerSlot(viewer);
                if (slot is < 0 or >= 4)
                    yield break;
                var wantMore = lalaSpatialRemaining[slot] > (C03AaiCount("SpatialTactics") == 0 ? 1 : 0);
                var fonts = LalaNextFonts();
                var max = Math.Min(2, fonts.Count);
                for (var i = 0; i < max; ++i)
                {
                    var f = fonts[i];
                    var fPos = f.Font.Actor.Position;
                    var fRot = f.Font.Actor.Rotation;
                    foreach (var p in lalaArraySafeCenters)
                        if (DungeonSourceGeometry.Contains(LalaSpatialCrossShape, fPos, fRot, p))
                            yield return new(new BozjaCast(-802300 - i * 100 - (int)((p.X - Center.X + 20f) * 10 + (p.Z - Center.Z + 20f)),
                                rule, Primary!, p, 0f, f.Activation)
                            { ShapeOverride = LalaGridSquareShape }, false, Risky: !wantMore, SafeColor: wantMore);
                }
                yield break;
            }
        }
    }

    private IEnumerable<BozjaHint> C032LalaHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = ViewerSlot(viewer);
        switch (C03AaiCanonical(rule.Component))
        {
            case "AnalysisRadiance":
                foreach (var eye in C032LalaEyes(viewer).Where(e => e.Rule == rule))
                    if (DistanceSquared(eye.Position, viewer.Actor.Position) <= eye.Range * eye.Range && EyeDanger(eye, viewer.Actor))
                    {
                        yield return new("Face the eye!");
                        yield break;
                    }
                break;
            case "TargetedLight":
                if (slot is >= 0 and < 4 && lalaTargetedRot[slot] != 0f)
                    yield return new($"Rotation: {(lalaTargetedRot[slot] < 0f ? "CW" : "CCW")}", false);
                foreach (var eye in C032LalaEyes(viewer).Where(e => e.Rule == rule))
                    if (DistanceSquared(eye.Position, viewer.Actor.Position) <= eye.Range * eye.Range && EyeDanger(eye, viewer.Actor))
                    {
                        yield return new("Face the eye!");
                        yield break;
                    }
                break;
            case "PlanarTacticsForcedMarch":
            {
                if (slot is >= 0 and < 4 && lalaPlanarRot[slot] != 0f)
                    yield return new($"Rotation: {(lalaPlanarRot[slot] < 0f ? "CW" : "CCW")}", false);
                Vector3? lastTo = null;
                foreach (var m in C032LalaMarchMovements(viewer, rule))
                    lastTo = m.To;
                if (lastTo is { } to && !Arena.Contains(to, 0f))
                    yield return new("Aim for safe spot!");
                break;
            }
            case "SymmetricSurge":
            {
                var stacks = lalaSurgeStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, [], 0f, stacks, 6f, 2, int.MaxValue))
                    yield return h;
                break;
            }
            case "SpatialTactics":
                if (slot is >= 0 and < 4 && lalaSpatialRemaining[slot] > 0)
                    yield return new($"Remaining stacks: {lalaSpatialRemaining[slot]}", false);
                break;
            case "ArcanePoint" when lalaArcanePointCasts == 0:
            {
                var spot = LalaCurrentSafeSpot(viewer.Actor.Position);
                if (spot != null && C03AaiLivingParty().Any(p => !ReferenceEquals(p, viewer) && LalaCurrentSafeSpot(p.Actor.Position) == spot))
                    yield return new("Spread on different squares!");
                break;
            }
            case "ExplosiveTheorem":
            {
                var casts = lalaExplosiveSpreads.Where(s => !s.Target.Actor.Dead)
                    .Select(s => new BozjaCast(s.Gen, rule, s.Caster, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target })
                    .ToArray();
                foreach (var h in UniformSpreadHints(viewer, casts, 8f))
                    yield return h;
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> C032LalaNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "ArcaneArray":
            case "ArcanePlot":
            case "PlanarTactics":
            case "SpatialTactics":
                foreach (var aoe in C032LalaVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c03aai/lala/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "SymmetricSurge":
            {
                var stacks = lalaSurgeStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var z in C02AmrStackSpreadNavigation(viewer, "c03aai/lala/surge", rule,
                    [], 0f, default, stacks, 6f, 2, int.MaxValue, lalaSurgeActivation))
                    yield return z;
                break;
            }
            case "ExplosiveTheorem":
            {
                var casts = lalaExplosiveSpreads.Where(s => !s.Target.Actor.Dead)
                    .Select(s => new BozjaCast(s.Gen, rule, s.Caster, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target })
                    .ToArray();
                foreach (var z in UniformSpreadNavigation(viewer, "c03aai/lala/explosive", rule, casts, 8f))
                    yield return z;
                break;
            }
        }
    }
}
