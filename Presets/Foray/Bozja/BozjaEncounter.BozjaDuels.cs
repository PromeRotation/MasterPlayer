using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDuel2Lyon => Definition == Duel2LyonCatalog.Definition;
    internal bool IsDuel3Sartauvoir => Definition == Duel3SartauvoirCatalog.Definition;
    internal bool IsDuel6Lyon => Definition == Duel6LyonCatalog.Definition;
    internal bool IsBozjaDuel => IsDuel2Lyon || IsDuel3Sartauvoir || IsDuel6Lyon || IsBozjaDuelP2;
    internal bool HasBozjaDuelDrawing => IsBozjaDuel && !Completed && Primary != null;

    private static readonly Vector3 Duel2LyonCenter = new(211f, 0f, 380f);
    private static readonly Vector3 Duel3SartauvoirCenter = new(-15f, 0f, 145f);
    private static readonly Vector3 Duel6LyonCenter = new(50f, 0f, -410f);

    internal static readonly IGeometryShape Duel2LyonStartingArena = ClipperPolygon.Difference(
        [JeunoClipperHelper.PolygonContour(Duel2LyonCenter, 24.5f, 32)], [], out var _, out _, out _, out _)
        .ToArenaGeometry(Duel2LyonCenter);
    private static readonly IGeometryShape Duel2LyonDefaultArena = new CircleGeometry(Duel2LyonCenter, 20f);

    private static readonly GeometryTemplate DuelArenaDonut = new DonutTemplate(20f, 30f);
    private static readonly GeometryTemplate[] DuelConcentricShapes =
    [
        new CircleTemplate(10f),
        new DonutTemplate(10f, 20f),
        new DonutTemplate(20f, 30f),
    ];
    private static readonly GeometryTemplate DuelRavenousCircle = new CircleTemplate(1.5f);
    private static readonly GeometryTemplate DuelSpitefulCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate DuelDynasticForbidden = new CircleTemplate(18f);
    private static readonly GeometryTemplate DuelFlamediveRect = RayRectangleTemplate.Symmetric(6f, 55f);
    private static readonly GeometryTemplate DuelNaturesCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate DuelMeltdownCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DuelSearingCircle = new CircleTemplate(3f);
    private static readonly GeometryTemplate DuelThermalWaveCone = new FanTemplate(60f, 90f * (MathF.PI / 180f));
    private static readonly GeometryTemplate DuelHeavenCone = new FanTemplate(20f, 30f * (MathF.PI / 180f));
    private static readonly GeometryTemplate DuelTasteCone = new FanTemplate(40f, MathF.PI);

    private float duelSampleRadius;
    private BozjaCast? duelArenaAoe;
    private readonly List<BozjaActor> duelEnaeroTargets = [];
    private readonly List<(Vector3 Origin, DateTime Activation, int Step, long Gen)> duelConcentricSeqs = [];
    private readonly List<BozjaAoe> duelConcentricPublished = [];
    private int duelConcentricVersion, duelConcentricLastVersion, duelConcentricLastCount;

    private bool duelRavenousCasting;
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen)> duelRavenousZones = [];
    private bool duelWindKbWatched;
    private DateTime duelWindKbTime;
    private DateTime duelWindKbActivation;
    private ulong duelMisdirectionMask;

    private readonly List<BozjaExaflare> duelNaturesLines = [];
    private readonly List<BozjaAoe> duelNaturesPublished = [];
    private int duelNaturesVersion, duelNaturesLastVersion, duelNaturesLastCount;

    private readonly List<(Vector3 Origin, long Gen)> duelSpitefulZones = [];
    private int duelSpitefulCasts;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Gen)> duelDynasticBaits = [];
    private int duelDynasticOrbCount;

    private readonly List<(ulong ActorId, Vector3 Origin, float Rotation, DateTime Activation, long Gen)> duelFlamedives = [];
    private readonly List<(Vector3 Origin, int Count, long Gen)> duelMeltdowns = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> duelThermalWaves = [];
    private bool duelBioPoisoned;

    private bool duelOnFireBuff, duelOnFireCasting;
    private float duelHeavenIncrement;
    private int duelHeavenIndex, duelHeavenCasts, duelHeavenLastVersion, duelHeavenLastCount;
    private readonly List<(Vector3 Origin, float Rotation, float Increment, DateTime NextAct, int Remaining, long Gen)> duelHeavenSeqs = [];
    private readonly List<BozjaAoe> duelHeavenPublished = [];
    private readonly List<BozjaActor> duelTasteCasters = [];
    private readonly List<BozjaActor> duelTasteDuelers = [];

    private void ClearBozjaDuels()
    {
        if (IsBozjaDuel)
        {
            Arena = Definition.Arena;
            Center = Definition.Center;
            duelSampleRadius = Definition.SampleRadius;
        }
        duelArenaAoe = null;
        duelEnaeroTargets.Clear();
        duelConcentricSeqs.Clear();
        duelConcentricPublished.Clear();
        duelConcentricVersion = duelConcentricLastVersion = duelConcentricLastCount = 0;
        duelRavenousCasting = false;
        duelRavenousZones.Clear();
        duelWindKbWatched = false;
        duelWindKbTime = duelWindKbActivation = default;
        duelMisdirectionMask = 0;
        duelNaturesLines.Clear();
        duelNaturesPublished.Clear();
        duelNaturesVersion = duelNaturesLastVersion = duelNaturesLastCount = 0;
        duelSpitefulZones.Clear();
        duelSpitefulCasts = 0;
        duelDynasticBaits.Clear();
        duelDynasticOrbCount = 0;
        duelFlamedives.Clear();
        duelMeltdowns.Clear();
        duelThermalWaves.Clear();
        duelBioPoisoned = false;
        duelOnFireBuff = duelOnFireCasting = false;
        duelHeavenIncrement = 0f;
        duelHeavenIndex = duelHeavenCasts = duelHeavenLastVersion = duelHeavenLastCount = 0;
        duelHeavenSeqs.Clear();
        duelHeavenPublished.Clear();
        duelTasteCasters.Clear();
        duelTasteDuelers.Clear();
        ClearBozjaDuelsP2();
    }

    private IEnumerable<BozjaActor> DuelSearingWinds()
        => Actors.Values.Where(a => !a.Destroyed && a.NativeNpc && a.Actor.Oid == 0x2E6Fu).OrderBy(a => a.BirthOrder);

    private void DuelCreated(BozjaActor actor)
    {
        if (!IsBozjaDuel || !Active)
            return;
        var oid = actor.Actor.Oid;
        if (IsDuel2Lyon)
        {
            if (oid == 0x1EB02Fu)
            {
                Arena = Duel2LyonDefaultArena;
                duelSampleRadius = 20f;
                duelArenaAoe = null;
            }
            else if (oid == 0x1E8910u)
            {
                duelRavenousZones.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), Now.AddSeconds(4.6d), ++serial));
            }
            else if (oid == 0x2E8Fu)
            {
                duelSpitefulZones.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), ++serial));
                if (++duelDynasticOrbCount == 4)
                {
                    duelDynasticBaits.Clear();
                    duelDynasticOrbCount = 0;
                }
            }
        }
        else if (IsDuel3Sartauvoir && oid == 0x2E70u)
        {
            duelFlamedives.Add((actor.Actor.Id, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                actor.Actor.Rotation, Now.AddSeconds(9.9d), ++serial));
        }
    }

    private void DuelDestroyed(BozjaActor actor)
    {
        if (!IsBozjaDuel || !Active)
            return;
        if (IsDuel2Lyon && actor.Actor.Oid == 0x1E8910u && duelRavenousZones.Count != 0)
            duelRavenousZones.RemoveAt(0);
    }

    private void DuelTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove)
    {
        if (!IsDuel2Lyon || !Active || tether.Id != 5u)
            return;
        var target = Actors.GetValueOrDefault(tether.Target);
        if (target == null)
            return;
        var (player, enemy) = Party.Any(p => p.EntityId == source.Actor.Id) ? (source, target) : (target, source);
        if (!remove)
        {
            duelDynasticBaits.Add((enemy, player, default, ++serial));
        }
        else
        {
            for (var i = 0; i < duelDynasticBaits.Count; ++i)
                if (duelDynasticBaits[i].Source.Actor.Id == enemy.Actor.Id && duelDynasticBaits[i].Target.Actor.Id == player.Actor.Id)
                {
                    duelDynasticBaits.RemoveAt(i);
                    return;
                }
        }
    }

    private void DuelStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsBozjaDuel || !Active)
            return;
        var sid = status.Id;
        if (IsDuel2Lyon && sid == 206u)
        {
            if (gain) duelEnaeroTargets.Add(actor);
            else duelEnaeroTargets.Remove(actor);
        }
        else if (IsDuel3Sartauvoir && sid == 18u)
        {
            duelBioPoisoned = gain;
        }
        else if (IsDuel6Lyon && sid == 2547u && ReferenceEquals(actor, Primary))
        {
            duelOnFireBuff = gain;
        }
        else if ((IsDuel2Lyon || IsDuel6Lyon) && sid is 1422u or 2936u or 3694u or 3909u)
        {
            var slot = ViewerSlot(actor);
            if (slot is >= 0 and < 64)
            {
                var bit = 1UL << slot;
                duelMisdirectionMask = gain ? duelMisdirectionMask | bit : duelMisdirectionMask & ~bit;
            }
        }
    }

    private bool StartDuel(BozjaActor actor, BozjaRule rule)
    {
        if (!IsBozjaDuel || actor.Cast == null)
            return false;
        if (StartDuelP2(actor, rule))
            return true;
        var aid = actor.Cast.ActionId;
        switch (rule.Component)
        {
            case "ArenaChange":
            case "DynasticFlame":
            case "Meltdown":
            case "SearingWind":
            case "BioIV":
                return true;
            case "Enaero":
            case "SplittingRage":
                return false;
            case "HeartOfNature" when aid == 20797u:
            case "HeartOfNatureConcentric" when aid == 23845u:
                duelConcentricSeqs.Add((actor.Cast.Location with { Y = 0 }, Activation(actor), 0, ++serial));
                return true;
            case "HeartOfNature":
            case "HeartOfNatureConcentric":
                return true;
            case "RavenousGale":
                if (aid == 20802u) duelRavenousCasting = true;
                return true;
            case "WindsPeakKB":
                if (aid is 20811u or 23850u)
                {
                    duelWindKbWatched = true;
                    duelWindKbTime = Now;
                    duelWindKbActivation = Activation(actor);
                }
                return true;
            case "NaturesBlood":
                if (aid is 20795u or 23848u)
                {
                    var rot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                    var (s, c) = ((float, float))Math.SinCos(rot);
                    var adv = 6f * new Vector3(s, 0f, c);
                    duelNaturesLines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0f, Activation(actor))
                    {
                        ShapeOverride = DuelNaturesCircle,
                    }, adv, 7, 3, 1.1d));
                }
                return true;
            case "SpitefulFlameCircleVoidzone":
                return true;
            case "Backdraft":
                return false;
            case "Flamedive":
                return true;
            case "ThermalWave":
                if (aid == 20652u)
                    duelThermalWaves.Add((actor.Cast.Location with { Y = 0 }, actor.Cast.Rotation ?? actor.Actor.Rotation, Activation(actor), ++serial));
                return true;
            case "OnFire":
                if (aid == 23864u) duelOnFireCasting = true;
                return true;
            case "HeavenAndEarth":
            {
                if (aid == 23855u || aid == 24554u)
                {
                    var inc = (aid == 23855u ? -30f : 30f) * (MathF.PI / 180f);
                    duelHeavenIncrement = inc;
                    for (var i = 0; i < duelHeavenSeqs.Count; ++i)
                    {
                        var seq = duelHeavenSeqs[i];
                        duelHeavenSeqs[i] = (seq.Origin, seq.Rotation, inc, seq.NextAct, seq.Remaining, seq.Gen);
                    }
                }
                else if (aid == 23857u)
                {
                    duelHeavenSeqs.Add((actor.Cast.Location with { Y = 0 }, actor.Cast.Rotation ?? actor.Actor.Rotation,
                        duelHeavenIncrement, Activation(actor), 4, ++serial));
                }
                return true;
            }
            case "TasteOfBloodAndDuelOrDie":
                if (aid == 23843u) duelTasteCasters.Add(actor);
                else if (aid == 23836u) duelTasteDuelers.Add(actor);
                return true;
        }
        return false;
    }

    private bool FinishDuel(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsBozjaDuel)
            return false;
        if (FinishDuelP2(actor, rule, spell))
            return true;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Enaero":
            case "SplittingRage":
                return false;
            case "WindsPeakKB":
            case "NaturesBlood":
            case "SpitefulFlameCircleVoidzone":
            case "DynasticFlame":
            case "Meltdown":
            case "SearingWind":
            case "ThermalWave":
            case "BioIV":
            case "HeavenAndEarth":
                return true;
            case "ArenaChange":
                if (aid == 20800u)
                    duelArenaAoe = new(++serial, rule, Primary!, Center, 0f, Activation(actor, 1.2d))
                    {
                        ShapeOverride = DuelArenaDonut,
                    };
                return true;
            case "HeartOfNature":
            case "HeartOfNatureConcentric":
            {
                if (duelConcentricSeqs.Count != 0)
                {
                    var order = aid switch
                    {
                        20797u or 23845u => 0,
                        20798u or 23846u => 1,
                        20799u or 23847u => 2,
                        _ => -1,
                    };
                    if (order >= 0)
                    {
                        var pos = spell.Location with { Y = 0 };
                        for (var i = 0; i < duelConcentricSeqs.Count; ++i)
                        {
                            var s = duelConcentricSeqs[i];
                            if (s.Step == order && MathF.Abs(s.Origin.X - pos.X) <= 1f && MathF.Abs(s.Origin.Z - pos.Z) <= 1f)
                            {
                                ++duelConcentricVersion;
                                if (order + 1 >= DuelConcentricShapes.Length)
                                    duelConcentricSeqs.RemoveAt(i);
                                else
                                    duelConcentricSeqs[i] = (s.Origin, Now.AddSeconds(2d), order + 1, s.Gen);
                                break;
                            }
                        }
                    }
                }
                return true;
            }
            case "RavenousGale":
                if (aid == 20802u) duelRavenousCasting = false;
                return true;
            case "Backdraft":
                return false;
            case "Flamedive":
                if (aid == 20638u)
                {
                    var id = actor.Actor.Id;
                    for (var i = 0; i < duelFlamedives.Count; ++i)
                        if (duelFlamedives[i].ActorId == id)
                        {
                            duelFlamedives.RemoveAt(i);
                            break;
                        }
                }
                return true;
            case "OnFire":
                if (aid == 23864u) duelOnFireCasting = false;
                return true;
            case "TasteOfBloodAndDuelOrDie":
                if (aid == 23843u)
                {
                    duelTasteCasters.Remove(actor);
                    duelTasteDuelers.Remove(actor);
                }
                return true;
        }
        return false;
    }

    private void UpdateBozjaDuels()
    {
        if (!IsBozjaDuel || !Active)
            return;

        if (duelConcentricLastCount != duelConcentricSeqs.Count || duelConcentricLastVersion != duelConcentricVersion)
        {
            duelConcentricLastCount = duelConcentricSeqs.Count;
            duelConcentricLastVersion = duelConcentricVersion;
            duelConcentricPublished.Clear();
            var rule = Definition.Rules.Single(r => r.Component is "HeartOfNature" or "HeartOfNatureConcentric");
            foreach (var s in duelConcentricSeqs)
                duelConcentricPublished.Add(new(new(s.Gen, rule, Primary!, s.Origin, 0f, s.Activation)
                {
                    ShapeOverride = DuelConcentricShapes[s.Step],
                }, false));
        }

        if (duelNaturesLastCount != duelNaturesLines.Count || duelNaturesLastVersion != duelNaturesVersion)
        {
            duelNaturesLastCount = duelNaturesLines.Count;
            duelNaturesLastVersion = duelNaturesVersion;
            duelNaturesPublished.Clear();
            BozjaExaflarePublication.Publish(duelNaturesLines, Now, duelNaturesPublished, ref serial);
        }

        if (IsDuel6Lyon && (duelHeavenLastCount != duelHeavenSeqs.Count || duelHeavenLastVersion != duelHeavenCasts))
        {
            duelHeavenLastCount = duelHeavenSeqs.Count;
            duelHeavenLastVersion = duelHeavenCasts;
            duelHeavenPublished.Clear();
            var rule = Definition.Rules.Single(r => r.Component == "HeavenAndEarth");
            foreach (var s in duelHeavenSeqs)
            {
                var remaining = s.Remaining;
                var num = Math.Min(remaining, 2);
                var rot = s.Rotation;
                var time = s.NextAct > Now ? s.NextAct : Now;
                for (var i = 1; i < num; ++i)
                {
                    rot += s.Increment;
                    time = time.AddSeconds(1.2f);
                    duelHeavenPublished.Add(new(new(++serial, rule, Primary!, s.Origin, rot, time)
                    {
                        ShapeOverride = DuelHeavenCone,
                    }, false));
                }
                if (remaining != 0)
                    duelHeavenPublished.Add(new(new(++serial, rule, Primary!, s.Origin, s.Rotation, s.NextAct)
                    {
                        ShapeOverride = DuelHeavenCone,
                    }, remaining > 1));
            }
        }
    }

    private void DuelEffect(BozjaActor? caster, uint action, ulong target, Vector3 position)
    {
        if (!IsBozjaDuel || !Active)
            return;
        if (IsBozjaDuelP2)
        {
            DuelP2Effect(caster, action, target, position);
            return;
        }
        if ((IsDuel2Lyon && action is 20795u or 20796u || IsDuel6Lyon && action is 23848u or 23849u) && caster != null)
        {
            var pos = caster.Actor.Position with { Y = 0 };
            for (var i = 0; i < duelNaturesLines.Count; ++i)
            {
                var line = duelNaturesLines[i];
                var next = line.Cast.Origin;
                if (MathF.Abs(next.X - pos.X) <= 1f && MathF.Abs(next.Z - pos.Z) <= 1f)
                {
                    var rem = line.Left - 1;
                    if (rem <= 0)
                        duelNaturesLines.RemoveAt(i);
                    else
                    {
                        line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                        line.Left = rem;
                    }
                    ++duelNaturesVersion;
                    return;
                }
            }
        }
        else if (IsDuel2Lyon && action == 20808u)
        {
            if (++duelSpitefulCasts == 12)
            {
                duelSpitefulCasts = 0;
                duelSpitefulZones.Clear();
            }
        }
        else if (IsDuel3Sartauvoir && action == 20654u && caster != null)
        {
            var pos = caster.Actor.Position with { Y = 0 };
            var idx = -1;
            for (var i = 0; i < duelMeltdowns.Count; ++i)
                if (duelMeltdowns[i].Origin == pos)
                {
                    idx = i;
                    break;
                }
            if (idx < 0)
            {
                idx = duelMeltdowns.Count;
                duelMeltdowns.Add((pos, 0, ++serial));
            }
            var cur = duelMeltdowns[idx];
            if (cur.Count + 1 == 8)
                duelMeltdowns.RemoveAt(idx);
            else
                duelMeltdowns[idx] = (cur.Origin, cur.Count + 1, cur.Gen);
        }
        else if (IsDuel3Sartauvoir && action == 20651u)
        {
            if (duelThermalWaves.Count != 0)
                duelThermalWaves.RemoveAt(0);
        }
        else if (IsDuel6Lyon && action == 23858u && duelHeavenSeqs.Count != 0)
        {
            var idx = ++duelHeavenIndex % duelHeavenSeqs.Count;
            ++duelHeavenCasts;
            var s = duelHeavenSeqs[idx];
            if (s.Remaining - 1 <= 0)
                duelHeavenSeqs.RemoveAt(idx);
            else
                duelHeavenSeqs[idx] = (s.Origin, s.Rotation + s.Increment, s.Increment, Now.AddSeconds(1.2f), s.Remaining - 1, s.Gen);
        }
    }

    internal (string Mode, DateTime Activation)? DuelSpecialMode(BozjaActor? viewer)
    {
        if (IsBozjaDuelP2)
            return DuelP2SpecialMode(viewer);
        if ((!IsDuel2Lyon && !IsDuel6Lyon) || !Active || viewer == null)
            return null;
        var slot = ViewerSlot(viewer);
        return slot is >= 0 and < 64 && (duelMisdirectionMask & (1UL << slot)) != 0
            ? ("Misdirection", default)
            : null;
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> DuelMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBozjaDuel || !Active)
            yield break;
        if (IsBozjaDuelP2)
        {
            foreach (var (from, to, _) in DuelP2Movements(viewer, rule))
                yield return (from, to);
            yield break;
        }
        if ((IsDuel2Lyon || IsDuel6Lyon) && rule.Component == "WindsPeakKB")
        {
            if (!duelWindKbWatched || Now >= duelWindKbTime.AddSeconds(4.4d) || Primary == null || WindImmune(viewer, duelWindKbActivation))
                yield break;
            var pos = viewer.Actor.Position;
            var origin = Primary.Actor.Position;
            var dx = pos.X - origin.X;
            var dz = pos.Z - origin.Z;
            var lenSq = dx * dx + dz * dz;
            if (lenSq <= 0f)
                yield break;
            var inv = 15f / MathF.Sqrt(lenSq);
            yield return (pos, new(pos.X + dx * inv, pos.Y, pos.Z + dz * inv));
        }
        else if (IsDuel3Sartauvoir && rule.Component == "Backdraft")
        {
            foreach (var c in Casts.Where(c => c.Rule == rule))
            {
                var pos = viewer.Actor.Position;
                var dx = pos.X - c.Origin.X;
                var dz = pos.Z - c.Origin.Z;
                var lenSq = dx * dx + dz * dz;
                if (lenSq <= 0f)
                    yield break;
                var inv = 16f / MathF.Sqrt(lenSq);
                yield return (pos, new(pos.X + dx * inv, pos.Y, pos.Z + dz * inv));
            }
        }
    }

    internal IEnumerable<(BozjaActor Source, BozjaActor Target, float Radius)> DuelBaitViews()
    {
        if (!IsDuel2Lyon || !Active)
            yield break;
        foreach (var (source, target, _, _) in duelDynasticBaits)
            yield return (source, target, 10f);
    }

    private IEnumerable<BozjaAoe> DuelVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsBozjaDuel)
            yield break;
        if (IsBozjaDuelP2)
        {
            foreach (var a in DuelP2Visible(viewer, rule))
                yield return a;
            yield break;
        }
        switch (rule.Component)
        {
            case "ArenaChange" when duelArenaAoe != null:
                yield return new(duelArenaAoe, false);
                break;
            case "HeartOfNature":
            case "HeartOfNatureConcentric":
                foreach (var a in duelConcentricPublished)
                    yield return a;
                break;
            case "RavenousGale":
                if (duelRavenousCasting && viewer != null)
                    yield return new(new(-1, rule, Primary!, viewer.Actor.Position with { Y = 0 }, 0f, default)
                    {
                        ShapeOverride = DuelRavenousCircle,
                    }, false);
                foreach (var (origin, act, gen) in duelRavenousZones)
                    yield return new(new(gen, rule, Primary!, origin, 0f, act)
                    {
                        ShapeOverride = DuelRavenousCircle,
                    }, false);
                break;
            case "NaturesBlood":
                foreach (var a in duelNaturesPublished)
                    yield return a;
                break;
            case "SpitefulFlameCircleVoidzone":
                foreach (var (origin, gen) in duelSpitefulZones)
                    yield return new(new(gen, rule, Primary!, origin, 0f, default)
                    {
                        ShapeOverride = DuelSpitefulCircle,
                    }, false);
                break;
            case "Flamedive" when duelFlamedives.Count != 0:
            {
                var deadline = duelFlamedives[0].Activation.AddSeconds(1d);
                foreach (var (_, origin, rot, act, gen) in duelFlamedives)
                {
                    if (act >= deadline) break;
                    yield return new(new(gen, rule, Primary!, origin, rot, act)
                    {
                        ShapeOverride = DuelFlamediveRect,
                    }, false);
                }
                break;
            }
            case "Meltdown":
                foreach (var (origin, _, gen) in duelMeltdowns)
                    yield return new(new(gen, rule, Primary!, origin, 0f, default)
                    {
                        ShapeOverride = DuelMeltdownCircle,
                    }, false);
                break;
            case "SearingWind":
                foreach (var s in DuelSearingWinds())
                    yield return new(new(s.BirthOrder, rule, s, s.Actor.Position with { Y = 0 }, s.Actor.Rotation, default)
                    {
                        ShapeOverride = DuelSearingCircle,
                    }, false);
                break;
            case "ThermalWave":
                foreach (var (origin, rot, act, gen) in duelThermalWaves)
                    yield return new(new(gen, rule, Primary!, origin, rot, act)
                    {
                        ShapeOverride = DuelThermalWaveCone,
                    }, false);
                break;
            case "HeavenAndEarth":
                foreach (var a in duelHeavenPublished)
                    yield return a;
                break;
            case "TasteOfBloodAndDuelOrDie":
                foreach (var caster in duelTasteCasters)
                {
                    var rot = duelTasteDuelers.Contains(caster)
                        ? caster.Actor.Rotation + 180f * (MathF.PI / 180f)
                        : caster.Actor.Rotation;
                    yield return new(new(caster.BirthOrder, rule, caster,
                        DungeonEncounter.QuantizedDungeonPosition(caster.Actor.Position), rot, default)
                    {
                        ShapeOverride = DuelTasteCone,
                    }, false);
                }
                break;
        }
    }

    private IEnumerable<string> DuelGlobalHints(BozjaRule rule)
    {
        if (!IsBozjaDuel)
            yield break;
        if (IsBozjaDuelP2)
        {
            foreach (var h in DuelP2GlobalHints(rule))
                yield return h;
            yield break;
        }
        switch (rule.Component)
        {
            case "Enaero" when Casts.Any(c => c.Rule == rule):
                yield return "Prepare to dispel!";
                break;
            case "RavenousGale" when duelRavenousCasting:
                yield return "Move a little to avoid voidzone spawning under you";
                break;
            case "SplittingRage" when Casts.Any(c => c.Rule == rule):
                yield return "Applies temporary misdirection";
                break;
        }
    }

    private IEnumerable<BozjaHint> DuelHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBozjaDuel)
            yield break;
        if (IsBozjaDuelP2)
        {
            foreach (var h in DuelP2Hints(viewer, rule))
                yield return h;
            yield break;
        }
        switch (rule.Component)
        {
            case "Enaero" when duelEnaeroTargets.Count != 0:
                yield return new($"Dispel {duelEnaeroTargets[0].Actor.Name}!");
                break;
            case "WindsPeakKB" when DuelMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)):
                yield return new("About to be knocked into danger!");
                break;
            case "DynasticFlame" when duelDynasticBaits.Count != 0 && ReferenceEquals(duelDynasticBaits[0].Target, viewer):
                yield return new("Go to the edge and run until 4 orbs are spawned");
                break;
            case "Backdraft" when DuelMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)):
                yield return new("About to be knocked into danger!");
                break;
            case "BioIV" when duelBioPoisoned:
                yield return new("Cleanse yourself fast (poison).");
                break;
            case "OnFire":
                if (duelOnFireCasting) yield return new("Applies On Fire to Lyon. Use Dispell to remove it");
                else if (duelOnFireBuff) yield return new("Lyon has 'On Fire'. Use Dispell to remove it!");
                break;
            case "TasteOfBloodAndDuelOrDie" when duelTasteDuelers.Count > 0:
                yield return new($"Get hit by {duelTasteDuelers.Count} Duel or Die Taste Of Blood");
                break;
        }
    }

    private IEnumerable<BozjaZone> DuelNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBozjaDuel)
            yield break;
        if (IsBozjaDuelP2)
        {
            foreach (var z in DuelP2Navigation(viewer, rule))
                yield return z;
            yield break;
        }
        switch (rule.Component)
        {
            case "ArenaChange":
            case "HeartOfNature":
            case "HeartOfNatureConcentric":
            case "RavenousGale":
            case "NaturesBlood":
            case "SpitefulFlameCircleVoidzone":
            case "Flamedive":
            case "Meltdown":
            case "ThermalWave":
            case "HeavenAndEarth":
            case "TasteOfBloodAndDuelOrDie":
                foreach (var aoe in DuelVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"duel/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "DynasticFlame" when duelDynasticBaits.Count != 0 && ReferenceEquals(duelDynasticBaits[0].Target, viewer):
                yield return new("duel/dynastic", rule.Component, duelDynasticBaits[0].Activation,
                    DuelDynasticForbidden, Center, 0f);
                break;
            case "Backdraft":
                var a45 = 45f * MathConstants.DegToRad;
                var a90 = 90f * MathConstants.DegToRad;
                var a225 = 22.5f * MathConstants.DegToRad;
                foreach (var c in Casts.Where(c => c.Rule == rule))
                {
                    var cones = new WindurstInvertedConeTemplate[4];
                    for (var i = 0; i < 4; ++i)
                        cones[i] = new(c.Origin, 5f, a45 + a90 * i, a225);
                    yield return new($"duel/backdraft/{c.Generation}", rule.Component, c.Activation,
                        new BozjaDuelInvertedConeIntersectionTemplate(cones, Center, SampleRadius), Center, 0f);
                }
                break;
            case "SearingWind":
                foreach (var s in DuelSearingWinds())
                    yield return new($"duel/searing/{s.BirthOrder}", rule.Component, default,
                        DuelSearingCircle, s.Actor.Position with { Y = 0 }, 0f, Obstacle: true);
                break;
        }
    }
}
