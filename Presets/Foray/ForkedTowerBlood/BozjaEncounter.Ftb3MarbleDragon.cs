using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate Ftb3ArenaDonut = new DonutTemplate(30f, 40f);
    private static readonly GeometryTemplate Ftb3MotionCone = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Ftb3BaitRect = RayRectangleTemplate.Symmetric(4f, 99f);
    private static readonly GeometryTemplate Ftb3BlizzCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Ftb3BlizzCross = new DungeonCrossTemplate(60f, 8f);
    private static readonly GeometryTemplate Ftb3BallBig = new CircleTemplate(8f);
    private static readonly GeometryTemplate Ftb3BallSmall = new CircleTemplate(4f);
    private static readonly GeometryTemplate Ftb3TwisterCircle = new CircleTemplate(5f);

    // ArenaChange
    private DateTime ftb3ArenaChangeAct;

    // Raidwides / SingleTarget / Enrage
    private DateTime ftb3StarAct;
    internal int ftb3StarCasts;
    internal DateTime ftb3RainAct;
    internal int ftb3RainCasts;
    private DateTime ftb3WitherAct;
    internal int ftb3WitherCasts;
    private DateTime ftb3WaterRwAct;
    internal int ftb3WaterRwCasts;
    private DateTime ftb3LegacyAct;
    internal int ftb3LegacyCasts;
    private readonly List<BozjaActor> ftb3DispelTargets = [];

    // DraconiformMotion + Bait
    private readonly List<(BozjaActor Source, Vector3 Origin, float RotRad, DateTime Act)> ftb3MotionAoes = [];
    internal int ftb3MotionCasts;
    internal bool ftb3MotionDanger;
    internal DateTime ftb3MotionBaitAct;

    // FrigidTwister + ImitationBlizzard + Towers + BallOfIce
    private BozjaActor? ftb3ReferenceIcewind;
    private bool ftb3BlizzPattern1;
    internal bool ftb3BlizzIsRain4;
    private bool ftb3BlizzAdded;
    internal bool ftb3BlizzShow;
    internal bool ftb3WickedWaterActive;
    private ulong ftb3WickedWaterMask;
    private ulong ftb3GelidGaolMask;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float RotRad, DateTime Act)> ftb3BlizzAoes = [];
    internal int ftb3BlizzCasts;
    private readonly List<FtbOpenWorldTower> ftb3Towers = [];
    internal int ftb3TowerCasts;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Radius, DateTime Act)> ftb3BallAoes = [];

    private void ClearFtb3()
    {
        ftb3ArenaChangeAct = default;
        ftb3StarAct = default; ftb3StarCasts = 0;
        ftb3RainAct = default; ftb3RainCasts = 0;
        ftb3WitherAct = default; ftb3WitherCasts = 0;
        ftb3WaterRwAct = default; ftb3WaterRwCasts = 0;
        ftb3LegacyAct = default; ftb3LegacyCasts = 0;
        ftb3DispelTargets.Clear();
        ftb3MotionAoes.Clear(); ftb3MotionCasts = 0; ftb3MotionDanger = false;
        ftb3MotionBaitAct = default;
        ftb3ReferenceIcewind = null;
        ftb3BlizzPattern1 = false;
        ftb3BlizzIsRain4 = false;
        ftb3BlizzAdded = false;
        ftb3BlizzShow = false;
        ftb3WickedWaterActive = false;
        ftb3WickedWaterMask = 0;
        ftb3GelidGaolMask = 0;
        ftb3BlizzAoes.Clear(); ftb3BlizzCasts = 0;
        ftb3Towers.Clear(); ftb3TowerCasts = 0;
        ftb3BallAoes.Clear();
    }

    private void ClearFtb3Rule(string name)
    {
        switch (name)
        {
            case "ArenaChange": ftb3ArenaChangeAct = default; break;
            case "ImitationStar": ftb3StarAct = default; ftb3StarCasts = 0; break;
            case "ImitationRain": ftb3RainAct = default; ftb3RainCasts = 0; break;
            case "WitheringEternity": ftb3WitherAct = default; ftb3WitherCasts = 0; break;
            case "WickedWater": ftb3WaterRwAct = default; ftb3WaterRwCasts = 0; break;
            case "LifelessLegacy": ftb3LegacyAct = default; ftb3LegacyCasts = 0; break;
            case "VulnerabilityDown": ftb3DispelTargets.Clear(); break;
            case "DraconiformMotion": ftb3MotionAoes.Clear(); ftb3MotionCasts = 0; ftb3MotionDanger = false; break;
            case "DraconiformMotionBait": ftb3MotionBaitAct = default; break;
            case "ImitationBlizzard":
                ftb3BlizzAdded = false; ftb3BlizzShow = false; ftb3BlizzIsRain4 = false;
                ftb3WickedWaterActive = false; ftb3WickedWaterMask = 0; ftb3GelidGaolMask = 0;
                ftb3BlizzAoes.Clear(); ftb3BlizzCasts = 0;
                break;
            case "ImitationBlizzardTowers": ftb3Towers.Clear(); ftb3TowerCasts = 0; break;
            case "BallOfIce": ftb3BallAoes.Clear(); break;
        }
    }

    private void ReplayFtb3Rule(BozjaRule rule)
    {
        if (rule.Component == "ImitationBlizzard")
        {
            foreach (var a in Actors.Values)
                Ftb3ObserveBlizzardActor(a);
        }
        else if (rule.Component == "BallOfIce")
        {
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid is 0x1EBD52u or 0x1EBD53u or 0x1EBD54u)
                    Ftb3AddBallOfIce(a);
        }
    }

    private void UpdateFtb3()
    {
        if (FbHas("ImitationBlizzard") && !ftb3BlizzAdded && ftb3BlizzShow && ftb3ReferenceIcewind is { Destroyed: false } iw)
        {
            var move = (iw.Actor.Position - iw.PrevPosition) with { Y = 0f };
            if (move.LengthSquared() > 1e-5f)
            {
                var rel = (iw.Actor.Position - Center) with { Y = 0f };
                var orthoR = new Vector3(-rel.Z, 0f, rel.X);
                var isCCW = (orthoR.X * move.X + orthoR.Z * move.Z) < 0f;
                var rotCardinal1 = -0.003f * MathConstants.DegToRad;
                if (!ftb3BlizzIsRain4)
                {
                    Vector3[] positions =
                    [
                        new(-353f, 0f, 173f), new(-321f, 0f, 141f), new(-337f, 0f, 133f),
                        new(-337f, 0f, 181f), new(-321f, 0f, 173f), new(-353f, 0f, 141f), new(-337f, 0f, 157f)
                    ];
                    (GeometryTemplate[] shapes, int[] order, bool pat241) = (ftb3BlizzPattern1, isCCW) switch
                    {
                        (true, true) => (new GeometryTemplate[] { Ftb3BlizzCross, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross }, new int[] { 0, 1, 2, 3, 4, 5, 6 }, true),
                        (true, false) => (new GeometryTemplate[] { Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCross, Ftb3BlizzCross }, new int[] { 5, 4, 2, 3, 6, 0, 1 }, false),
                        (false, true) => (new GeometryTemplate[] { Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCross }, new int[] { 0, 1, 6, 2, 3, 4, 5 }, false),
                        (false, false) => (new GeometryTemplate[] { Ftb3BlizzCross, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross }, new int[] { 4, 5, 3, 2, 1, 0, 6 }, true),
                    };
                    var act = Now.AddSeconds(5.8d);
                    for (var i = 0; i < 7; ++i)
                    {
                        var delay = i switch
                        {
                            < 2 => 0d,
                            < 6 when pat241 => 4d,
                            < 5 => 4d,
                            _ => 8d,
                        };
                        ftb3BlizzAoes.Add((shapes[i], SbExQuantized(positions[order[i]]), rotCardinal1, act.AddSeconds(delay)));
                    }
                }
                else
                {
                    Vector3[] positions = [new(-337f, 0f, 179f), new(-337f, 0f, 135f), new(-359f, 0f, 157f), new(-315f, 0f, 157f)];
                    GeometryTemplate[] shapes = ftb3BlizzPattern1 == isCCW
                        ? [Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCross]
                        : [Ftb3BlizzCross, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle];
                    int[] order = isCCW ? [0, 1, 2, 3] : [2, 3, 0, 1];
                    var act = Now.AddSeconds(5.5d);
                    for (var i = 0; i < 4; ++i)
                        ftb3BlizzAoes.Add((shapes[i], SbExQuantized(positions[order[i]]), rotCardinal1, act.AddSeconds(i < 2 ? 0d : 10d)));
                }
                ftb3BlizzAdded = true;
            }
        }
    }

    private void Ftb3ObserveBlizzardActor(BozjaActor actor)
    {
        if (actor.Destroyed) return;
        if (actor.Actor.Oid == 0x3976u && ftb3ReferenceIcewind == null)
            ftb3ReferenceIcewind = actor;
        else if (actor.Actor.Oid == 0x1EBD53u
            && ((actor.Actor.Position.X == -321f && actor.Actor.Position.Z == 141f)
                || (actor.Actor.Position.X == -359f && actor.Actor.Position.Z == 157f)))
            ftb3BlizzPattern1 = true;
    }

    private void Ftb3AddBallOfIce(BozjaActor actor)
    {
        GeometryTemplate? shape = actor.Actor.Oid switch
        {
            0x1EBD52u or 0x1EBD53u => Ftb3BallBig,
            0x1EBD54u => Ftb3BallSmall,
            _ => null,
        };
        if (shape != null)
            ftb3BallAoes.Add((shape, SbExQuantized(actor.Actor.Position), MathF.Abs(shape == Ftb3BallBig ? 8f : 4f), Now.AddSeconds(12.6d)));
    }

    private void Ftb3ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x1EBD51u && FbHas("ArenaChange"))
        {
            Arena = ForkedBloodCatalog.Ftb3DefaultArena;
            Center = ForkedBloodCatalog.Ftb3QuantizedCenter;
            fbSampleRadius = 30f;
            ftb3ArenaChangeAct = default;
        }
        Ftb3ObserveBlizzardActor(actor);
        if (FbHas("BallOfIce")) Ftb3AddBallOfIce(actor);
    }

    private void Ftb3ActorDestroyed(BozjaActor actor)
    {
        if (ReferenceEquals(ftb3ReferenceIcewind, actor)) ftb3ReferenceIcewind = null;
        ftb3DispelTargets.Remove(actor);
    }

    private void Ftb3Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Wants(string c) => (onlyRule == null || onlyRule.Component == c) && FbHas(c);
        if (status.Id == 2198u && Wants("VulnerabilityDown"))
        {
            if (gain) { if (!ftb3DispelTargets.Contains(actor)) ftb3DispelTargets.Add(actor); }
            else ftb3DispelTargets.Remove(actor);
        }
        else if (status.Id is 4334u or 4335u && Wants("ImitationBlizzard"))
        {
            var slot = SbExSlot(actor);
            if (slot is < 0 or >= 64) return;
            var bit = 1UL << slot;
            if (status.Id == 4334u)
            {
                if (gain) { ftb3WickedWaterMask |= bit; ftb3WickedWaterActive = true; }
                else ftb3WickedWaterMask &= ~bit;
            }
            else
            {
                if (gain) ftb3GelidGaolMask |= bit;
                else ftb3GelidGaolMask &= ~bit;
            }
        }
    }

    private bool StartFtb3(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ArenaChange" when spell.ActionId == 30705u:
                ftb3ArenaChangeAct = FbCastFinish(actor, 2.3d);
                return true;
            case "ImitationStar" when spell.ActionId == 30705u:
                ftb3StarAct = FbCastFinish(actor, 1.9f);
                return true;
            case "WitheringEternity" when spell.ActionId == 30419u:
                ftb3WitherAct = FbCastFinish(actor, 2.6f);
                return true;
            case "WickedWater" when spell.ActionId == 30695u:
                ftb3WaterRwAct = FbCastFinish(actor, 2.7f);
                return true;
            case "LifelessLegacy" when spell.ActionId == 30616u:
                ftb3LegacyAct = FbCastFinish(actor, 1.8d);
                return true;
            case "DamageUp" when spell.ActionId == 37823u:
                return false;
            case "DraconiformMotion" when spell.ActionId is 30694u or 30693u:
                ftb3MotionAoes.Add((actor, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, FbCastFinish(actor)));
                return true;
            case "DraconiformMotionBait" when spell.ActionId == 30657u:
                ftb3MotionBaitAct = default;
                return true;
            case "ImitationIcicle":
                if (rule.Kind == BozjaRuleKind.Aoe) return false;
                goto case "ImitationBlizzard";
            case "FrigidDive":
                if (rule.Kind == BozjaRuleKind.Aoe) return false;
                goto case "ImitationBlizzard";
            case "ImitationBlizzard":
                if (spell.ActionId == 30694u) ftb3BlizzShow = true;
                else if (spell.ActionId == 37819u)
                {
                    var cross = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EBD53u);
                    if (cross != null)
                        ftb3BlizzAoes.Add((Ftb3BlizzCross, SbExQuantized(cross.Actor.Position), cross.Actor.Rotation, FbCastFinish(actor, 4.1d)));
                }
                else if (spell.ActionId == 30180u && actor.Actor.Position.Z == 161f)
                {
                    Vector3[] positions =
                    [
                        new(-343f, 0f, 141f), new(-319f, 0f, 173f), new(-331f, 0f, 173f), new(-331f, 0f, 141f),
                        new(-355f, 0f, 141f), new(-343f, 0f, 173f), new(-319f, 0f, 141f), new(-355f, 0f, 173f)
                    ];
                    (GeometryTemplate[] shapes, int[] order) = actor.Actor.Position.X switch
                    {
                        -319f => ([Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle], [0, 1, 2, 3, 4, 5, 6, 7]),
                        -331f => ([Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle], [2, 4, 1, 0, 5, 3, 7, 6]),
                        -343f => ([Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle], [5, 6, 2, 3, 7, 0, 1, 4]),
                        -355f => ([Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCross, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle, Ftb3BlizzCircle], [3, 7, 5, 0, 6, 2, 4, 1]),
                        _ => (Array.Empty<GeometryTemplate>(), Array.Empty<int>()),
                    };
                    var act = FbCastFinish(actor, 4.6d);
                    for (var i = 0; i < shapes.Length; ++i)
                    {
                        var delay = i switch { < 2 => 0d, < 5 => 1d, < 7 => 2d, _ => 3d };
                        ftb3BlizzAoes.Add((shapes[i], SbExQuantized(positions[order[i]]), -0.003f * MathConstants.DegToRad, act.AddSeconds(delay)));
                    }
                }
                return true;
            case "ImitationBlizzardTowers" when spell.ActionId == 37819u:
                var origin = spell.Location with { Y = 0f };
                var (sin, cos) = EwExDir(spell.Rotation ?? actor.Actor.Rotation);
                var act0 = FbCastFinish(actor, 4.1d);
                var act1 = act0.AddSeconds(4d);
                foreach (var tp in Actors.Values.OrderBy(a => a.BirthOrder))
                {
                    if (tp.Destroyed || tp.Actor.Oid != 0x1EBD54u) continue;
                    var q = SbExQuantized(tp.Actor.Position);
                    if (SbExRectCheck(tp.Actor.Position, origin, sin, cos, 60f, 0f, 10f))
                        ftb3Towers.Insert(0, new(q, 4f, 4, 8, null, act0));
                    else
                        ftb3Towers.Add(new(q, 4f, 4, 8, null, act1));
                }
                return true;
        }
        return true;
    }

    private bool FinishFtb3(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DamageUp" when spell.ActionId == 37823u:
                return false;
            case "DraconiformMotion" when spell.ActionId is 30694u or 30693u:
                ftb3MotionAoes.RemoveAll(m => ReferenceEquals(m.Source, actor));
                ++ftb3MotionCasts;
                return true;
            case "BallOfIce" when spell.ActionId is 42773u or 42774u:
                var pos = spell.Location with { Y = 0f };
                for (var i = 0; i < ftb3BallAoes.Count; ++i)
                {
                    if (DistanceSquared(ftb3BallAoes[i].Origin, pos) <= 1f)
                    {
                        ftb3BallAoes.RemoveAt(i);
                        break;
                    }
                }
                return true;
            case "ImitationBlizzard":
                if (spell.ActionId is 30210u or 30228u)
                {
                    ++ftb3BlizzCasts;
                    if (ftb3BlizzAoes.Count > 0) ftb3BlizzAoes.RemoveAt(0);
                }
                else if (spell.ActionId == 37819u)
                {
                    ftb3BlizzShow = true;
                }
                return true;
            case "ImitationBlizzardTowers":
                if (spell.ActionId == 30229u)
                {
                    ++ftb3TowerCasts;
                    if (ftb3Towers.Count > 0) ftb3Towers.RemoveAt(0);
                }
                else if (spell.ActionId == 30694u)
                {
                    var act = FbCastFinish(actor, 5.7d);
                    foreach (var tp in Actors.Values.OrderBy(a => a.BirthOrder))
                        if (!tp.Destroyed && tp.Actor.Oid == 0x1EBD54u)
                            ftb3Towers.Add(new(SbExQuantized(tp.Actor.Position), 4f, 4, 8, null, act));
                }
                return true;
        }
        return true;
    }

    private void Ftb3Effect(BozjaActor caster, uint action, ulong mainTarget, Vector3 position, ReadOnlySpan<ulong> targets)
    {
        if (FbHas("ImitationStar")) FtbRaidwideEffect(ref ftb3StarAct, ref ftb3StarCasts, action, 40652u);
        if (FbHas("ImitationRain")) FtbRaidwideEffect(ref ftb3RainAct, ref ftb3RainCasts, action, 30615u);
        if (FbHas("WitheringEternity")) FtbRaidwideEffect(ref ftb3WitherAct, ref ftb3WitherCasts, action, 30615u);
        if (FbHas("WickedWater")) FtbRaidwideEffect(ref ftb3WaterRwAct, ref ftb3WaterRwCasts, action, 30615u);
        if (FbHas("LifelessLegacy")) FtbRaidwideEffect(ref ftb3LegacyAct, ref ftb3LegacyCasts, action, 37818u);
    }

    private IEnumerable<FtbOpenWorldTower> Ftb3ActiveTowers()
    {
        if (ftb3Towers.Count == 0) yield break;
        var deadline = ftb3Towers[0].Activation.AddSeconds(1d);
        for (var i = 0; i < ftb3Towers.Count && ftb3Towers[i].Activation < deadline; ++i)
            yield return ftb3Towers[i];
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float RotRad, DateTime Act, bool Safe, bool Danger)> Ftb3VisibleBlizzard(BozjaActor viewer)
    {
        if (!ftb3BlizzShow || ftb3BlizzAoes.Count == 0)
            yield break;
        var slot = SbExSlot(viewer);
        var hasWicked = slot is >= 0 and < 64 && (ftb3WickedWaterMask & (1UL << slot)) != 0;
        var act0 = ftb3BlizzAoes[0].Act;
        var actLast = ftb3BlizzAoes[^1].Act;
        var deadline1 = act0.AddSeconds(5d);
        var deadline2 = act0.AddSeconds(1d);
        for (var i = 0; i < ftb3BlizzAoes.Count; ++i)
        {
            var cur = ftb3BlizzAoes[i];
            if (cur.Act >= deadline1) break;
            var soon = !ftb3BlizzIsRain4 && cur.Act < deadline2;
            var safe = soon && hasWicked;
            var danger = soon && !hasWicked && cur.Act != actLast;
            yield return (cur.Shape, cur.Origin, cur.RotRad, cur.Act, safe, danger);
        }
    }

    private IEnumerable<BozjaAoe> Ftb3Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChange" when ftb3ArenaChangeAct != default:
                yield return new(SbExMakeCast(rule, Primary!, Ftb3ArenaDonut, ForkedBloodCatalog.Ftb3Center, 0f, ftb3ArenaChangeAct), false);
                break;
            case "DraconiformMotion":
                foreach (var m in ftb3MotionAoes)
                    yield return new(SbExMakeCast(rule, m.Source, Ftb3MotionCone, m.Origin, m.RotRad, m.Act), ftb3MotionDanger);
                break;
            case "DraconiformMotionBait" when ftb3MotionBaitAct != default && Primary != null:
                var pos = Primary.Actor.Position with { Y = 0f };
                var dz = new Vector3(0f, 0f, 7.6f);
                yield return new(SbExMakeCast(rule, Primary, Ftb3BaitRect, pos + dz, 0f, ftb3MotionBaitAct), false, SafeColor: true);
                yield return new(SbExMakeCast(rule, Primary, Ftb3BaitRect, pos - dz, MathF.PI, ftb3MotionBaitAct), false, SafeColor: true);
                break;
            case "FrigidTwister":
                foreach (var vz in Actors.Values.OrderBy(a => a.BirthOrder))
                {
                    if (vz.Destroyed || vz.Actor.Oid != 0x3976u) continue;
                    var vpos = vz.Actor.Position with { Y = 0f };
                    var q = SbExQuantized(vz.Actor.Position);
                    var move = (vz.Actor.Position - vz.PrevPosition) with { Y = 0f };
                    if (move == default)
                        yield return new(SbExMakeCast(rule, vz, Ftb3TwisterCircle, q, 0f, default), false);
                    else
                    {
                        var dir = vpos - Center;
                        var rot = vz.Actor.Rotation;
                        var (sin, cos) = EwExDir(rot);
                        var orthoR = new Vector3(-cos, 0f, sin);
                        var ccw = (orthoR.X * dir.X + orthoR.Z * dir.Z) < 0f;
                        yield return new(SbExMakeCast(rule, vz, new JeunoArcCapsuleTemplate(q, Center, (ccw ? -25f : 25f) * MathConstants.DegToRad, 5f), q, 0f, default), false);
                    }
                }
                break;
            case "ImitationBlizzard":
                foreach (var b in Ftb3VisibleBlizzard(viewer))
                    yield return new(SbExMakeCast(rule, Primary!, b.Shape, b.Origin, b.RotRad, b.Act), b.Danger, SafeColor: b.Safe);
                break;
            case "BallOfIce":
                foreach (var ball in ftb3BallAoes)
                    yield return new(SbExMakeCast(rule, Primary!, ball.Shape, ball.Origin, 0f, ball.Act), false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ftb3ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "ImitationBlizzardTowers")
            foreach (var o in FtbOpenWorldTowerOutlines(viewer, rule, Ftb3ActiveTowers())) yield return o;
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Ftb3ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<BozjaHint> Ftb3Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DraconiformMotionBait" when ftb3MotionBaitAct != default && Primary != null:
                var pos = Primary.Actor.Position with { Y = 0f };
                var dz = new Vector3(0f, 0f, 7.6f);
                var insideBait = SbExRectCheck(viewer.Actor.Position, pos + dz, 0f, 1f, 99f, 0f, 2f)
                    || SbExRectCheck(viewer.Actor.Position, pos - dz, 0f, -1f, 99f, 0f, 2f);
                yield return new("Bait the cone AOEs!", !insideBait);
                break;
            case "ImitationBlizzard":
                if (slot is >= 0 and < 64 && (ftb3GelidGaolMask & (1UL << slot)) != 0)
                    yield break;
                var aoes = Ftb3VisibleBlizzard(viewer).ToArray();
                if (slot is >= 0 and < 64 && (ftb3WickedWaterMask & (1UL << slot)) != 0)
                {
                    if (aoes.Length > 0)
                    {
                        var inside = false;
                        foreach (var a in aoes)
                            if (SbExMakeCast(rule, Primary!, a.Shape, a.Origin, a.RotRad, a.Act).Contains(viewer.Actor.Position)) { inside = true; break; }
                        yield return new("Get hit by an ice AOE!", !inside);
                    }
                }
                else
                {
                    foreach (var a in aoes)
                        if (SbExMakeCast(rule, Primary!, a.Shape, a.Origin, a.RotRad, a.Act).Contains(viewer.Actor.Position))
                        {
                            yield return new("GTFO from aoe!", true);
                            break;
                        }
                }
                break;
            case "ImitationBlizzardTowers":
                foreach (var h in FtbOpenWorldTowerHints(viewer, Ftb3ActiveTowers())) yield return h;
                break;
            case "VulnerabilityDown" when ftb3DispelTargets.Count > 0:
                yield return new($"Dispel {ftb3DispelTargets[0].Actor.Name}!", true);
                break;
        }
    }

    private IEnumerable<string> Ftb3GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ImitationStar" when ftb3StarAct != default: yield return "Raidwide"; break;
            case "ImitationRain" when ftb3RainAct != default: yield return "Raidwide"; break;
            case "WitheringEternity" when ftb3WitherAct != default: yield return "Raidwide"; break;
            case "WickedWater" when ftb3WaterRwAct != default: yield return "Raidwide"; break;
            case "LifelessLegacy" when ftb3LegacyAct != default && Primary?.Cast is { } cast
                && Total(cast) - Primary.Elapsed < 6f:
                yield return "Raidwide";
                break;
        }
    }

    private IEnumerable<BozjaZone> Ftb3Navigation(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "ArenaChange" when ftb3ArenaChangeAct != default:
                yield return new("fb/ArenaChange", rule.Component, ftb3ArenaChangeAct, Ftb3ArenaDonut, ForkedBloodCatalog.Ftb3Center, 0f);
                break;
            case "DraconiformMotion":
                for (var i = 0; i < ftb3MotionAoes.Count; ++i)
                {
                    var m = ftb3MotionAoes[i];
                    yield return new($"fb/DraconiformMotion/{i}", rule.Component, m.Act, Ftb3MotionCone, m.Origin, m.RotRad);
                }
                break;
            case "DraconiformMotionBait" when ftb3MotionBaitAct != default && Primary != null:
                var pos = Primary.Actor.Position with { Y = 0f };
                var dz = new Vector3(0f, 0f, 7.6f);
                var (sin180, cos180) = EwExDir(180f * MathConstants.DegToRad);
                var inv1 = new SbExInvertedRectSdfTemplate(pos + dz, 0f, 1f, 99f, 0f, 2f);
                var inv2 = new SbExInvertedRectSdfTemplate(pos - dz, sin180, cos180, 99f, 0f, 2f);
                yield return new("fb/DraconiformMotionBait", rule.Component, ftb3MotionBaitAct,
                    new SbExIntersectionSdfTemplate([inv1, inv2]), pos, 0f);
                break;
            case "FrigidTwister":
                var fut11 = Now.AddSeconds(1.1d);
                var fut30 = Now.AddSeconds(3d);
                var idx = 0;
                foreach (var vz in Actors.Values.OrderBy(a => a.BirthOrder))
                {
                    if (vz.Destroyed || vz.Actor.Oid != 0x3976u) continue;
                    var vpos = vz.Actor.Position with { Y = 0f };
                    var q = SbExQuantized(vz.Actor.Position);
                    var move = (vz.Actor.Position - vz.PrevPosition) with { Y = 0f };
                    var mov = move != default;
                    if (mov)
                    {
                        var dir = vpos - Center;
                        var (sin, cos) = EwExDir(vz.Actor.Rotation);
                        var orthoR = new Vector3(-cos, 0f, sin);
                        var mult = (orthoR.X * dir.X + orthoR.Z * dir.Z) < 0f ? -1f : 1f;
                        yield return new($"fb/FrigidTwister/a15/{idx}", rule.Component, fut11, new JeunoArcCapsuleTemplate(vpos, Center, mult * 15f * MathConstants.DegToRad, 5f), vpos, 0f);
                        yield return new($"fb/FrigidTwister/a25/{idx}", rule.Component, fut30, new JeunoArcCapsuleTemplate(vpos, Center, mult * 25f * MathConstants.DegToRad, 5f), vpos, 0f);
                        yield return new($"fb/FrigidTwister/a35/{idx}", rule.Component, DateTime.MaxValue, new JeunoArcCapsuleTemplate(vpos, Center, mult * 35f * MathConstants.DegToRad, 5f), vpos, 0f);
                    }
                    yield return new($"fb/FrigidTwister/obs/{idx}", rule.Component, default, new CircleTemplate(mov ? 5f : 6f), q, 0f, Obstacle: true);
                    ++idx;
                }
                break;
            case "ImitationBlizzard":
                if (slot is >= 0 and < 64 && (ftb3GelidGaolMask & (1UL << slot)) != 0)
                    yield break;
                var aoes = Ftb3VisibleBlizzard(viewer).ToArray();
                if (slot is >= 0 and < 64 && (ftb3WickedWaterMask & (1UL << slot)) != 0)
                {
                    var safes = aoes.Where(a => a.Safe).ToArray();
                    if (safes.Length > 0)
                    {
                        var invs = new ISbExDistanceTemplate[safes.Length];
                        for (var i = 0; i < safes.Length; ++i)
                        {
                            var s = safes[i];
                            invs[i] = ReferenceEquals(s.Shape, Ftb3BlizzCircle)
                                ? new SbExInvertedCircleSdfTemplate(s.Origin, 20f)
                                : new SbExInvertedCrossSdfTemplate(s.Origin, s.RotRad, 60f, 8f);
                        }
                        yield return new("fb/ImitationBlizzard/soak", rule.Component, aoes[0].Act,
                            invs.Length == 1 ? (GeometryTemplate)invs[0] : new SbExIntersectionSdfTemplate(invs),
                            safes[0].Origin, 0f);
                    }
                }
                else
                {
                    for (var i = 0; i < aoes.Length; ++i)
                    {
                        var a = aoes[i];
                        yield return new($"fb/ImitationBlizzard/avoid/{i}", rule.Component, a.Act, a.Shape, a.Origin, a.RotRad);
                    }
                }
                break;
            case "ImitationBlizzardTowers":
                foreach (var z in FtbOpenWorldTowerNavigation(viewer, rule, Ftb3ActiveTowers(), "fb/ImitationBlizzardTowers")) yield return z;
                break;
            case "BallOfIce":
                for (var i = 0; i < ftb3BallAoes.Count; ++i)
                    yield return new($"fb/BallOfIce/{i}", rule.Component, ftb3BallAoes[i].Act, ftb3BallAoes[i].Shape, ftb3BallAoes[i].Origin, 0f);
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ftb3Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ImitationStar" when ftb3StarAct != default: yield return new(PartyMask(_ => true), ftb3StarAct, "Raidwide"); break;
            case "ImitationRain" when ftb3RainAct != default: yield return new(PartyMask(_ => true), ftb3RainAct, "Raidwide"); break;
            case "WitheringEternity" when ftb3WitherAct != default: yield return new(PartyMask(_ => true), ftb3WitherAct, "Raidwide"); break;
            case "WickedWater" when ftb3WaterRwAct != default: yield return new(PartyMask(_ => true), ftb3WaterRwAct, "Raidwide"); break;
            case "LifelessLegacy" when ftb3LegacyAct != default: yield return new(PartyMask(_ => true), ftb3LegacyAct, "Raidwide"); break;
            case "ImitationBlizzardTowers":
                foreach (var d in FtbOpenWorldTowerDamage(Ftb3ActiveTowers().ToArray())) yield return d;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Ftb3DrawEnemies()
    {
        if (Primary != null && !Primary.Actor.Statuses.Any(s => s.Id == 4410u))
            yield return (Primary, false, false);
    }

    private int? Ftb3TargetPriority(ReplayActorState actor)
    {
        if (FbHas("GelidGaol") && actor.Oid == 0x39D9u) return 1;
        if (FbHas("IceGolems") && actor.Oid == 0x398Au) return 1;
        if (FbHas("IceSprite") && actor.Oid == 0x39C2u)
            return actor.Statuses.Any(s => s.Id == 4410u) ? -2 : 1;
        return null;
    }
}
