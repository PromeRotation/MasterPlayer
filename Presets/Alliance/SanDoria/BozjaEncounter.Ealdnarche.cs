using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsEaldnarche => Definition == EaldnarcheCatalog.Definition;
    internal bool HasEaldnarcheDrawing => IsEaldnarche && !Completed && Primary != null;

    private static readonly Vector3 EaldDefaultCenter = new(800f, 0f, -800f);
    private static readonly IGeometryShape EaldDefaultArena = new RectangleGeometry(EaldDefaultCenter, 0f, 48f, 48f);
    private static readonly GeometryTemplate EaldUranosCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate EaldSleepgaRect = RayRectangleTemplate.Symmetric(70f, 70f);
    private static readonly GeometryTemplate EaldGaeaRect = RayRectangleTemplate.Symmetric(24f, 4f);
    private static readonly GeometryTemplate EaldOmegaCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate EaldOmegaNavCircle = new CircleTemplate(7f);
    private static readonly GeometryTemplate EaldDuplicateRect = RayRectangleTemplate.Symmetric(16f, 16f);
    private static readonly GeometryTemplate EaldStellarCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate EaldLevinCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate EaldTornadoObstacle = new CircleTemplate(3f);
    private static readonly GeometryTemplate EaldTornadoCapsule = new BozjaCapsuleTemplate(3f, 5f);
    private static readonly (float Length, double Seconds)[] EaldTornadoDangerCapsules =
    [
        (2.5f, 1.1d),
        (5f, 3d),
        (10f, 10d),
        (15f, double.MaxValue),
    ];
    private static readonly GeometryTemplate[] EaldFloodShapes =
    [
        new CircleTemplate(8f),
        new DonutTemplate(8f, 16f),
        new DonutTemplate(16f, 24f),
        new DonutTemplate(24f, 32f),
    ];
    private static readonly (int Dr, int Dc)[] EaldCrossOffsets =
    [
        (0, 0), (-1, 0), (1, 0), (0, -1), (0, 1),
    ];

    private float ealdSampleRadius = 24f;
    private readonly List<int> ealdRemovedTiles = [];
    private ClipperPolygon? ealdArenaPoly;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> ealdUranosBaits = [];
    private DateTime ealdEmpyrealRwActivation;
    private int ealdEmpyrealRwCasts;
    private BozjaCast? ealdSleepgaAoe;
    private readonly List<BozjaActor> ealdSleepAffected = [];
    private readonly List<BozjaActor> ealdParalysisAffected = [];
    private readonly List<(Vector3 Next, Vector3 Advance, DateTime NextExplosion, int ExplosionsLeft, float Rotation, long Generation)> ealdGaeaLines = [];
    private readonly List<(BozjaActor Target, DateTime Activation, long Generation)> ealdOmegaSpreads = [];
    private bool ealdDuplicateP2;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Generation)> ealdDuplicates = [];
    private readonly List<(BozjaActor Target, DateTime Activation, long Generation)> ealdStellarStacks = [];
    private (Vector3 Origin, DateTime Activation, int Stage, long Generation)? ealdFloodSeq;
    private readonly List<BozjaCast> ealdTornadoFlareBursts = [];
    private BozjaCast? ealdTornadoPull;
    private readonly List<(BozjaActor Enemy, BozjaActor Player, DateTime Activation)> ealdLevinBaits = [];

    private BozjaRule EaldRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float EaldExtraCastTime(uint actionId) => actionId switch
    {
        44369 or 44397 or 44371 or 44380 or 44407 or 44405 or 44402 => 1f,
        _ => 0f,
    };

    private void ClearEaldnarche()
    {
        ealdSampleRadius = 24f;
        ealdArenaPoly = null;
        if (IsEaldnarche)
        {
            Arena = EaldDefaultArena;
            Center = EaldDefaultCenter;
        }
        ealdRemovedTiles.Clear();
        ealdUranosBaits.Clear();
        ealdEmpyrealRwActivation = default;
        ealdEmpyrealRwCasts = 0;
        ealdSleepgaAoe = null;
        ealdSleepAffected.Clear();
        ealdParalysisAffected.Clear();
        ealdGaeaLines.Clear();
        ealdOmegaSpreads.Clear();
        ealdDuplicateP2 = false;
        ealdDuplicates.Clear();
        ealdStellarStacks.Clear();
        ealdFloodSeq = null;
        ealdTornadoFlareBursts.Clear();
        ealdTornadoPull = null;
        ealdLevinBaits.Clear();
    }

    private void UpdateEaldArena()
    {
        var count = ealdRemovedTiles.Count;
        if (count is 2 or 3)
            return;
        if (count == 0)
        {
            ealdArenaPoly = null;
            Arena = EaldDefaultArena;
            Center = EaldDefaultCenter;
            ealdSampleRadius = 24f;
            return;
        }
        var squares = new Vector2[count][];
        for (var i = 0; i < count; ++i)
        {
            var tile = ealdRemovedTiles[i];
            var tc = new Vector3(784f + tile % 3 * 16f, 0f, -816f + tile / 3 * 16f);
            squares[i] = BlackCatNormalArena.RectangleContour(tc, 8f, 8f);
        }
        var poly = ClipperPolygon.Difference([BlackCatNormalArena.RectangleContour(EaldDefaultCenter, 24f, 24f)], squares,
            out var center, out _, out _, out var radius);
        ealdArenaPoly = poly;
        Arena = poly.ToArenaGeometry(center);
        Center = center;
        ealdSampleRadius = radius > 0f ? radius : 24f;
    }

    private void EaldMap(byte index, uint state)
    {
        if (!IsEaldnarche || !Active)
            return;
        if (index is >= 0x1A and <= 0x22)
        {
            var tile = index - 0x1A;
            if (state is 0x02000004u or 0x00040004u)
            {
                ealdRemovedTiles.Add(tile);
                UpdateEaldArena();
            }
            else if (state is 0x01000001u or 0x04000001u or 0x00200001u)
            {
                ealdRemovedTiles.Remove(tile);
                UpdateEaldArena();
            }
            return;
        }
        switch (index)
        {
            case >= 0x2C and <= 0x34 when !ealdDuplicateP2 && state == 0x00020001u || ealdDuplicateP2 && state == 0x00080010u:
            {
                var tile = index - 0x2C;
                AddDuplicateCross(tile / 3, tile % 3);
                break;
            }
            case >= 0x35 and <= 0x3D:
                switch (state)
                {
                    case 0x00080010u:
                    {
                        var tile2 = index - 0x35;
                        AddDuplicateCross(tile2 / 3, tile2 % 3);
                        break;
                    }
                    case 0x00020001u:
                    {
                        var tile3 = index - 0x35;
                        var origin = new Vector3(784f + tile3 % 3 * 16f, 0f, -816f + tile3 / 3 * 16f - 8f);
                        ealdDuplicates.Add((origin, 0f, Now.AddSeconds(7.8d), ++serial));
                        break;
                    }
                }
                break;
            case 0x24 when state == 0x00200040u:
                ealdDuplicateP2 = true;
                break;
        }

        void AddDuplicateCross(int row, int col)
        {
            var act = Now.AddSeconds(ealdDuplicateP2 ? 11.1d : 10.4d);
            var rot = -0.003f * (MathF.PI / 180f);
            for (var i = 0; i < EaldCrossOffsets.Length; ++i)
            {
                var nr = row + EaldCrossOffsets[i].Dr;
                var nc = col + EaldCrossOffsets[i].Dc;
                if (nr is >= 0 and < 3 && nc is >= 0 and < 3)
                {
                    var origin = DungeonEncounter.QuantizedDungeonPosition(new(784f + nc * 16f, 0f, -816f + nr * 16f - 8f));
                    ealdDuplicates.Add((origin, rot, act, ++serial));
                }
            }
        }
    }

    private void EaldIcon(BozjaActor actor, uint icon)
    {
        if (!IsEaldnarche || !Active)
            return;
        switch (icon)
        {
            case 466:
                ealdOmegaSpreads.Add((actor, Now.AddSeconds(5.1d), ++serial));
                break;
            case 608:
                ealdStellarStacks.Add((actor, Now.AddSeconds(5.1d), ++serial));
                break;
        }
    }

    private void EaldStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsEaldnarche || !Active)
            return;
        var list = status.Id == 3466 ? ealdSleepAffected : status.Id == 3463 ? ealdParalysisAffected : null;
        if (list == null)
            return;
        if (gain)
        {
            if (!list.Contains(actor))
                list.Add(actor);
        }
        else if (!actor.Statuses.Any(s => s?.Id == status.Id))
            list.Remove(actor);
    }

    private void EaldTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!IsEaldnarche || !Active || tether.Id != 6)
            return;
        if (!Actors.TryGetValue(tether.Target, out var target))
            return;
        var sourceIsParty = Party.Any(p => p.EntityId == source.Actor.Id);
        var (player, enemy) = sourceIsParty ? (source, target) : (target, source);
        if (remove)
            ealdLevinBaits.RemoveAll(b => ReferenceEquals(b.Enemy, enemy) && ReferenceEquals(b.Player, player));
        else
            ealdLevinBaits.Add((enemy, player, Now));
    }

    private bool StartEaldnarche(BozjaActor actor, BozjaRule rule)
    {
        if (!IsEaldnarche)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        var castRot = spell.Rotation ?? actor.Actor.Rotation;
        switch (rule.Component)
        {
            case "UranosCascade" when aid == 44370:
                if (Actors.TryGetValue(spell.TargetId, out var uranosTarget))
                    ealdUranosBaits.Add((actor, uranosTarget, Activation(actor), ++serial));
                return true;
            case "EmpyrealVortexRW" when aid == 44397:
                ealdEmpyrealRwActivation = Activation(actor, 1d);
                return true;
            case "Sleepga" when aid == 44375:
                if (Primary != null && DistanceSquared(Primary.Actor.Position, actor.Actor.Position) > 0.01f && castRot != Primary.Actor.Rotation)
                    ealdSleepgaAoe = new(++serial, rule, actor, spell.Location, castRot, Activation(actor, 6.5d))
                    {
                        ShapeOverride = EaldSleepgaRect,
                    };
                return true;
            case "Sleepga":
                return true;
            case "GaeaStream" when aid == 44372:
            {
                var advance = 4f * WindurstArenaHelper.Direction(KirinRoundAngle(actor.Actor.Rotation, 1f));
                ealdGaeaLines.Add((actor.Actor.Position, advance, Activation(actor), 6, castRot, ++serial));
                return true;
            }
            case "GaeaStream":
                return true;
            case "FloodConcentric" when aid == 44391:
                ealdFloodSeq = (spell.Location, Activation(actor), 0, ++serial);
                return true;
            case "FloodConcentric":
                return true;
            case "TornadoPull" when aid == 44395:
                ealdTornadoPull = new(++serial, rule, actor, spell.Location, castRot, Activation(actor));
                return true;
            case "TornadoFlareBurst":
                ealdTornadoFlareBursts.Add(new(++serial, rule, actor, spell.Location, castRot, Activation(actor)));
                return false;
            case "QuakeFreeze":
            case "Duplicate":
                return false;
        }
        return false;
    }

    private bool FinishEaldnarche(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsEaldnarche)
            return false;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "EmpyrealVortexRW":
                return true;
            case "UranosCascade" when aid == 44370:
                ealdUranosBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                return true;
            case "Sleepga":
                if (aid == 44376)
                    ealdSleepgaAoe = null;
                return true;
            case "GaeaStream" when aid is 44372 or 44373:
            {
                var pos = actor.Actor.Position;
                for (var i = 0; i < ealdGaeaLines.Count; ++i)
                {
                    var line = ealdGaeaLines[i];
                    if (DistanceSquared(line.Next, pos) <= 1f)
                    {
                        var left = line.ExplosionsLeft - 1;
                        if (left <= 0)
                            ealdGaeaLines.RemoveAt(i);
                        else
                            ealdGaeaLines[i] = (line.Next + line.Advance, line.Advance, Now.AddSeconds(2.1d), left, line.Rotation, line.Generation);
                        break;
                    }
                }
                return true;
            }
            case "Duplicate" when aid is 44408 or 44406:
                ealdDuplicates.Clear();
                return false;
            case "QuakeFreeze" when aid is 44388 or 44389:
            {
                var pos = spell.Location;
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = Math.SinCos(rot);
                var fx = (float)sin;
                var fz = (float)cos;
                for (var i = 0; i < 9; ++i)
                {
                    var cx = 784f + i % 3 * 16f;
                    var cz = -816f + i / 3 * 16f;
                    var dx = cx - pos.X;
                    var dz = cz - pos.Z;
                    var along = dx * fx + dz * fz;
                    var side = MathF.Abs(dx * fz - dz * fx);
                    if (along is >= 0f and <= 16f && side <= 24f)
                        ealdRemovedTiles.Add(i);
                }
                UpdateEaldArena();
                return false;
            }
            case "FloodConcentric":
                if (ealdFloodSeq is { } seq)
                {
                    var order = aid switch { 44391 => 0, 44392 => 1, 44393 => 2, 44394 => 3, _ => -1 };
                    if (order >= 0 && seq.Stage == order && DistanceSquared(seq.Origin, spell.Location) <= 1f)
                    {
                        var next = seq.Stage + 1;
                        ealdFloodSeq = next >= 4 ? null : (spell.Location, Now.AddSeconds(2d), next, seq.Generation);
                    }
                }
                return true;
            case "TornadoPull" when aid == 44395:
                if (ealdTornadoPull != null && ReferenceEquals(ealdTornadoPull.Source, actor))
                    ealdTornadoPull = null;
                return true;
            case "TornadoFlareBurst":
                ealdTornadoFlareBursts.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return false;
        }
        return false;
    }

    private void EaldEffect(uint action)
    {
        if (!IsEaldnarche || !Active)
            return;
        switch (action)
        {
            case 44399:
                if (++ealdEmpyrealRwCasts == 5)
                {
                    ealdEmpyrealRwCasts = 0;
                    ealdEmpyrealRwActivation = default;
                }
                break;
            case 44381:
                ealdOmegaSpreads.Clear();
                break;
            case 44404:
                ealdStellarStacks.Clear();
                break;
        }
    }

    private void UpdateEaldnarche()
    {
        if (!IsEaldnarche)
            return;
        for (var i = ealdSleepAffected.Count - 1; i >= 0; --i)
            if (ealdSleepAffected[i].Destroyed || !ealdSleepAffected[i].Statuses.Any(s => s?.Id == 3466))
                ealdSleepAffected.RemoveAt(i);
        for (var i = ealdParalysisAffected.Count - 1; i >= 0; --i)
            if (ealdParalysisAffected[i].Destroyed || !ealdParalysisAffected[i].Statuses.Any(s => s?.Id == 3463))
                ealdParalysisAffected.RemoveAt(i);
        for (var i = ealdLevinBaits.Count - 1; i >= 0; --i)
            if (ealdLevinBaits[i].Enemy.Destroyed || ealdLevinBaits[i].Enemy.Actor.Dead)
                ealdLevinBaits.RemoveAt(i);
    }

    private IEnumerable<BozjaActor> EaldTornados()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x493B && a.Actor.RenderFlags == 0);

    private IEnumerable<BozjaAoe> EaldVisible(BozjaRule rule)
    {
        if (!IsEaldnarche)
            yield break;
        switch (rule.Component)
        {
            case "Sleepga" when ealdSleepgaAoe != null:
                yield return new(ealdSleepgaAoe, false);
                break;
            case "GaeaStream":
            {
                var currentTime = Now;
                for (var i = 0; i < ealdGaeaLines.Count; ++i)
                {
                    var l = ealdGaeaLines[i];
                    var num = Math.Min(l.ExplosionsLeft, 2);
                    var pos = l.Next;
                    var time = l.NextExplosion > currentTime ? l.NextExplosion : currentTime;
                    for (var k = 1; k < num; ++k)
                    {
                        pos += l.Advance;
                        time = time.AddSeconds(2.1d);
                        yield return new(new(l.Generation + k, rule, Primary!, DungeonEncounter.QuantizedDungeonPosition(pos), l.Rotation, time)
                        {
                            ShapeOverride = EaldGaeaRect,
                        }, false);
                    }
                }
                for (var i = 0; i < ealdGaeaLines.Count; ++i)
                {
                    var l = ealdGaeaLines[i];
                    if (l.ExplosionsLeft != 0)
                        yield return new(new(l.Generation, rule, Primary!, DungeonEncounter.QuantizedDungeonPosition(l.Next), l.Rotation, l.NextExplosion)
                        {
                            ShapeOverride = EaldGaeaRect,
                        }, true);
                }
                break;
            }
            case "Duplicate":
                foreach (var d in ealdDuplicates)
                    yield return new(new(d.Generation, rule, Primary!, d.Origin, d.Rotation, d.Activation) { ShapeOverride = EaldDuplicateRect }, false);
                break;
            case "FloodConcentric" when ealdFloodSeq is { } seq:
                yield return new(new(seq.Generation, rule, Primary!, seq.Origin, 0f, seq.Activation) { ShapeOverride = EaldFloodShapes[seq.Stage] }, false);
                break;
            case "Tornado":
                foreach (var s in EaldTornados())
                    yield return new(new(s.BirthOrder, rule, s, s.Actor.Position, s.Actor.Rotation, default) { ShapeOverride = EaldTornadoCapsule }, false);
                break;
        }
    }

    internal IEnumerable<(Vector3 Origin, float Radius, bool Filled)> EaldBaitOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsEaldnarche || !Active || Primary is { Actor.Dead: true })
            yield break;
        switch (rule.Component)
        {
            case "UranosCascade":
                foreach (var (_, target, _, _) in ealdUranosBaits)
                    yield return (target.Actor.Position, 6f, !ReferenceEquals(target, viewer));
                break;
            case "OmegaJavelinSpread":
                foreach (var (target, _, _) in ealdOmegaSpreads)
                    yield return (target.Actor.Position, 6f, false);
                break;
            case "StellarBurst":
                foreach (var (target, _, _) in ealdStellarStacks)
                    yield return (target.Actor.Position, 5f, false);
                break;
        }
    }

    internal IEnumerable<BozjaActor> EaldLevinSources(BozjaActor viewer)
        => IsEaldnarche && Active ? ealdLevinBaits.Where(b => ReferenceEquals(b.Player, viewer)).Select(b => b.Enemy) : [];

    internal IEnumerable<(Vector3 From, Vector3 To)> EaldMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsEaldnarche || rule.Component != "TornadoPull" || ealdTornadoPull == null || WindImmune(viewer, ealdTornadoPull.Activation))
            yield break;
        var origin = viewer.Actor.Position;
        var center = ealdTornadoPull.Origin;
        var dx = center.X - origin.X;
        var dz = center.Z - origin.Z;
        var distToOrigin = MathF.Sqrt(dx * dx + dz * dz);
        var dist = Math.Min(16f, distToOrigin - 1f);
        if (dist <= 0f || distToOrigin <= 0f)
            yield break;
        var dirX = dx / distToOrigin;
        var dirZ = dz / distToOrigin;
        var ray = ealdArenaPoly != null
            ? ealdArenaPoly.Raycast(origin.X - Center.X, origin.Z - Center.Z, dirX, dirZ)
            : WindurstArenaHelper.IntersectRectBounds(origin - EaldDefaultCenter, new(dirX, 0f, dirZ), 24f, 24f);
        dist = Math.Min(dist, ray + 0.001f);
        if (dist <= 0f)
            yield break;
        yield return (origin, origin + dist * new Vector3(dirX, 0f, dirZ));
    }

    private IEnumerable<BozjaHint> EaldHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsEaldnarche)
            yield break;
        switch (rule.Component)
        {
            case "UranosCascade":
            {
                if (ealdUranosBaits.Any(b => ReferenceEquals(b.Target, viewer) && Members().Any(m =>
                    !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, b.Target.Actor.Position) <= 36f)))
                    yield return new("Bait away from raid!");
                if (ealdUranosBaits.Any(b => !ReferenceEquals(b.Target, viewer)
                    && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= 36f))
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "OmegaJavelinSpread":
                if (ealdOmegaSpreads.Any(s => ReferenceEquals(s.Target, viewer)))
                    yield return new("Spread!");
                else if (ealdOmegaSpreads.Any(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)) <= 36f))
                    yield return new("GTFO from spreads!");
                break;
            case "StellarBurst":
                if (ealdStellarStacks.Count != 0)
                {
                    var stack = ealdStellarStacks[0];
                    var pos = DungeonEncounter.QuantizedDungeonPosition(stack.Target.Actor.Position);
                    if (ReferenceEquals(stack.Target, viewer))
                    {
                        var numInside = Party.Count(p => p.Slot is >= 0 and < 64
                            && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } a
                            && DistanceSquared(a.Actor.Position, pos) <= 25f);
                        yield return new("Stack!", numInside < 24);
                    }
                    else
                    {
                        var isInside = DistanceSquared(viewer.Actor.Position, pos) <= 25f;
                        yield return new("Stack!", !isInside);
                    }
                }
                break;
            case "TornadoPull" when ealdTornadoPull != null && !WindImmune(viewer, ealdTornadoPull.Activation):
                if (EaldMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)
                    || ealdTornadoFlareBursts.Any(a => a.Contains(m.To))))
                    yield return new("About to be knocked into danger!");
                break;
            case "OrbitalLevin":
                if (ealdLevinBaits.Any(b => ReferenceEquals(b.Player, viewer)))
                    yield return new("Kite the add!");
                break;
            case "Sleep" when ealdSleepAffected.Count != 0:
                foreach (var h in CleansableHints(viewer, ealdSleepAffected, "Sleep", "put to sleep"))
                    yield return h;
                break;
            case "Paralysis" when ealdParalysisAffected.Count != 0:
                foreach (var h in CleansableHints(viewer, ealdParalysisAffected, "Paralysis", "paralyzed"))
                    yield return h;
                break;
        }

        IEnumerable<BozjaHint> CleansableHints(BozjaActor v, List<BozjaActor> list, string noun, string adjective)
        {
            var cleanser = v.Actor.ClassJob is 6 or 24 or 28 or 33 or 40 or 23;
            if (list.Contains(v))
                yield return new(cleanser ? $"Cleanse yourself! ({noun})." : $"You were {adjective}! Get cleansed fast.");
            else if (cleanser)
                foreach (var affected in list)
                    yield return new($"Cleanse {affected.Actor.Name}! ({noun})");
        }
    }

    private IEnumerable<BozjaZone> EaldNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsEaldnarche)
            yield break;
        switch (rule.Component)
        {
            case "UranosCascade" when Primary is { Actor.Dead: false }:
                foreach (var (_, target, act, gen) in ealdUranosBaits)
                {
                    if (!ReferenceEquals(target, viewer))
                        yield return new($"eald/uranos/{gen}", rule.Component, act, EaldUranosCircle, target.Actor.Position, 0f);
                    else
                        foreach (var m in Members())
                            if (!ReferenceEquals(m, viewer))
                                yield return new($"eald/uranos/own/{gen}/{m.BirthOrder}", rule.Component, act, EaldUranosCircle, m.Actor.Position, 0f);
                }
                break;
            case "Sleepga" when ealdSleepgaAoe != null:
                yield return new($"eald/sleepga/{ealdSleepgaAoe.Generation}", rule.Component, ealdSleepgaAoe.Activation,
                    ealdSleepgaAoe.Shape, ealdSleepgaAoe.Origin, ealdSleepgaAoe.Rotation);
                break;
            case "GaeaStream":
                for (var i = 0; i < ealdGaeaLines.Count; ++i)
                {
                    var l = ealdGaeaLines[i];
                    if (l.ExplosionsLeft != 0)
                        yield return new($"eald/gaea/{l.Generation}", rule.Component, l.NextExplosion, EaldGaeaRect,
                            DungeonEncounter.QuantizedDungeonPosition(l.Next), l.Rotation);
                }
                break;
            case "OmegaJavelinSpread" when Primary is { Actor.Dead: false }:
                foreach (var (target, act, gen) in ealdOmegaSpreads)
                {
                    if (!ReferenceEquals(target, viewer))
                        yield return new($"eald/omega/{gen}", rule.Component, act, EaldOmegaNavCircle,
                            DungeonEncounter.QuantizedDungeonPosition(target.Actor.Position), 0f);
                    else
                        foreach (var m in Members())
                            if (!ReferenceEquals(m, viewer) && ealdOmegaSpreads.All(s => !ReferenceEquals(s.Target, m)))
                                yield return new($"eald/omega/own/{gen}/{m.BirthOrder}", rule.Component, act, EaldOmegaNavCircle,
                                    DungeonEncounter.QuantizedDungeonPosition(m.Actor.Position), 0f);
                }
                break;
            case "StellarBurst" when Primary is { Actor.Dead: false } && ealdStellarStacks.Count != 0:
            {
                var (target, act, gen) = ealdStellarStacks[0];
                var targetPos = DungeonEncounter.QuantizedDungeonPosition(target.Actor.Position);
                if (ReferenceEquals(target, viewer))
                {
                    var buddies = Members()
                        .Where(m => !ReferenceEquals(m, viewer)
                            && ealdOmegaSpreads.All(s => !ReferenceEquals(s.Target, m))
                            && ealdStellarStacks.All(s => !ReferenceEquals(s.Target, m)))
                        .Select(m => m.Actor.Position)
                        .ToArray();
                    if (buddies.Length != 0)
                        yield return new($"eald/stellar/join/{gen}", rule.Component, act, null, default, 0f, buddies, JoinRadius: 2.5f);
                    break;
                }
                var isInside = DistanceSquared(viewer.Actor.Position, targetPos) <= 25f;
                var numInside = Party.Count(p => p.Slot is >= 0 and < 64
                    && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } a
                    && DistanceSquared(a.Actor.Position, targetPos) <= 25f);
                if (!isInside && numInside < 24 || isInside && numInside <= 24)
                    yield return new($"eald/stellar/{gen}", rule.Component, act,
                        new SanDoriaInvertedCircleTemplate(targetPos, 5f), targetPos, 0f);
                else
                    yield return new($"eald/stellar/{gen}", rule.Component, act,
                        EaldStellarCircle, targetPos, 0f);
                break;
            }
            case "Duplicate":
                foreach (var d in ealdDuplicates)
                    yield return new($"eald/dup/{d.Generation}", rule.Component, d.Activation, EaldDuplicateRect, d.Origin, d.Rotation);
                break;
            case "FloodConcentric" when ealdFloodSeq is { } seq:
                yield return new($"eald/flood/{seq.Generation}", rule.Component, seq.Activation, EaldFloodShapes[seq.Stage], seq.Origin, 0f);
                break;
            case "Tornado":
                foreach (var s in EaldTornados())
                {
                    var pos = s.Actor.Position;
                    var rot = s.Actor.Rotation;
                    foreach (var (len, sec) in EaldTornadoDangerCapsules)
                    {
                        var act = sec == double.MaxValue ? DateTime.MaxValue : Now.AddSeconds(sec);
                        yield return new($"eald/tornado/{s.BirthOrder}/{len}", rule.Component, act,
                            new BozjaCapsuleTemplate(3f, len), pos, rot);
                    }
                    yield return new($"eald/tornado/obs/{s.BirthOrder}", rule.Component, default, EaldTornadoObstacle, pos, 0f, Obstacle: true);
                }
                break;
            case "TornadoPull" when ealdTornadoPull != null && !WindImmune(viewer, ealdTornadoPull.Activation):
            {
                var origins = ealdTornadoFlareBursts.Select(a => a.Origin).ToArray();
                var tile = ealdRemovedTiles.Count != 0 ? ealdRemovedTiles[0] : 0;
                var centerTile = new Vector3(784f + tile % 3 * 16f, 0f, -816f + tile / 3 * 16f);
                yield return new($"eald/pull/{ealdTornadoPull.Generation}", rule.Component, ealdTornadoPull.Activation,
                    new SanDoriaTornadoPullTemplate(Center, 16f, origins, 6f, centerTile, 9f), Center, 0f);
                break;
            }
            case "OrbitalLevin":
                foreach (var (enemy, player, act) in ealdLevinBaits)
                    if (ReferenceEquals(player, viewer))
                        yield return new($"eald/levin/{enemy.BirthOrder}", rule.Component, act, EaldLevinCircle, enemy.Actor.Position, 0f);
                break;
        }
    }

    private IEnumerable<BozjaDamage> EaldDamage(BozjaRule rule)
    {
        if (!IsEaldnarche)
            yield break;
        switch (rule.Component)
        {
            case "UranosCascade" when ealdUranosBaits.Count != 0 && Primary is { Actor.Dead: false }:
            {
                ulong mask = 0;
                foreach (var (_, target, _, _) in ealdUranosBaits)
                    if (Party.FirstOrDefault(p => p.EntityId == target.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0)
                    yield return new(mask, ealdUranosBaits[0].Activation, "Tankbuster");
                break;
            }
            case "EmpyrealVortexRW" when ealdEmpyrealRwActivation != default:
                yield return new(PartyMask(_ => true), ealdEmpyrealRwActivation, "Raidwide");
                break;
            case "OmegaJavelinSpread" when ealdOmegaSpreads.Count != 0 && Primary is { Actor.Dead: false }:
            {
                ulong mask = 0;
                foreach (var (target, _, _) in ealdOmegaSpreads)
                    if (Party.FirstOrDefault(p => p.EntityId == target.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0)
                    yield return new(mask, ealdOmegaSpreads[0].Activation, "Raidwide");
                break;
            }
        }
    }
}
