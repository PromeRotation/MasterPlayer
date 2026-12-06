using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsLindwurmNormal => Definition == LindwurmNormalCatalog.Definition;
    internal bool HasLindwurmDrawing => IsLindwurmNormal && !Completed && Primary != null;

    private static readonly GeometryTemplate LindwurmSerpRect = RayRectangleTemplate.Symmetric(20, 30);
    private static readonly GeometryTemplate LindwurmReachCone = new FanTemplate(35, 120f * (MathF.PI / 180f));
    private static readonly GeometryTemplate LindwurmBurstCircle = new CircleTemplate(12);
    private static readonly GeometryTemplate LindwurmVisceralCircle = new CircleTemplate(6);
    private static readonly GeometryTemplate LindwurmVenomCircle = new CircleTemplate(5);
    private static readonly GeometryTemplate LindwurmFleshBigRect = RayRectangleTemplate.Symmetric(35, 30);
    private static readonly GeometryTemplate LindwurmCruelCircle = new CircleTemplate(13);
    private static readonly GeometryTemplate LindwurmDirectedCone = new FanTemplate(60, 30f * (MathF.PI / 180f));

    private float lindwurmRadius = 20;
    private bool lindwurmCustomArena;
    private ClipperPolygon? lindwurmPoly;
    private (Vector3 Center, float HalfWidth, float HalfHeight)[] lindwurmArenaRects = [];
    private readonly List<Vector3> lindwurmGrandPolys = [];

    private BozjaCast? lindwurmSerpentine;
    private readonly List<BozjaCast> lindwurmBursts = [];
    private readonly List<BozjaCast> lindwurmViscerals = [];
    private DateTime lindwurmSplatterActivation;
    private readonly List<BozjaCast> lindwurmVenoms = [];

    private DateTime lindwurmFleshActivation;
    private ulong lindwurmFleshForwardMask;
    private ulong lindwurmFleshBackwardMask;

    private bool lindwurmCoilActive;
    private BozjaCast? lindwurmCoilAoe;
    private readonly List<BozjaCast> lindwurmBursting = [];
    private readonly List<BozjaCast> lindwurmShared = [];
    private readonly int[] lindwurmDirectedOffsets = new int[64];
    private readonly List<(BozjaActor Source, int Extra, DateTime Activation, long Generation)> lindwurmDirected = [];

    private BozjaRule LindwurmRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float LindwurmExtraCastTime(uint actionId) => actionId switch
    {
        46181 or 46182 => 6.0f,
        46183 or 46184 or 46204 or 46226 => 1.0f,
        46185 => 10.7f,
        47549 or 47552 => 2.1f,
        _ => 0f,
    };

    private static Vector3 LindwurmQuantized(Vector3 p)
    {
        const float gridSize = 2000f / 65535f;
        const float gridSizeInv = 1f / gridSize;
        return new(
            ((int)MathF.Round(p.X * gridSizeInv) - 0.5f) * gridSize,
            0f,
            ((int)MathF.Round(p.Z * gridSizeInv) - 0.5f) * gridSize);
    }

    private ClipperPolygon LindwurmPoly => lindwurmPoly ??= LindwurmNormalArena.DefaultPolygon();

    private void ClearLindwurmNormal()
    {
        lindwurmRadius = 20;
        lindwurmCustomArena = false;
        lindwurmPoly = null;
        lindwurmArenaRects = [];
        lindwurmGrandPolys.Clear();
        lindwurmSerpentine = null;
        lindwurmBursts.Clear();
        lindwurmViscerals.Clear();
        lindwurmSplatterActivation = default;
        lindwurmVenoms.Clear();
        lindwurmFleshActivation = default;
        lindwurmFleshForwardMask = 0;
        lindwurmFleshBackwardMask = 0;
        lindwurmCoilActive = false;
        lindwurmCoilAoe = null;
        lindwurmBursting.Clear();
        lindwurmShared.Clear();
        Array.Clear(lindwurmDirectedOffsets);
        lindwurmDirected.Clear();
    }

    private void ResetLindwurmDefaultArena()
    {
        lindwurmCustomArena = false;
        lindwurmRadius = 20;
        Center = LindwurmNormalArena.DefaultCenter;
        Arena = LindwurmNormalArena.DefaultShape;
        lindwurmPoly = LindwurmNormalArena.DefaultPolygon();
    }

    private void LindwurmMap(byte index, uint state)
    {
        if (!IsLindwurmNormal || !Active) return;
        if (index == 0x00)
        {
            switch (state)
            {
                case 0x00020001u:
                    SetBroken([new(85f, 0f, 107.5f), new(95f, 0f, 92.5f), new(105f, 0f, 107.5f), new(115f, 0f, 92.5f)]);
                    break;
                case 0x02000100u:
                    SetBroken([new(85f, 0f, 92.5f), new(95f, 0f, 107.5f), new(105f, 0f, 92.5f), new(115f, 0f, 107.5f)]);
                    break;
                case 0x00200010u or 0x08000400u:
                    Array.Resize(ref lindwurmArenaRects, 5);
                    lindwurmArenaRects[4] = (Center, 20f, 5f);
                    ApplyRects();
                    break;
                case 0x10000004u or 0x00080004u or 0x00800004u or 0x80000004u:
                    ResetLindwurmDefaultArena();
                    break;
            }
            return;

            void SetBroken(Vector3[] positions)
            {
                lindwurmGrandPolys.Clear();
                lindwurmArenaRects = new (Vector3, float, float)[4];
                for (var i = 0; i < 4; ++i)
                    lindwurmArenaRects[i] = (positions[i], 5f, 7.5f);
                ApplyRects();
            }

            void ApplyRects()
            {
                var (shape, center, radius, poly) = LindwurmNormalArena.BuildRects(lindwurmArenaRects);
                Arena = shape;
                Center = center;
                lindwurmRadius = radius;
                lindwurmPoly = poly;
                lindwurmCustomArena = true;
            }
        }
        if (index == 0x0A)
        {
            lindwurmCoilActive = state != 0x00010001u;
        }
        else if (index is >= 0x02 and <= 0x09 && state == 0x00010001u)
        {
            lindwurmCoilActive = true;
            ApplyCruelCoilArena(index);
        }
    }

    private void ApplyCruelCoilArena(int state)
    {
        var (shape, center, radius, poly) = LindwurmNormalArena.BuildCruelCoil(Center, state);
        Arena = shape;
        Center = center;
        lindwurmRadius = radius;
        lindwurmPoly = poly;
        lindwurmCustomArena = true;
    }

    private void LindwurmAnimation(ulong source, uint state)
    {
        if (!IsLindwurmNormal || !Active || state != 0x00100020u) return;
        if (Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EBF29 } actor) return;
        var pos = LindwurmQuantized(actor.Actor.Position);
        lindwurmBursts.Add(new(++serial, LindwurmRule("Burst"), actor, pos, 0, Now.AddSeconds(6.6d))
        {
            ShapeOverride = LindwurmBurstCircle,
        });
    }

    private void LindwurmIcon(BozjaActor actor, uint icon)
    {
        if (!IsLindwurmNormal || !Active || Primary == null) return;
        switch (icon)
        {
            case 344:
                lindwurmViscerals.Add(new(++serial, LindwurmRule("VisceralBurst"), actor, actor.Actor.Position, 0, Now.AddSeconds(5d))
                {
                    Target = actor,
                    ShapeOverride = LindwurmVisceralCircle,
                });
                break;
            case 376:
                lindwurmVenoms.Add(new(++serial, LindwurmRule("VenomousScourge"), actor, actor.Actor.Position, 0, Now.AddSeconds(5d))
                {
                    Target = actor,
                    ShapeOverride = LindwurmVenomCircle,
                });
                break;
            case 139:
                lindwurmBursting.Add(new(++serial, LindwurmRule("BurstingGrotesquerie"), actor, actor.Actor.Position, 0, Now.AddSeconds(5d))
                {
                    Target = actor,
                    ShapeOverride = LindwurmVenomCircle,
                });
                break;
            case 93:
                lindwurmShared.Add(new(++serial, LindwurmRule("SharedGrotesquerie"), actor, actor.Actor.Position, 0, Now.AddSeconds(5d))
                {
                    Target = actor,
                    ShapeOverride = LindwurmVisceralCircle,
                });
                break;
            case 354:
                var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
                if (slot is >= 0 and < 64 && lindwurmDirectedOffsets[slot] is var extra && extra != 0)
                    lindwurmDirected.Add((actor, extra, Now.AddSeconds(5.5d), ++serial));
                break;
        }
    }

    private void LindwurmStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsLindwurmNormal || !Active) return;
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        switch (status.Id)
        {
            case 2518 when gain:
                ApplyCruelCoilArena(0);
                break;
            case 4747 when slot is >= 0 and < 64:
                var bitF = 1UL << slot;
                if (gain) { lindwurmFleshForwardMask |= bitF; lindwurmFleshActivation = status.ExpiresAt; }
                else lindwurmFleshForwardMask &= ~bitF;
                break;
            case 4748 when slot is >= 0 and < 64:
                var bitB = 1UL << slot;
                if (gain) { lindwurmFleshBackwardMask |= bitB; lindwurmFleshActivation = status.ExpiresAt; }
                else lindwurmFleshBackwardMask &= ~bitB;
                break;
            case 4749 when !gain:
                lindwurmBursting.Clear();
                break;
            case 2056 when gain && slot is >= 0 and < 64 && status.Param is >= 0x408 and <= 0x40B:
                lindwurmDirectedOffsets[slot] = status.Param;
                break;
        }
    }

    private void LindwurmUntargetable(BozjaActor actor)
    {
        if (!IsLindwurmNormal || !ReferenceEquals(actor, Primary)) return;
        lindwurmSerpentine = null;
        Casts.RemoveAll(c => c.Rule.Component == "RavenousReach");
        lindwurmFleshForwardMask = 0;
        lindwurmFleshBackwardMask = 0;
    }

    private bool StartLindwurmNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsLindwurmNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "SerpentineScourge" when spell.ActionId is 46181 or 46182:
                var pos = LindwurmQuantized(new(spell.ActionId == 46181 ? 90f : 110f, 0f, 85f));
                lindwurmSerpentine = new(++serial, rule, actor, pos, -0.003f * (MathF.PI / 180f), Now.AddSeconds(7.5d))
                {
                    ShapeOverride = LindwurmSerpRect,
                };
                break;
            case "RavenousReach" when spell.ActionId == 46189:
                Casts.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor))
                {
                    ShapeOverride = LindwurmReachCone,
                });
                break;
            case "Splattershed" when spell.ActionId is 47552 or 48096:
                lindwurmSplatterActivation = Activation(actor, 2.3d);
                break;
            case "MindlessFleshBig" when spell.ActionId == 48095:
                Casts.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor))
                {
                    ShapeOverride = LindwurmFleshBigRect,
                });
                break;
            case "CruelCoil" when spell.ActionId == 46198:
                lindwurmCoilAoe = new(++serial, rule, actor, LindwurmQuantized(Center), 0, Activation(actor))
                {
                    ShapeOverride = LindwurmCruelCircle,
                };
                break;
        }
        return true;
    }

    private bool FinishLindwurmNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsLindwurmNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component is "RavenousReach" or "MindlessFleshBig" && rule.Actions.Contains(spell.ActionId))
            Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
        return true;
    }

    private void LindwurmEffect(BozjaActor? caster, uint action, ulong target)
    {
        if (!IsLindwurmNormal || !Active) return;
        switch (action)
        {
            case 47547:
                lindwurmSerpentine = null;
                break;
            case 46191:
                lindwurmBursts.Clear();
                break;
            case 46227:
                RemoveSpreadOrStack(lindwurmViscerals, target);
                break;
            case 47557 or 48097:
                lindwurmSplatterActivation = default;
                break;
            case 46202 or 46203 when caster != null:
                lindwurmGrandPolys.Add(caster.Actor.Position with { Y = 0 });
                var (shape, center, radius, poly) = LindwurmNormalArena.BuildPolygons(lindwurmGrandPolys, 2f, 16);
                Arena = shape;
                Center = center;
                lindwurmRadius = radius;
                lindwurmPoly = poly;
                lindwurmCustomArena = true;
                break;
            case 46208:
                RemoveSpreadOrStack(lindwurmVenoms, target);
                break;
            case 46195:
                lindwurmCoilActive = false;
                ApplyCruelCoilArena(0);
                break;
            case 46199:
                lindwurmCoilActive = false;
                lindwurmCoilAoe = null;
                ResetLindwurmDefaultArena();
                break;
            case 46211 or 48371:
                RemoveSpreadOrStack(lindwurmBursting, target);
                break;
            case 46212:
                RemoveSpreadOrStack(lindwurmShared, target);
                break;
            case 46213:
                lindwurmDirected.Clear();
                break;
        }

        static void RemoveSpreadOrStack(List<BozjaCast> list, ulong targetId)
        {
            var idx = list.FindIndex(s => s.Target!.Actor.Id == targetId);
            if (idx >= 0) list.RemoveAt(idx);
            else if (list.Count != 0) list.RemoveAt(0);
        }
    }

    private void UpdateLindwurmNormal()
    {
        if (!IsLindwurmNormal) return;
        lindwurmViscerals.RemoveAll(s => s.Target!.Actor.Dead);
        lindwurmVenoms.RemoveAll(s => s.Target!.Actor.Dead);
        lindwurmBursting.RemoveAll(s => s.Target!.Actor.Dead);
        lindwurmShared.RemoveAll(s => s.Target!.Actor.Dead);
    }

    private bool LindwurmInBounds(Vector3 pos)
        => lindwurmCustomArena
            ? LindwurmPoly.Contains(pos.X - Center.X, pos.Z - Center.Z)
            : Arena.Contains(pos, 0);

    private IEnumerable<BozjaAoe> LindwurmVisible(BozjaRule rule)
    {
        if (!IsLindwurmNormal) yield break;
        switch (rule.Component)
        {
            case "SerpentineScourge" when lindwurmSerpentine != null:
                yield return new(lindwurmSerpentine, false, lindwurmSerpentine.Activation.AddSeconds(-4.5d) <= Now);
                break;
            case "RavenousReach":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false, c.Activation.AddSeconds(-7d) <= Now);
                break;
            case "Burst":
                foreach (var b in lindwurmBursts) yield return new(b, false, true);
                break;
            case "MindlessFleshBig":
                var first = Casts.FirstOrDefault(c => c.Rule == rule);
                if (first != null && first.Activation.AddSeconds(-9d) < Now)
                    foreach (var c in Casts.Where(c => c.Rule == rule))
                        yield return new(c, false, true);
                break;
            case "CruelCoil" when lindwurmCoilAoe != null:
                yield return new(lindwurmCoilAoe, false, lindwurmCoilActive);
                break;
        }
    }

    internal IEnumerable<BozjaAoe> LindwurmDirectedViews(BozjaRule rule)
    {
        if (!IsLindwurmNormal || !Active || rule.Component != "DirectedGrotesquerie") yield break;
        foreach (var (source, extra, activation, gen) in lindwurmDirected)
        {
            if (source.Actor.Dead) continue;
            var offset = ((extra - 0x408) * -90f) * (MathF.PI / 180f);
            yield return new(new(gen, rule, source, source.Actor.Position, source.Actor.Rotation + offset, activation)
            {
                Target = source,
                ShapeOverride = LindwurmDirectedCone,
            }, false, true);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> LindwurmMovements(BozjaActor viewer)
    {
        if (!IsLindwurmNormal || !Active) yield break;
        var slot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 64) yield break;
        var bit = 1UL << slot;
        var fwd = (lindwurmFleshForwardMask & bit) != 0;
        var bwd = (lindwurmFleshBackwardMask & bit) != 0;
        if (!fwd && !bwd) yield break;
        var rot = fwd ? viewer.Actor.Rotation : viewer.Actor.Rotation + MathF.PI;
        var (sin, cos) = Math.SinCos(rot);
        var dirX = (float)sin;
        var dirZ = (float)cos;
        var from = viewer.Actor.Position with { Y = 0 };
        var dist = MathF.Min(15f, (lindwurmCustomArena
            ? LindwurmPoly.Raycast(from.X - Center.X, from.Z - Center.Z, dirX, dirZ)
            : SquareRay(from.X - Center.X, from.Z - Center.Z, dirX, dirZ, 20f, 15f)) + 0.001f);
        yield return (from, from + new Vector3(dist * dirX, 0, dist * dirZ));
    }

    internal Vector3? LindwurmProjectedMarker(Vector3 from, Vector3 to)
    {
        if (Arena.Contains(to, 0)) return to;
        var dx = to.X - from.X;
        var dz = to.Z - from.Z;
        var length = MathF.Sqrt(dx * dx + dz * dz);
        if (length <= 0) return null;
        var dirX = dx / length;
        var dirZ = dz / length;
        var ray = lindwurmCustomArena
            ? LindwurmPoly.Raycast(from.X - Center.X, from.Z - Center.Z, dirX, dirZ)
            : SquareRay(from.X - Center.X, from.Z - Center.Z, dirX, dirZ, 20f, 15f);
        return ray <= length ? from + new Vector3(ray * dirX, 0, ray * dirZ) : to;
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> LindwurmDirections(BozjaActor viewer)
    {
        if (!IsLindwurmNormal || !Active) yield break;
        var slot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
        if (slot is >= 0 and < 64)
        {
            var bit = 1UL << slot;
            var fwd = (lindwurmFleshForwardMask & bit) != 0;
            var bwd = (lindwurmFleshBackwardMask & bit) != 0;
            if ((fwd || bwd) && !WindImmune(viewer, lindwurmFleshActivation))
            {
                var rot = viewer.Actor.Rotation;
                var moveAngle = fwd ? rot : rot + MathF.PI;
                var (sin, cos) = Math.SinCos(moveAngle);
                var mX = (float)sin;
                var mZ = (float)cos;
                // Orthogonal left in BossMod: (mZ, -mX)
                var oX = mZ;
                var oZ = -mX;
                const float distSq = 15f * 15f;
                const float radiusSq = 12f * 12f;
                const float diffSq = distSq - radiusSq;
                foreach (var burst in lindwurmBursts)
                {
                    var dx = burst.Origin.X - viewer.Actor.Position.X;
                    var dz = burst.Origin.Z - viewer.Actor.Position.Z;
                    var dist = MathF.Sqrt(dx * dx + dz * dz);
                    if (dist is <= 12f or >= 27f) continue;
                    var forward = dx * mX + dz * mZ;
                    var sideways = dx * oX + dz * oZ;
                    var centerAngle = MathF.Atan2(sideways, forward);
                    var half = MathF.Acos(Math.Clamp((dist * dist + diffSq) / (2f * dist * 15f), -1f, 1f));
                    yield return (centerAngle, half, lindwurmFleshActivation);
                }

                var centerOffset = new Vector2(viewer.Actor.Position.X - Center.X, viewer.Actor.Position.Z - Center.Z);
                foreach (var dir in LindwurmNormalArena.ForbiddenDirections(
                    LindwurmPoly, centerOffset, fwd ? 0f : MathF.PI, lindwurmFleshActivation, 15f, 1f))
                    yield return dir;
            }
        }

        if (lindwurmDirected.Any(d => ReferenceEquals(d.Source, viewer) && !d.Source.Actor.Dead))
        {
            var entry = lindwurmDirected.First(d => ReferenceEquals(d.Source, viewer) && !d.Source.Actor.Dead);
            var offset = ((entry.Extra - 0x408) * -90f) * (MathF.PI / 180f);
            var halfAngle = 15f * (MathF.PI / 180f);
            foreach (var member in Members())
            {
                var dx = member.Actor.Position.X - viewer.Actor.Position.X;
                var dz = member.Actor.Position.Z - viewer.Actor.Position.Z;
                yield return (MathF.Atan2(dx, dz) - offset, halfAngle, entry.Activation);
            }
        }
    }

    private IEnumerable<BozjaHint> LindwurmHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsLindwurmNormal) yield break;
        switch (rule.Component)
        {
            case "VisceralBurst":
                foreach (var h in UniformSpreadHints(viewer, lindwurmViscerals, 6f)) yield return h;
                break;
            case "VenomousScourge":
                foreach (var h in UniformSpreadHints(viewer, lindwurmVenoms, 5f)) yield return h;
                break;
            case "BurstingGrotesquerie":
                foreach (var h in UniformSpreadHints(viewer, lindwurmBursting, 5f)) yield return h;
                break;
            case "SharedGrotesquerie":
                foreach (var h in UniformStackHints(viewer, lindwurmShared, 6f)) yield return h;
                break;
            case "CruelCoil":
                if (lindwurmCoilAoe != null && lindwurmCoilActive && lindwurmCoilAoe.Contains(viewer.Actor.Position))
                    yield return new("Run out of snek!");
                break;
            case "FleshTele":
                var movements = LindwurmMovements(viewer).ToArray();
                if (movements.Length != 0 && !WindImmune(viewer, lindwurmFleshActivation) && LindwurmFleshUnsafe(movements[0].To))
                    yield return new("About to be knocked into danger!");
                break;
            case "DirectedGrotesquerie":
                var active = lindwurmDirected.Where(d => !d.Source.Actor.Dead).ToArray();
                if (active.Length != 0)
                {
                    var isBaiter = active.Any(d => ReferenceEquals(d.Source, viewer));
                    if (isBaiter)
                    {
                        var bait = active.First(d => ReferenceEquals(d.Source, viewer));
                        var offset = ((bait.Extra - 0x408) * -90f) * (MathF.PI / 180f);
                        var clips = Members().Any(m => !ReferenceEquals(m, viewer)
                            && DungeonSourceGeometry.Contains(LindwurmDirectedCone, viewer.Actor.Position,
                                viewer.Actor.Rotation + offset, m.Actor.Position));
                        if (clips) yield return new("Bait away from raid!");
                    }
                    foreach (var other in active)
                    {
                        if (ReferenceEquals(other.Source, viewer)) continue;
                        var offset = ((other.Extra - 0x408) * -90f) * (MathF.PI / 180f);
                        if (DungeonSourceGeometry.Contains(LindwurmDirectedCone, other.Source.Actor.Position,
                            other.Source.Actor.Rotation + offset, viewer.Actor.Position))
                        {
                            yield return new("GTFO from baited aoe!");
                            break;
                        }
                    }
                    if (isBaiter) yield return new("Bait away!");
                }
                break;
        }
    }

    private bool LindwurmFleshUnsafe(Vector3 pos)
    {
        if (!LindwurmInBounds(pos)) return true;
        foreach (var reach in Casts.Where(c => c.Rule.Component == "RavenousReach"))
            if (reach.Contains(pos))
                return true;
        foreach (var burst in lindwurmBursts)
            if (DistanceSquared(burst.Origin, pos) <= 144f)
                return true;
        return false;
    }

    private IEnumerable<string> LindwurmGlobalHints(BozjaRule rule)
    {
        if (!IsLindwurmNormal) yield break;
        if (rule.Component == "Splattershed" && lindwurmSplatterActivation != default)
            yield return "Raidwide";
    }

    private IEnumerable<BozjaZone> LindwurmNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsLindwurmNormal) yield break;
        switch (rule.Component)
        {
            case "SerpentineScourge" or "RavenousReach" or "Burst" or "MindlessFleshBig" or "CruelCoil":
                foreach (var aoe in LindwurmVisible(rule))
                    if (aoe.Risky)
                        yield return new($"lindwurm/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "VisceralBurst":
                foreach (var z in UniformSpreadNavigation(viewer, "lindwurm/visceral", rule, lindwurmViscerals, 6f)) yield return z;
                break;
            case "VenomousScourge":
                foreach (var z in UniformSpreadNavigation(viewer, "lindwurm/venom", rule, lindwurmVenoms, 5f)) yield return z;
                break;
            case "BurstingGrotesquerie":
                foreach (var z in UniformSpreadNavigation(viewer, "lindwurm/bursting", rule, lindwurmBursting, 5f)) yield return z;
                break;
            case "SharedGrotesquerie":
                foreach (var z in UniformStackNavigation(viewer, "lindwurm/shared", rule, lindwurmShared, 6f)) yield return z;
                break;
            case "DirectedGrotesquerie":
                foreach (var (source, extra, activation, gen) in lindwurmDirected)
                {
                    if (source.Actor.Dead || ReferenceEquals(source, viewer)) continue;
                    var offset = ((extra - 0x408) * -90f) * (MathF.PI / 180f);
                    yield return new($"lindwurm/directed/{gen}", rule.Component, activation,
                        LindwurmDirectedCone, source.Actor.Position, source.Actor.Rotation + offset);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> LindwurmDamage(BozjaRule rule)
    {
        if (!IsLindwurmNormal) yield break;
        switch (rule.Component)
        {
            case "VisceralBurst" when lindwurmViscerals.Count != 0:
                if (Mask(lindwurmViscerals.Select(s => s.Target!)) is var visMask && visMask != 0)
                    yield return new(visMask, lindwurmViscerals[0].Activation, "Raidwide");
                break;
            case "Splattershed" when lindwurmSplatterActivation != default:
                yield return new(PartyMask(_ => true), lindwurmSplatterActivation, "Raidwide");
                break;
            case "VenomousScourge" when lindwurmVenoms.Count != 0:
                if (Mask(lindwurmVenoms.Select(s => s.Target!)) is var venMask && venMask != 0)
                    yield return new(venMask, lindwurmVenoms[0].Activation, "Raidwide");
                break;
            case "BurstingGrotesquerie" when lindwurmBursting.Count != 0:
                if (Mask(lindwurmBursting.Select(s => s.Target!)) is var burMask && burMask != 0)
                    yield return new(burMask, lindwurmBursting[0].Activation, "Raidwide");
                break;
        }

        ulong Mask(IEnumerable<BozjaActor> targets)
        {
            ulong mask = 0;
            foreach (var t in targets)
                if (Party.FirstOrDefault(p => p.EntityId == t.Actor.Id)?.Slot is >= 0 and < 64 and var s)
                    mask |= 1UL << s;
            return mask;
        }
    }
}
