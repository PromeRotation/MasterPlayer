using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private const float RedGirlWallNeg90 = -89.9802f * (MathF.PI / 180f);
    private static readonly (Vector2 Pos, float Rot)[] RedGirlWallDefs =
    [
        (new(845f, -873f), RedGirlWallNeg90), // 0x1D
        (new(845f, -867f), RedGirlWallNeg90), // 0x1E
        (new(845f, -861f), RedGirlWallNeg90), // 0x1F
        (new(845f, -855f), RedGirlWallNeg90), // 0x20
        (new(845f, -847f), RedGirlWallNeg90), // 0x21
        (new(845f, -841f), RedGirlWallNeg90), // 0x22
        (new(845f, -835f), RedGirlWallNeg90), // 0x23
        (new(845f, -829f), RedGirlWallNeg90), // 0x24
        (new(823f, -851f), 0f), // 0x25
        (new(829f, -851f), 0f), // 0x26
        (new(835f, -851f), 0f), // 0x27
        (new(841f, -851f), 0f), // 0x28
        (new(849f, -851f), 0f), // 0x29
        (new(855f, -851f), 0f), // 0x2A
        (new(861f, -851f), 0f), // 0x2B
        (new(867f, -851f), 0f), // 0x2C
        (new(838f, -860f), 0f), // 0x2D
        (new(844f, -860f), 0f), // 0x2E
        (new(850f, -860f), 0f), // 0x2F
        (new(854f, -858f), RedGirlWallNeg90), // 0x30
        (new(854f, -852f), RedGirlWallNeg90), // 0x31
        (new(854f, -846f), RedGirlWallNeg90), // 0x32
        (new(852f, -842f), 0f), // 0x33
        (new(846f, -842f), 0f), // 0x34
        (new(840f, -842f), 0f), // 0x35
        (new(836f, -844f), RedGirlWallNeg90), // 0x36
        (new(836f, -850f), RedGirlWallNeg90), // 0x37
        (new(836f, -856f), RedGirlWallNeg90), // 0x38
    ];

    private static readonly GeometryTemplate RedGirlArenaTransitionShape = new JeunoClipperPolygonTemplate(RedGirlCatalog.ArenaTransitionOuterPoly, RedGirlCatalog.ArenaCenter);
    private static readonly GeometryTemplate RedGirlPointShortRect = RayRectangleTemplate.Symmetric(6f, 24f);
    private static readonly GeometryTemplate RedGirlPointLongRect = RayRectangleTemplate.Symmetric(6f, 50f);
    private static readonly GeometryTemplate RedGirlDiffuseCone = new FanTemplate(12f, 2f * 60f * (MathF.PI / 180f));
    private static readonly GeometryTemplate RedGirlShockCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate RedGirlManipulateCircle = new CircleTemplate(3f);

    internal BozjaActor? RedGirlRedSphereActor => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x32E9u);
    internal BozjaActor? RedGirlBossP2Actor => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x32BDu);
    private BozjaActor? redGirlCachedRedSphere;
    private BozjaActor? redGirlCachedBossP2;

    private readonly bool?[] redGirlWalls = new bool?[28];
    private bool redGirlIsDefaultArena;
    private DateTime? redGirlTransitionActivation;
    private int redGirlNumWalls;

    private readonly Vector3?[] redGirlWipePositions = new Vector3?[2];
    private DateTime redGirlWipePendingActivation;
    private DateTime redGirlWipeActivation;
    private ClipperPolygon? redGirlWipePoly;
    private GeometryTemplate? redGirlWipeVisibleShape;
    private GeometryTemplate? redGirlWipeNavShape;

    private (bool Active, DateTime Activation) redGirlCrueltyP1;
    private (bool Active, DateTime Activation) redGirlCrueltyP2;
    private (bool Active, DateTime Activation) redGirlSublime;

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, bool IsShort)> redGirlPoints = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation)> redGirlShockWhiteSlow = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation)> redGirlShockWhiteFast = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation)> redGirlShockBlack = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation)> redGirlManipulate = [];

    private sealed class RedGirlRotatingSeq
    {
        public Vector3 Origin;
        public float Rotation;
        public float Increment;
        public DateTime NextActivation;
        public double TimeBetween;
        public int Remaining;
        public ulong ActorId;
        public DateTime Stamp;
    }

    private readonly List<RedGirlRotatingSeq> redGirlRotations = [];
    private readonly List<(BozjaActor Source, BozjaActor Target)> redGirlDiffuseTethers = [];
    private readonly List<(BozjaActor Source, Vector3 Direction)> redGirlDiffuseSources = [];

    private readonly List<Vector2> redGirlIntermissionWalls = [];
    private Vector2[]? redGirlIntermissionBaseArena;

    private float redGirlChildsPlayDirection;
    private readonly List<BozjaActor> redGirlMarchPending = [];
    private readonly Dictionary<ulong, (List<(float Dir, float Speed, DateTime Activation)> Pending, (float Dir, float Speed, DateTime Expire)? Active)> redGirlMarchStates = [];

    private void ClearRedGirl(bool resetArena = true)
    {
        Array.Clear(redGirlWalls);
        redGirlIsDefaultArena = false;
        redGirlTransitionActivation = null;
        redGirlNumWalls = 0;
        Array.Clear(redGirlWipePositions);
        redGirlWipePendingActivation = default;
        redGirlWipeActivation = default;
        redGirlWipePoly = null;
        redGirlWipeVisibleShape = null;
        redGirlWipeNavShape = null;
        redGirlCrueltyP1 = default;
        redGirlCrueltyP2 = default;
        redGirlSublime = default;
        redGirlPoints.Clear();
        redGirlShockWhiteSlow.Clear();
        redGirlShockWhiteFast.Clear();
        redGirlShockBlack.Clear();
        redGirlManipulate.Clear();
        redGirlRotations.Clear();
        redGirlDiffuseTethers.Clear();
        redGirlDiffuseSources.Clear();
        redGirlIntermissionWalls.Clear();
        redGirlIntermissionBaseArena = null;
        redGirlChildsPlayDirection = 0f;
        redGirlMarchPending.Clear();
        redGirlMarchStates.Clear();
        if (resetArena)
        {
            redGirlCachedRedSphere = null;
            redGirlCachedBossP2 = null;
            allianceFinishArenaShape = null;
            allianceFinishArenaPoly = null;
            allianceFinishArenaPolyCenter = default;
            allianceFinishSampleRadius = 0f;
        }
    }

    private void ClearRedGirlRule(string name)
    {
        switch (name)
        {
            case "ArenaChanges":
                Array.Clear(redGirlWalls);
                redGirlIsDefaultArena = false;
                redGirlTransitionActivation = null;
                redGirlNumWalls = 0;
                break;
            case "WipeBlackWhite":
                Array.Clear(redGirlWipePositions);
                redGirlWipePendingActivation = default;
                redGirlWipeActivation = default;
                redGirlWipePoly = null;
                redGirlWipeVisibleShape = null;
                redGirlWipeNavShape = null;
                break;
            case "CrueltyP1": redGirlCrueltyP1 = default; break;
            case "CrueltyP2": redGirlCrueltyP2 = default; break;
            case "SublimeTranscendence": redGirlSublime = default; break;
            case "PointBlackWhite": redGirlPoints.Clear(); break;
            case "ShockWhiteBaitSlow": redGirlShockWhiteSlow.Clear(); break;
            case "ShockWhiteBaitFast": redGirlShockWhiteFast.Clear(); break;
            case "ShockBlackBait": redGirlShockBlack.Clear(); break;
            case "ManipulateEnergy": redGirlManipulate.Clear(); break;
            case "DiffuseEnergy":
                redGirlRotations.Clear();
                redGirlDiffuseTethers.Clear();
                redGirlDiffuseSources.Clear();
                break;
            case "IntermissionArena":
                redGirlIntermissionWalls.Clear();
                redGirlIntermissionBaseArena = null;
                break;
            case "ChildsPlay":
                redGirlChildsPlayDirection = 0f;
                redGirlMarchPending.Clear();
                redGirlMarchStates.Clear();
                break;
        }
    }

    private bool RedGirlIsWipedOrLeftRaid()
    {
        var viewer = Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId)).FirstOrDefault();
        if (viewer == null)
            return false;
        var p = viewer.Actor.Position;
        static bool InSq(Vector3 pos, float cx, float cz, float hw)
            => MathF.Abs(pos.X - cx) <= hw && MathF.Abs(pos.Z - cz) <= hw;
        return !(InSq(p, 0f, 900f, 44f) || InSq(p, 0f, 400f, 44f) || InSq(p, 0f, -100f, 44f) || InSq(p, 845f, -851f, 25f));
    }

    private void UpdateRedGirl()
    {
        if (redGirlTransitionActivation is { } transAct && transAct < Now)
        {
            redGirlTransitionActivation = null;
            redGirlIsDefaultArena = true;
            RebuildRedGirlArena();
        }
        PruneDeadBaits(redGirlShockWhiteSlow);
        PruneDeadBaits(redGirlShockWhiteFast);
        PruneDeadBaits(redGirlShockBlack);
        PruneDeadBaits(redGirlManipulate);
        if (AllianceFinishHas("ChildsPlay"))
        {
            foreach (var (id, st) in redGirlMarchStates.ToArray())
                if (Actors.GetValueOrDefault(id) is { Actor.Dead: true })
                    redGirlMarchStates[id] = (st.Pending, null);
        }

        if (AllianceFinishPhase == 0)
        {
            if ((Primary == null || Primary.Destroyed) && RedGirlIsWipedOrLeftRaid() || redGirlCachedRedSphere != null)
            {
                AllianceFinishPhase = 1;
                AllianceFinishTimeline?.Stop();
                allianceFinishActiveRules.Clear();
                Casts.Clear();
                ResetAllStacks();
                ClearRedGirl(resetArena: false);
                AllianceFinishTimeline = new(this);
                AllianceFinishTimeline.Begin();
            }
        }
        else if (AllianceFinishPhase == 1)
        {
            var p1Gone = redGirlCachedRedSphere == null || redGirlCachedRedSphere.Destroyed;
            var p2Targetable = redGirlCachedBossP2?.Actor.Targetable ?? false;
            if (p1Gone && RedGirlIsWipedOrLeftRaid() || p2Targetable)
            {
                AllianceFinishPhase = 2;
                AllianceFinishTimeline?.Stop();
                allianceFinishActiveRules.Clear();
                Casts.Clear();
                ResetAllStacks();
                ClearRedGirl();
                Center = RedGirlCatalog.ArenaCenter;
                Arena = Definition.Arena;
                AllianceFinishTimeline = new(this);
                AllianceFinishTimeline.Begin();
            }
        }
        else if (AllianceFinishPhase == 2)
        {
            var p2 = redGirlCachedBossP2;
            if (p2 == null || p2.Destroyed || p2.Actor.Hp <= 1)
            {
                Active = false;
                Completed = true;
                AllianceFinishTimeline?.Stop();
                Casts.Clear();
            }
        }
        redGirlCachedRedSphere ??= RedGirlRedSphereActor;
        if (AllianceFinishPhase >= 1)
            redGirlCachedBossP2 ??= RedGirlBossP2Actor;
    }

    private static void PruneDeadBaits(List<(BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation)> list)
    {
        for (var i = list.Count - 1; i >= 0; --i)
            if (list[i].Target.Actor.Dead)
                list.RemoveAt(i);
    }

    private void RebuildRedGirlArena()
    {
        var diffs = new List<IReadOnlyList<Vector2>>(29);
        if (redGirlIsDefaultArena)
            diffs.Add(RedGirlCatalog.InnerSquareVertices);
        var count = 0;
        for (var i = 0; i < 28; ++i)
        {
            if (redGirlWalls[i] != null)
            {
                diffs.Add(ThaleiaPolygonHelpers.RectVertices(RedGirlWallDefs[i].Pos, 3.5f, 1.5f, RedGirlWallDefs[i].Rot));
                ++count;
            }
        }
        redGirlNumWalls = count;
        if (!redGirlIsDefaultArena && count == 0)
        {
            Center = RedGirlCatalog.ArenaCenter;
            allianceFinishArenaPoly = null;
            allianceFinishArenaShape = null;
            allianceFinishSampleRadius = 0f;
            Arena = Definition.Arena;
            return;
        }
        if (redGirlIsDefaultArena && count == 0)
        {
            Center = RedGirlCatalog.DefaultArenaPolyCenter;
            allianceFinishArenaPoly = RedGirlCatalog.DefaultArenaPoly;
            allianceFinishArenaPolyCenter = Center;
            allianceFinishArenaShape = RedGirlCatalog.DefaultArenaPoly.ToArenaGeometry(Center);
            allianceFinishSampleRadius = RedGirlCatalog.DefaultArenaSampleRadius;
            Arena = allianceFinishArenaShape;
            return;
        }
        var outer = redGirlIsDefaultArena ? RedGirlCatalog.DefaultSquareVertices : RedGirlCatalog.BigSquareVertices;
        var poly = ClipperPolygon.Difference([outer], diffs, out var newCenter, out _, out _, out var maxHalf);
        Center = newCenter;
        allianceFinishArenaPoly = poly;
        allianceFinishArenaPolyCenter = newCenter;
        allianceFinishArenaShape = poly.ToArenaGeometry(newCenter);
        allianceFinishSampleRadius = maxHalf;
        Arena = allianceFinishArenaShape;
    }

    private void RebuildRedGirlIntermissionWallsFromActors()
    {
        redGirlIntermissionWalls.Clear();
        foreach (var a in Actors.Values)
            if (!a.Destroyed && !a.Actor.Dead && a.Actor.Oid is 0x32EBu or 0x32ECu)
                redGirlIntermissionWalls.Add(new(a.Actor.Position.X, a.Actor.Position.Z));
        if (redGirlIntermissionWalls.Count >= 8)
            UpdateRedGirlIntermissionBounds(adjustForHitbox: false);
    }

    private void UpdateRedGirlIntermissionBounds(bool adjustForHitbox)
    {
        var baseArena = redGirlIntermissionBaseArena ??= (RedGirlRedSphereActor?.Actor.Position.Z ?? -100f) switch
        {
            > 650f => RedGirlCatalog.VirusArena1,
            > 150f => RedGirlCatalog.VirusArena2,
            _ => RedGirlCatalog.VirusArena3,
        };
        var diffs = redGirlIntermissionWalls.Select(w => (IReadOnlyList<Vector2>)ThaleiaPolygonHelpers.RectVertices(w, 2f, 1f)).ToArray();
        var poly = ThaleiaPolygonHelpers.BuildCustomBounds([baseArena], diffs, adjustForHitbox ? -0.5f : 0f,
            out var newCenter, out _, out _, out var maxHalf);
        Center = newCenter;
        allianceFinishArenaPoly = poly;
        allianceFinishArenaPolyCenter = newCenter;
        allianceFinishArenaShape = poly.ToArenaGeometry(newCenter);
        allianceFinishSampleRadius = maxHalf;
        Arena = allianceFinishArenaShape;
    }

    private void UpdateRedGirlWipeAoe()
    {
        if (redGirlWipePendingActivation == default)
            return;
        redGirlWipeActivation = redGirlWipePendingActivation;
        var center = RedGirlCatalog.ArenaCenter;
        var shapes1 = new List<IReadOnlyList<Vector2>>();
        var shapes2 = new List<IReadOnlyList<Vector2>>();
        for (var i = 0; i < 2; ++i)
        {
            if (redGirlWipePositions[i] is not { } p)
                continue;
            var isWhite = i == 0;
            for (var j = 0; j < 28; ++j)
            {
                if (redGirlWalls[j] != isWhite)
                    continue;
                var w = RedGirlWallDefs[j];
                var dx = w.Pos.X - p.X;
                var dz = w.Pos.Y - p.Z;
                float angleDeg;
                if (MathF.Abs(w.Rot - (-90f * (MathF.PI / 180f))) <= MathF.PI / 180f)
                    angleDeg = dx > 0f ? 90f : -90f;
                else
                    angleDeg = dz > 0f ? 0f : 180f;
                var (s, c) = MathF.SinCos(angleDeg * (MathF.PI / 180f));
                var dir = new Vector2(s, c);
                var originRel = new Vector2(w.Pos.X - center.X, w.Pos.Y - center.Z);
                var intersect = RayAABB(originRel, dir, 25f, 25f);
                var end = w.Pos + dir * intersect;
                var rect = ThaleiaPolygonHelpers.RectSeVertices(w.Pos, end, 3f);
                if (isWhite) shapes1.Add(rect);
                else shapes2.Add(rect);
            }
        }
        ClipperPolygon poly;
        if (redGirlWipePositions[0] != null && redGirlWipePositions[1] != null)
            poly = ThaleiaPolygonHelpers.IntersectRelative(center, shapes1, shapes2);
        else
            poly = JeunoClipperHelper.BuildRelative(center, shapes1, shapes2);
        redGirlWipePoly = poly;
        redGirlWipeVisibleShape = new JeunoClipperPolygonTemplate(poly, center);
        redGirlWipeNavShape = new JeunoInvertedPolygonTemplate(poly, center, 25f);
    }

    private static float RayAABB(Vector2 origin, Vector2 dir, float halfW, float halfH)
    {
        var tmin = float.MinValue;
        var tmax = float.MaxValue;
        var invX = 1f / dir.X;
        var tx1 = (-halfW - origin.X) * invX;
        var tx2 = (halfW - origin.X) * invX;
        tmin = MathF.Max(tmin, MathF.Min(tx1, tx2));
        tmax = MathF.Min(tmax, MathF.Max(tx1, tx2));
        var invZ = 1f / dir.Y;
        var tz1 = (-halfH - origin.Y) * invZ;
        var tz2 = (halfH - origin.Y) * invZ;
        tmin = MathF.Max(tmin, MathF.Min(tz1, tz2));
        tmax = MathF.Min(tmax, MathF.Max(tz1, tz2));
        return tmax >= MathF.Max(0f, tmin) ? tmax : float.MaxValue;
    }

    private void RedGirlMapEffect(byte index, uint state)
    {
        if (!AllianceFinishHas("ArenaChanges") || index is < 0x1C or > 0x38)
            return;
        if (index == 0x1C)
        {
            if (state == 0x00020001u)
            {
                redGirlTransitionActivation = Now.AddSeconds(3d);
            }
            else if (state == 0x00080004u)
            {
                redGirlIsDefaultArena = false;
                RebuildRedGirlArena();
            }
            return;
        }
        redGirlWalls[index - 0x1D] = state == 0x00020001u ? false : state == 0x00800040u ? true : null;
        if (AllianceFinishHas("WipeBlackWhite"))
            UpdateRedGirlWipeAoe();
        RebuildRedGirlArena();
    }

    private void RedGirlActorRenderFlags(BozjaActor actor)
    {
        if (actor.Actor.RenderFlags != 0 || !AllianceFinishHas("PointBlackWhite"))
            return;
        bool? isWhite = actor.Actor.Oid switch
        {
            0x32E3u => true,
            0x32E4u => false,
            _ => null,
        };
        if (isWhite == null)
            return;
        var pos = actor.Actor.Position;
        var rot = actor.Actor.Rotation;
        var (s, c) = MathF.SinCos(rot);
        var isShort = false;
        for (var i = 0; i < 28; ++i)
        {
            if (redGirlWalls[i] != isWhite)
                continue;
            var wp = RedGirlWallDefs[i].Pos;
            var dx = wp.X - pos.X;
            var dz = wp.Y - pos.Z;
            var along = dx * s + dz * c;
            var side = MathF.Abs(dx * c - dz * s);
            if (along >= 0f && along <= 30f && side <= 3f)
            {
                isShort = true;
                break;
            }
        }
        redGirlPoints.Add((DungeonEncounter.QuantizedDungeonPosition(pos), rot, Now.AddSeconds(7.8d), isShort));
    }

    private void RedGirlActorCreated(BozjaActor actor)
    {
        if (AllianceFinishHas("IntermissionArena") && actor.Actor.Oid is 0x32EBu or 0x32ECu)
        {
            redGirlIntermissionWalls.Add(new(actor.Actor.Position.X, actor.Actor.Position.Z));
            if (redGirlIntermissionWalls.Count == 8)
                UpdateRedGirlIntermissionBounds(adjustForHitbox: false);
        }
    }

    private void RedGirlActorDeath(BozjaActor actor)
    {
        if (AllianceFinishHas("IntermissionArena") && actor.Actor.Oid is 0x32EBu or 0x32ECu)
        {
            var pos = new Vector2(actor.Actor.Position.X, actor.Actor.Position.Z);
            for (var i = 0; i < redGirlIntermissionWalls.Count; ++i)
            {
                if (redGirlIntermissionWalls[i] == pos)
                {
                    redGirlIntermissionWalls.RemoveAt(i);
                    break;
                }
            }
            UpdateRedGirlIntermissionBounds(adjustForHitbox: true);
        }
    }

    private void RedGirlStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "ChildsPlay") && AllianceFinishHas("ChildsPlay") && status.Id == 1681u)
        {
            var st = redGirlMarchStates.GetValueOrDefault(actor.Actor.Id);
            if (gain)
            {
                var dir = status.Param switch
                {
                    1 => MathF.PI,
                    2 => 0f,
                    4 => MathF.PI * 0.5f,
                    8 => -MathF.PI * 0.5f,
                    _ => 0f,
                };
                if (redGirlChildsPlayDirection != 0f)
                    dir = redGirlChildsPlayDirection;
                redGirlMarchStates[actor.Actor.Id] = ([], (dir, 4f, status.ExpiresAt));
            }
            else
            {
                redGirlMarchStates[actor.Actor.Id] = (st.Pending ?? [], null);
            }
        }
    }

    private void RedGirlTether(BozjaActor actor, (uint Id, ulong TargetId) tether, bool untether, BozjaRule? onlyRule)
    {
        if (untether || tether.Id != 149u)
            return;
        if ((onlyRule == null || onlyRule.Component == "DiffuseEnergy") && AllianceFinishHas("DiffuseEnergy") && actor.Actor.Oid != 0)
        {
            if (Actors.GetValueOrDefault(tether.TargetId) is { } t)
                redGirlDiffuseTethers.Add((actor, t));
        }
        if ((onlyRule == null || onlyRule.Component == "ChildsPlay") && AllianceFinishHas("ChildsPlay") && actor.Actor.Oid == 0)
        {
            redGirlMarchPending.Add(actor);
            FlushRedGirlPendingMarch();
        }
    }

    private void FlushRedGirlPendingMarch()
    {
        if (redGirlChildsPlayDirection == 0f)
            return;
        var act = Now.AddSeconds(9.9d);
        for (var i = redGirlMarchPending.Count - 1; i >= 0; --i)
        {
            var t = redGirlMarchPending[i];
            var st = redGirlMarchStates.GetValueOrDefault(t.Actor.Id);
            var list = st.Pending ?? [];
            list.Add((redGirlChildsPlayDirection, 4f, act));
            redGirlMarchStates[t.Actor.Id] = (list, st.Active);
            redGirlMarchPending.RemoveAt(i);
        }
    }

    private void RedGirlIcon(BozjaActor actor, uint icon, ulong target)
    {
        var tgt = Actors.GetValueOrDefault(target) ?? actor;
        var src = Primary ?? RedGirlBossP2Actor;
        switch (icon)
        {
            case 262u when AllianceFinishHas("ShockWhiteBaitSlow") && src != null:
                redGirlShockWhiteSlow.Add((src, tgt, 5f, Now.AddSeconds(10.1d)));
                break;
            case 264u when AllianceFinishHas("ShockWhiteBaitFast") && src != null:
                redGirlShockWhiteFast.Add((src, tgt, 5f, Now.AddSeconds(5.1d)));
                break;
            case 263u when AllianceFinishHas("ShockBlackBait") && src != null:
                redGirlShockBlack.Add((src, tgt, 5f, Now.AddSeconds(10.1d)));
                break;
            case 218u when AllianceFinishHas("ManipulateEnergy") && src != null:
                redGirlManipulate.Add((src, tgt, 3f, Now.AddSeconds(5.1d)));
                break;
            case 167u or 168u when AllianceFinishHas("DiffuseEnergy"):
            {
                var inc = (icon == 167u ? -120f : 120f) * (MathF.PI / 180f);
                var idx = redGirlDiffuseTethers.FindIndex(x => ReferenceEquals(x.Source, actor));
                var tethered = idx >= 0;
                redGirlRotations.Add(new()
                {
                    Origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                    Rotation = actor.Actor.Rotation,
                    Increment = inc,
                    NextActivation = Now.AddSeconds(5d),
                    TimeBetween = 2.7d,
                    Remaining = tethered ? 2 : 6,
                    ActorId = actor.Actor.Id,
                    Stamp = Now,
                });
                if (!tethered)
                    break;
                var tetherTarget = redGirlDiffuseTethers[idx].Target;
                for (var i = 0; i < redGirlDiffuseSources.Count; ++i)
                {
                    var s = redGirlDiffuseSources[i];
                    if (ReferenceEquals(tetherTarget, s.Source))
                    {
                        redGirlRotations.Add(new()
                        {
                            Origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position + s.Direction),
                            Rotation = actor.Actor.Rotation + 2f * inc,
                            Increment = inc,
                            NextActivation = Now.AddSeconds(13.3d),
                            TimeBetween = 2.7d,
                            Remaining = 3,
                            ActorId = actor.Actor.Id,
                            Stamp = Now,
                        });
                        redGirlDiffuseTethers.RemoveAt(idx);
                    }
                }
                break;
            }
        }
    }

    private bool StartRedGirlRule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "WipeBlackWhite" when aid is 24588u or 24589u:
                redGirlWipePositions[aid == 24588u ? 0 : 1] = actor.Actor.Position;
                redGirlWipePendingActivation = Activation(actor);
                return true;
            case "CrueltyP1" when aid == 24594u:
                redGirlCrueltyP1 = (true, Activation(actor, 0.1d));
                return true;
            case "CrueltyP2" when aid == 24595u:
                redGirlCrueltyP2 = (true, Activation(actor, 0.1d));
                return true;
            case "SublimeTranscendence" when aid == 25098u:
                redGirlSublime = (true, Activation(actor, 0.1d));
                return true;
            case "DiffuseEnergy" when aid is 24612u or 24613u:
            {
                var rounded = MathF.Round(actor.Actor.Rotation / (MathF.PI * 0.5f)) * (MathF.PI * 0.5f);
                var angle = aid == 24612u ? rounded : rounded + MathF.PI * 0.5f;
                var (s, c) = MathF.SinCos(angle);
                var dir = (aid == 24612u ? -16.9f : 16.9f) * new Vector3(s, 0f, c);
                redGirlDiffuseSources.Add((actor, dir));
                return true;
            }
            case "ChildsPlay" when aid is 24612u or 24613u:
                redGirlChildsPlayDirection = aid == 24612u ? MathF.PI : MathF.PI * 0.5f;
                FlushRedGirlPendingMarch();
                return true;
            case "PointBlackWhite" or "ShockWhiteBaitSlow" or "ShockWhiteBaitFast" or "ShockBlackBait" or "ManipulateEnergy"
                or "IntermissionArena" or "IntermissionAIModule" or "ArenaChanges":
                return true;
            case "WaveWhite" or "WaveBlack" or "BigExplosion":
                return false;
        }
        return false;
    }

    private bool FinishRedGirlRule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "WipeBlackWhite" when aid is 24588u or 24589u:
                Array.Clear(redGirlWipePositions);
                redGirlWipePendingActivation = default;
                redGirlWipeActivation = default;
                redGirlWipePoly = null;
                redGirlWipeVisibleShape = null;
                redGirlWipeNavShape = null;
                return true;
            case "DiffuseEnergy" when aid is 24612u or 24613u:
                redGirlDiffuseSources.Clear();
                return true;
            case "ChildsPlay" when aid is 24612u or 24613u:
                redGirlChildsPlayDirection = 0f;
                return true;
            case "CrueltyP1" when aid == 24594u:
            case "CrueltyP2" when aid == 24595u:
            case "SublimeTranscendence" when aid == 25098u:
                return true;
        }
        return false;
    }

    private void RedGirlEffect(BozjaActor actor, uint action, ulong target)
    {
        if (action == 24596u)
        {
            if (AllianceFinishHas("CrueltyP1")) redGirlCrueltyP1 = default;
            if (AllianceFinishHas("CrueltyP2")) redGirlCrueltyP2 = default;
        }
        else if (action == 25099u && AllianceFinishHas("SublimeTranscendence"))
        {
            redGirlSublime = default;
        }
        else if (action is 24607u or 24608u or 24609u or 24610u && AllianceFinishHas("PointBlackWhite"))
        {
            redGirlPoints.Clear();
        }
        else if (action == 24591u)
        {
            if (AllianceFinishHas("ShockWhiteBaitSlow") && redGirlShockWhiteSlow.Count != 0) redGirlShockWhiteSlow.RemoveAt(0);
            if (AllianceFinishHas("ShockWhiteBaitFast") && redGirlShockWhiteFast.Count != 0) redGirlShockWhiteFast.RemoveAt(0);
        }
        else if (action == 24593u && AllianceFinishHas("ShockBlackBait") && redGirlShockBlack.Count != 0)
        {
            redGirlShockBlack.RemoveAt(0);
        }
        else if (action == 24602u && AllianceFinishHas("ManipulateEnergy") && redGirlManipulate.Count != 0)
        {
            redGirlManipulate.RemoveAt(0);
        }
        else if (action is 24611u or 24662u && AllianceFinishHas("DiffuseEnergy"))
        {
            var pos = actor.Actor.Position;
            var rot = actor.Actor.Rotation;
            for (var i = redGirlRotations.Count - 1; i >= 0; --i)
            {
                var s = redGirlRotations[i];
                if (s.ActorId == actor.Actor.Id && DistanceSquared(s.Origin, pos) <= 1f)
                {
                    static float Wrap(float a)
                    {
                        while (a <= -MathF.PI) a += MathF.Tau;
                        while (a > MathF.PI) a -= MathF.Tau;
                        return a;
                    }
                    if (MathF.Abs(Wrap(rot - s.Rotation)) <= 0.1f)
                    {
                        --s.Remaining;
                        s.Rotation = Wrap(s.Rotation + s.Increment);
                        s.NextActivation = Now.AddSeconds(s.TimeBetween);
                        s.Stamp = Now;
                        if (s.Remaining <= 0)
                            redGirlRotations.RemoveAt(i);
                    }
                }
            }
        }
    }

    private IEnumerable<BozjaAoe> RedGirlVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        var owner = AllianceFinishPhase == 0 ? Primary! : RedGirlBossP2Actor ?? RedGirlRedSphereActor ?? Primary!;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (redGirlTransitionActivation is { } transAct)
                    yield return new(new(-1, rule, owner, RedGirlCatalog.ArenaCenter, 0f, transAct)
                        { ShapeOverride = RedGirlArenaTransitionShape }, false, true);
                break;
            case "WipeBlackWhite":
                if (redGirlNumWalls < 10 && redGirlWipeVisibleShape != null)
                    yield return new(new(-1, rule, owner, RedGirlCatalog.ArenaCenter, 0f, redGirlWipeActivation)
                        { ShapeOverride = redGirlWipeVisibleShape }, Danger: false, Risky: true, SafeColor: true);
                break;
            case "PointBlackWhite":
                for (var i = 0; i < redGirlPoints.Count; ++i)
                {
                    var (origin, rot, act, isShort) = redGirlPoints[i];
                    yield return new(new(-(i + 1), rule, owner, origin, rot, act)
                        { ShapeOverride = isShort ? RedGirlPointShortRect : RedGirlPointLongRect }, false, true);
                }
                break;
            case "ShockWhiteBaitSlow":
            case "ShockWhiteBaitFast":
            case "ShockBlackBait":
            case "ManipulateEnergy":
                foreach (var b in RedGirlBaitList(rule.Component))
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return new(new(-(long)b.Target.Actor.Id, rule, b.Source,
                            b.Target.Actor.Position, 0f, b.Activation)
                            { ShapeOverride = b.Radius == 3f ? RedGirlManipulateCircle : RedGirlShockCircle }, false, true);
                break;
            case "DiffuseEnergy":
                for (var i = 0; i < redGirlRotations.Count; ++i)
                {
                    var s = redGirlRotations[i];
                    if (s.Remaining <= 0)
                        continue;
                    if (s.Remaining > 1)
                    {
                        var futAct = (s.NextActivation > s.Stamp ? s.NextActivation : s.Stamp).AddSeconds(s.TimeBetween);
                        yield return new(new(-(i * 2 + 1), rule, owner, s.Origin, s.Rotation + s.Increment, futAct)
                            { ShapeOverride = RedGirlDiffuseCone }, Danger: false, Risky: true);
                    }
                    yield return new(new(-(i * 2 + 2), rule, owner, s.Origin, s.Rotation, s.NextActivation)
                        { ShapeOverride = RedGirlDiffuseCone }, Danger: s.Remaining > 1, Risky: true);
                }
                break;
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> RedGirlBaitOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRedGirl || !Active || !AllianceFinishHas(rule.Component))
            yield break;
        foreach (var b in RedGirlBaitList(rule.Component))
            if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                yield return (new(-(long)b.Target.Actor.Id, rule, b.Source,
                    DungeonEncounter.QuantizedDungeonPosition(b.Target.Actor.Position), 0f, b.Activation)
                    { ShapeOverride = b.Radius == 3f ? RedGirlManipulateCircle : RedGirlShockCircle }, false);
    }

    private List<(BozjaActor Source, BozjaActor Target, float Radius, DateTime Activation)> RedGirlBaitList(string component) => component switch
    {
        "ShockWhiteBaitSlow" => redGirlShockWhiteSlow,
        "ShockWhiteBaitFast" => redGirlShockWhiteFast,
        "ShockBlackBait" => redGirlShockBlack,
        "ManipulateEnergy" => redGirlManipulate,
        _ => [],
    };

    private IEnumerable<BozjaHint> RedGirlHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "WipeBlackWhite":
                if (redGirlNumWalls < 10 && redGirlWipePoly != null
                    && !redGirlWipePoly.Contains(viewer.Actor.Position.X - RedGirlCatalog.ArenaCenter.X,
                        viewer.Actor.Position.Z - RedGirlCatalog.ArenaCenter.Z))
                    yield return new("Wait in safe area!");
                break;
            case "ShockWhiteBaitSlow":
            case "ShockWhiteBaitFast":
                if (redGirlNumWalls != 0 && RedGirlBaitList(rule.Component).Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)))
                    yield return new("Intersect black walls!");
                break;
            case "ShockBlackBait":
                if (redGirlNumWalls != 0 && redGirlShockBlack.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)))
                    yield return new("Intersect white walls!");
                break;
            case "ManipulateEnergy":
            {
                var list = redGirlManipulate.Where(b => !b.Source.Actor.Dead).ToArray();
                if (list.Any(b => ReferenceEquals(b.Target, viewer) && Members().Any(m => !ReferenceEquals(m, viewer)
                    && DistanceSquared(m.Actor.Position, viewer.Actor.Position) <= b.Radius * b.Radius)))
                    yield return new("Bait away from raid!");
                if (list.Any(b => !ReferenceEquals(b.Target, viewer)
                    && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= b.Radius * b.Radius))
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "ChildsPlay":
            {
                var moves = RedGirlMovements(viewer, rule).ToArray();
                if (moves.Length > 0 && moves[^1].From != moves[^1].To
                    && (!Arena.Contains(moves[^1].To, 0) || Casts.Any(c => c.Rule.Component == "Explosion" && c.Contains(moves[^1].To))))
                    yield return new("Aim for safe spot!");
                break;
            }
        }
    }

    private IEnumerable<string> RedGirlGlobalHints(BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        if (rule.Component == "CrueltyP1" && redGirlCrueltyP1.Active) yield return "Raidwide";
        if (rule.Component == "CrueltyP2" && redGirlCrueltyP2.Active) yield return "Raidwide";
        if (rule.Component == "SublimeTranscendence" && redGirlSublime.Active) yield return "Raidwide";
        if (rule.Component == "ManipulateEnergy" && redGirlManipulate.Count != 0) yield return "Tankbuster cleave";
        if (rule.Component == "WaveWhite" && Casts.Any(c => c.Rule == rule)) yield return "Be white to avoid damage!";
        if (rule.Component == "WaveBlack" && Casts.Any(c => c.Rule == rule)) yield return "Be black to avoid damage!";
        if (rule.Component == "BigExplosion" && Casts.FirstOrDefault(c => c.Rule == rule) is { } be)
        {
            var rem = Math.Max(0d, (be.Activation - Now).TotalSeconds);
            yield return $"Pylons explode! {rem:f1}s left";
        }
    }

    private IEnumerable<BozjaZone> RedGirlNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "ArenaChanges":
            case "PointBlackWhite":
            case "DiffuseEnergy":
            {
                var i = 0;
                foreach (var a in RedGirlVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"a33redgirl/{rule.Component}/{i++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "WipeBlackWhite":
                if (redGirlNumWalls < 10 && redGirlWipeNavShape != null)
                    yield return new("a33redgirl/wipe", rule.Component, redGirlWipeActivation,
                        redGirlWipeNavShape, RedGirlCatalog.ArenaCenter, 0f);
                break;
            case "ShockWhiteBaitSlow":
            case "ShockWhiteBaitFast":
            case "ShockBlackBait":
            case "ManipulateEnergy":
            {
                var list = RedGirlBaitList(rule.Component);
                var shape = rule.Component == "ManipulateEnergy" ? RedGirlManipulateCircle : RedGirlShockCircle;
                var members = Members();
                for (var i = 0; i < list.Count; ++i)
                {
                    var b = list[i];
                    if (b.Source.Actor.Dead)
                        continue;
                    if (!ReferenceEquals(b.Target, viewer))
                    {
                        yield return new($"a33redgirl/{rule.Component}/{i}", rule.Component, b.Activation, shape,
                            b.Target.Actor.Position, 0f);
                    }
                    else
                    {
                        foreach (var m in members)
                            if (!ReferenceEquals(m, viewer))
                                yield return new($"a33redgirl/{rule.Component}/{i}/{m.BirthOrder}", rule.Component, b.Activation,
                                    shape, m.Actor.Position, 0f);
                    }
                }
                break;
            }
            case "ChildsPlay":
                if (redGirlChildsPlayDirection != 0f
                    && redGirlMarchStates.TryGetValue(viewer.Actor.Id, out var st)
                    && st.Pending is { Count: > 0 })
                {
                    var move0 = st.Pending[0];
                    var (s, c) = MathF.SinCos(move0.Dir);
                    var dir = new Vector3(24f * s, 0f, 24f * c);
                    var explosions = Casts.Where(c2 => c2.Rule.Component == "Explosion").Select(c2 => c2.Origin).ToArray();
                    yield return new("a33redgirl/childsplay", rule.Component, move0.Activation,
                        new RedGirlSquareFixedDirKnockbackTemplate(Center, dir, 19f, explosions, 9f), Center, 0f);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> RedGirlDamage(BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "CrueltyP1" when redGirlCrueltyP1.Active:
                yield return new(PartyMask(_ => true), redGirlCrueltyP1.Activation, "Raidwide");
                break;
            case "CrueltyP2" when redGirlCrueltyP2.Active:
                yield return new(PartyMask(_ => true), redGirlCrueltyP2.Activation, "Raidwide");
                break;
            case "SublimeTranscendence" when redGirlSublime.Active:
                yield return new(PartyMask(_ => true), redGirlSublime.Activation, "Raidwide");
                break;
            case "ShockWhiteBaitSlow":
            case "ShockWhiteBaitFast":
            case "ShockBlackBait":
            case "ManipulateEnergy":
            {
                var list = RedGirlBaitList(rule.Component);
                if (list.Count != 0)
                {
                    ulong mask = 0;
                    foreach (var b in list)
                        if (!b.Source.Actor.Dead && ViewerSlot(b.Target) is >= 0 and < 64 and var slot)
                            mask |= 1UL << slot;
                    if (mask != 0)
                        yield return new(mask, list[0].Activation, rule.Component == "ManipulateEnergy" ? "Tankbuster" : "Raidwide");
                }
                break;
            }
        }
    }

    internal int? RedGirlTargetPriority(BozjaActor viewer, ReplayActorState target)
    {
        if (!IsRedGirl || !Active || !AllianceFinishHas("IntermissionAIModule"))
            return null;
        if (target.Oid is 0x32E7u or 0x32E8u)
            return 2;
        if (target.TargetId == viewer.Actor.Id)
            return 1;
        return 0;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> RedGirlMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "ChildsPlay" || !redGirlMarchStates.TryGetValue(viewer.Actor.Id, out var st))
            yield break;
        const float ForcedMarchSpeed = 6.6f;
        var pos = viewer.Actor.Position;
        var dir = 0f;
        if (st.Active is { } active && active.Expire > Now)
        {
            dir = viewer.Actor.Rotation;
            var remaining = (float)(active.Expire - Now).TotalSeconds;
            var dist = MathF.Min(ForcedMarchSpeed * remaining, RedGirlWallRaycast(pos, dir));
            var (s, c) = MathF.SinCos(dir);
            var to = pos + new Vector3(dist * s, 0f, dist * c);
            yield return (pos, to);
            pos = to;
        }
        foreach (var (moveDir, duration, _) in st.Pending)
        {
            dir += moveDir;
            var dist = MathF.Min(ForcedMarchSpeed * duration, RedGirlWallRaycast(pos, dir));
            var (s, c) = MathF.SinCos(dir);
            var to = pos + new Vector3(dist * s, 0f, dist * c);
            yield return (pos, to);
            pos = to;
        }
    }

    private float RedGirlWallRaycast(Vector3 pos, float dirAngle)
    {
        const float maxIntersectionError = 0.5f - 0.499f;
        var (s, c) = MathF.SinCos(dirAngle);
        if (allianceFinishArenaPoly != null)
            return allianceFinishArenaPoly.Raycast(pos.X - Center.X, pos.Z - Center.Z, s, c) + maxIntersectionError;
        if (Arena is RectangleGeometry rect)
            return AllianceRectangleRay(rect, pos, new(s, 0f, c)) + maxIntersectionError;
        return float.MaxValue;
    }
}
