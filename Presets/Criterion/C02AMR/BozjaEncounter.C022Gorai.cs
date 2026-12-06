using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private struct GoraiTowerEntry
    {
        public Vector3 Position;
        public float Radius;
        public int MinSoakers;
        public int MaxSoakers;
        public ulong ForbiddenSoakers;
        public bool IsBlue;
        public DateTime Activation;
        public long Gen;
    }

    // ArenaChange
    private BozjaCast? goraiArenaBorder;

    // TorchingTorment
    private BozjaActor? goraiTormentCaster;
    private BozjaActor? goraiTormentTarget;
    private DateTime goraiTormentActivation;

    // SealOfScurryingSparks
    private readonly List<BozjaActor> goraiSparksSpreads = [];
    private readonly List<BozjaActor> goraiSparksStacks = [];
    private readonly List<BozjaActor> goraiSparksActiveSpreads = [];
    private readonly List<BozjaActor> goraiSparksActiveStacks = [];
    private DateTime goraiSparksSpreadResolve;
    private DateTime goraiSparksStackResolve;

    // FlameAndSulphur
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation, long Gen)> goraiFlameSulphurAoes = [];

    // ImpurePurgationBait
    private readonly List<BozjaActor> goraiImpureBaitTargets = [];
    private DateTime goraiImpureBaitActivation;

    // Thundercall
    private readonly List<BozjaActor> goraiThundercallOrbs = [];
    private BozjaActor? goraiThundercallSafeOrb;
    private BozjaActor? goraiThundercallMiniTarget;
    private readonly List<(bool Small, Vector3 Origin, DateTime Activation, long Gen)> goraiThundercallAoes = [];

    // Flintlock
    private BozjaActor? goraiFlintlockSource;
    private readonly GladiatorChargeRole[] goraiFlintlockRoles = new GladiatorChargeRole[64];

    // MalformedPrayer1 & PointedPurgation
    private readonly int[] goraiOrangeSoakOrder = new int[64];
    private readonly List<int> goraiTowerOrder1 = [];
    private readonly List<GoraiTowerEntry> goraiTowers1 = [];
    private ulong goraiPurgationOddSoakers;
    private ulong goraiPurgationForbidden;
    private readonly List<(BozjaActor Source, BozjaActor Target)> goraiPurgationTethers = [];
    private DateTime goraiPurgationActivation;

    // CloudToGround
    private readonly List<BozjaExaflare> goraiExaflares = [];
    private readonly List<BozjaAoe> goraiExaflarePublished = [];
    private int goraiExaflareVer, goraiExaflareLastVer, goraiExaflareLastCount;

    // FightingSpirits + WorldlyPursuit
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen)> goraiFightingKnockbacks = [];
    private readonly int[] goraiWorldlyOrder = new int[64];
    private BozjaActor? goraiWorldlyBaiter;
    private DateTime goraiWorldlyLastActivation;

    // MalformedPrayer2
    private readonly List<GoraiTowerEntry> goraiTowers2 = [];
    private ulong goraiPlayerBlueBits; // flattened: slot * 4 + blueSlot (up to 4 slots * 4 = 16)
    private bool goraiBaitsDone2;
    private int goraiTowers2CreatedCount;

    private static readonly GeometryTemplate GoraiTormentShape = new CircleTemplate(6f);
    private static readonly GeometryTemplate GoraiFlameExpandShape = RayRectangleTemplate.Symmetric(10f, 46f);
    private static readonly GeometryTemplate GoraiFlameSplitShape = RayRectangleTemplate.Symmetric(5f, 46f);
    private static readonly GeometryTemplate GoraiRockExpandShape = new CircleTemplate(11f);
    private static readonly GeometryTemplate GoraiRockSplitShape = new DonutTemplate(5f, 16f);
    private static readonly GeometryTemplate GoraiImpureConeShape = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate GoraiOrbSmallShape = new CircleTemplate(8f);
    private static readonly GeometryTemplate GoraiOrbLargeShape = new CircleTemplate(18f);
    private static readonly GeometryTemplate GoraiPurgationConeShape = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate GoraiWorldlyCrossShape = new DungeonCrossTemplate(60f, 10f);
    private static readonly GeometryTemplate GoraiTowerShape = new CircleTemplate(4f);

    private void ResetC022GoraiState()
    {
        goraiArenaBorder = null;
        goraiTormentCaster = null;
        goraiTormentTarget = null;
        goraiTormentActivation = default;
        goraiSparksSpreads.Clear();
        goraiSparksStacks.Clear();
        goraiSparksActiveSpreads.Clear();
        goraiSparksActiveStacks.Clear();
        goraiSparksSpreadResolve = default;
        goraiSparksStackResolve = default;
        goraiFlameSulphurAoes.Clear();
        goraiImpureBaitTargets.Clear();
        goraiImpureBaitActivation = default;
        goraiThundercallOrbs.Clear();
        goraiThundercallSafeOrb = null;
        goraiThundercallMiniTarget = null;
        goraiThundercallAoes.Clear();
        goraiFlintlockSource = null;
        Array.Clear(goraiFlintlockRoles);
        Array.Fill(goraiOrangeSoakOrder, -1);
        goraiTowerOrder1.Clear();
        goraiTowers1.Clear();
        goraiPurgationOddSoakers = 0;
        goraiPurgationForbidden = 0;
        goraiPurgationTethers.Clear();
        goraiPurgationActivation = default;
        goraiExaflares.Clear();
        goraiExaflarePublished.Clear();
        goraiExaflareVer = goraiExaflareLastVer = goraiExaflareLastCount = 0;
        goraiFightingKnockbacks.Clear();
        Array.Fill(goraiWorldlyOrder, -1);
        goraiWorldlyBaiter = null;
        goraiWorldlyLastActivation = default;
        goraiTowers2.Clear();
        goraiPlayerBlueBits = 0;
        goraiBaitsDone2 = false;
        goraiTowers2CreatedCount = 0;
    }

    private void OnEnterC022GoraiRule(string component)
    {
        switch (component)
        {
            case "TorchingTorment":
                goraiTormentCaster = null;
                goraiTormentTarget = null;
                goraiTormentActivation = default;
                break;
            case "SealOfScurryingSparks":
                goraiSparksSpreads.Clear();
                goraiSparksStacks.Clear();
                goraiSparksActiveSpreads.Clear();
                goraiSparksActiveStacks.Clear();
                goraiSparksSpreadResolve = default;
                goraiSparksStackResolve = default;
                break;
            case "FlameAndSulphur":
                goraiFlameSulphurAoes.Clear();
                break;
            case "ImpurePurgationBait":
                goraiImpureBaitTargets.Clear();
                goraiImpureBaitTargets.AddRange(C02AmrLivingParty());
                goraiImpureBaitActivation = default;
                break;
            case "Thundercall":
                goraiThundercallOrbs.Clear();
                goraiThundercallSafeOrb = null;
                goraiThundercallMiniTarget = null;
                goraiThundercallAoes.Clear();
                break;
            case "Flintlock":
                goraiFlintlockSource = null;
                Array.Clear(goraiFlintlockRoles);
                break;
            case "MalformedPrayer1":
                Array.Fill(goraiOrangeSoakOrder, -1);
                goraiTowerOrder1.Clear();
                goraiTowers1.Clear();
                break;
            case "PointedPurgation":
                goraiPurgationOddSoakers = 0;
                foreach (var p in C02AmrLivingParty())
                    if (ViewerSlot(p) is >= 0 and < 64 && goraiOrangeSoakOrder[ViewerSlot(p)] is 0 or 2)
                        goraiPurgationOddSoakers |= 1UL << ViewerSlot(p);
                goraiPurgationForbidden = goraiPurgationOddSoakers;
                goraiPurgationTethers.Clear();
                goraiPurgationActivation = default;
                break;
            case "CloudToGround":
                goraiExaflares.Clear();
                goraiExaflarePublished.Clear();
                goraiExaflareVer = goraiExaflareLastVer = goraiExaflareLastCount = 0;
                break;
            case "FightingSpirits":
                goraiFightingKnockbacks.Clear();
                break;
            case "WorldlyPursuitBait":
                Array.Fill(goraiWorldlyOrder, -1);
                goraiWorldlyBaiter = null;
                break;
            case "WorldlyPursuitLast":
                goraiWorldlyLastActivation = Now.AddSeconds(3.1f);
                break;
            case "MalformedPrayer2":
                goraiTowers2.Clear();
                goraiPlayerBlueBits = 0;
                goraiBaitsDone2 = false;
                goraiTowers2CreatedCount = 0;
                break;
        }
    }

    private void OnExitC022GoraiRule(string component)
    {
        switch (component)
        {
            case "TorchingTorment":
                goraiTormentCaster = null;
                goraiTormentTarget = null;
                break;
            case "SealOfScurryingSparks":
                goraiSparksActiveSpreads.Clear();
                goraiSparksActiveStacks.Clear();
                break;
            case "FlameAndSulphur":
                goraiFlameSulphurAoes.Clear();
                break;
            case "ImpurePurgationBait":
                goraiImpureBaitTargets.Clear();
                break;
            case "Thundercall":
                goraiThundercallOrbs.Clear();
                goraiThundercallSafeOrb = null;
                goraiThundercallMiniTarget = null;
                goraiThundercallAoes.Clear();
                break;
            case "Flintlock":
                goraiFlintlockSource = null;
                Array.Clear(goraiFlintlockRoles);
                break;
            case "MalformedPrayer1":
                goraiTowers1.Clear();
                break;
            case "PointedPurgation":
                goraiPurgationTethers.Clear();
                goraiPurgationActivation = default;
                break;
            case "CloudToGround":
                goraiExaflares.Clear();
                goraiExaflarePublished.Clear();
                break;
            case "FightingSpirits":
                goraiFightingKnockbacks.Clear();
                break;
            case "WorldlyPursuitBait":
                goraiWorldlyBaiter = null;
                break;
            case "WorldlyPursuitLast":
                goraiWorldlyLastActivation = default;
                break;
            case "MalformedPrayer2":
                goraiTowers2.Clear();
                break;
        }
    }

    private void C022GoraiCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        if ((singleRule == null || singleRule.Component == "MalformedPrayer2")
            && C02AmrHas("MalformedPrayer2") && actor.Actor.Oid is 0x1EB895u or 0x1EB896u)
            AddC022GoraiTower2(actor.Actor.Position with { Y = 0 }, actor.Actor.Oid == 0x1EB896u);
    }

    private void C022GoraiStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (gain)
        {
            if ((singleRule == null || singleRule.Component == "SealOfScurryingSparks") && C02AmrHas("SealOfScurryingSparks"))
            {
                if (status.Id == 3607u)
                {
                    goraiSparksStacks.Add(actor);
                    goraiSparksStackResolve = status.ExpiresAt;
                    UpdateC022SparksMechanic();
                }
                else if (status.Id == 3608u)
                {
                    goraiSparksSpreads.Add(actor);
                    goraiSparksSpreadResolve = status.ExpiresAt;
                    UpdateC022SparksMechanic();
                }
            }
            if ((singleRule == null || singleRule.Component == "MalformedPrayer1") && C02AmrHas("MalformedPrayer1"))
            {
                var order = status.Id switch
                {
                    3597u => 0,
                    3598u => 1,
                    3599u => 2,
                    3600u => 3,
                    _ => -1,
                };
                if (order >= 0 && ViewerSlot(actor) is >= 0 and < 64 and var slot)
                    goraiOrangeSoakOrder[slot] = order;
            }
            if ((singleRule == null || singleRule.Component == "MalformedPrayer2") && C02AmrHas("MalformedPrayer2"))
            {
                var blueSlot = status.Id switch
                {
                    3606u => 0,
                    3601u => 1,
                    3602u => 2,
                    3603u => 3,
                    _ => -1,
                };
                if (blueSlot >= 0 && ViewerSlot(actor) is >= 0 and < 16 and var slot)
                    goraiPlayerBlueBits |= 1UL << (slot * 4 + blueSlot);
            }
        }
        else if ((singleRule == null || singleRule.Component == "MalformedPrayer2")
            && C02AmrHas("MalformedPrayer2") && status.Id is 3605u or 3606u)
        {
            goraiBaitsDone2 = true;
            EnableNextC022GoraiTowers2();
        }
    }

    private void UpdateC022SparksMechanic()
    {
        goraiSparksActiveSpreads.Clear();
        goraiSparksActiveStacks.Clear();
        if (goraiSparksStackResolve == default || goraiSparksStackResolve > goraiSparksSpreadResolve)
            goraiSparksActiveSpreads.AddRange(goraiSparksSpreads);
        if (goraiSparksSpreadResolve == default || goraiSparksSpreadResolve > goraiSparksStackResolve)
            goraiSparksActiveStacks.AddRange(goraiSparksStacks);
    }

    private void C022GoraiTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule)
    {
        if ((singleRule == null || singleRule.Component == "PointedPurgation")
            && C02AmrHas("PointedPurgation") && tether.Id == 89u
            && Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            var srcPlayer = ViewerSlot(source) is >= 0 and < 64;
            var tgtPlayer = ViewerSlot(target) is >= 0 and < 64;
            var player = srcPlayer && !tgtPlayer ? source : tgtPlayer && !srcPlayer ? target : null;
            var enemy = srcPlayer && !tgtPlayer ? target : tgtPlayer && !srcPlayer ? source : null;
            if (player == null || enemy == null)
                return;
            goraiPurgationTethers.RemoveAll(t => ReferenceEquals(t.Source, enemy) && ReferenceEquals(t.Target, player));
            if (!untether)
            {
                if (goraiPurgationActivation == default)
                    goraiPurgationActivation = Now;
                goraiPurgationTethers.Add((enemy, player));
            }
        }
    }

    private void C022GoraiIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!C02AmrHas("WorldlyPursuitBait"))
            return;
        var order = icon switch
        {
            336u => 0,
            337u => 1,
            338u => 2,
            339u => 3,
            _ => -1,
        };
        if (order >= 0 && ViewerSlot(actor) is >= 0 and < 64 and var slot)
            goraiWorldlyOrder[slot] = order;
    }

    private void C022GoraiMapEffect(byte index, uint state)
    {
        if (state != 0x00020001u)
            return;
        if (index == 0x02)
        {
            Arena = C02AmrCatalog.GoraiDefaultArena;
            c02AmrSampleRadius = 20f;
            goraiArenaBorder = null;
        }
        if (C02AmrHas("MalformedPrayer1"))
        {
            var towerIndex = index switch
            {
                3 => 7,
                4 => 1,
                5 => 5,
                6 => 3,
                7 => 0,
                8 => 6,
                9 => 2,
                10 => 4,
                _ => -1,
            };
            if (towerIndex >= 0)
            {
                goraiTowerOrder1.Add(towerIndex);
                if (goraiTowerOrder1.Count == 2)
                    UpdateC022GoraiTowers1();
            }
        }
        if (C02AmrHas("MalformedPrayer2"))
        {
            var (offset, blue) = index switch
            {
                0x13 => (new Vector3(-5f, 0f, -5f), false),
                0x14 => (new Vector3(+5f, 0f, -5f), false),
                0x15 => (new Vector3(-5f, 0f, +5f), false),
                0x16 => (new Vector3(+5f, 0f, +5f), false),
                0x17 => (new Vector3(-15f, 0f, -15f), false),
                0x18 => (new Vector3(+15f, 0f, -15f), false),
                0x19 => (new Vector3(-15f, 0f, +15f), false),
                0x1A => (new Vector3(+15f, 0f, +15f), false),
                0x1B => (new Vector3(-5f, 0f, -5f), true),
                0x1C => (new Vector3(+5f, 0f, -5f), true),
                0x1D => (new Vector3(-5f, 0f, +5f), true),
                0x1E => (new Vector3(+5f, 0f, +5f), true),
                0x1F => (new Vector3(-15f, 0f, -15f), true),
                0x20 => (new Vector3(+15f, 0f, -15f), true),
                0x21 => (new Vector3(-15f, 0f, +15f), true),
                0x22 => (new Vector3(+15f, 0f, +15f), true),
                _ => (default, false),
            };
            if (offset != default)
                AddC022GoraiTower2(Center + offset, blue);
        }
    }

    private void UpdateC022GoraiTowers1()
    {
        goraiTowers1.Clear();
        var numCasts = C02AmrCount("MalformedPrayer1");
        var towerOrder = numCasts / 2;
        var orangeSoaker = Array.IndexOf(goraiOrangeSoakOrder, towerOrder);
        var blueSoaker = Array.IndexOf(goraiOrangeSoakOrder, (towerOrder + 2) & 3);
        foreach (var idx in goraiTowerOrder1.Skip(numCasts).Take(2))
        {
            ulong forbidden = 0xFUL;
            var soakerSlot = (idx & 1) != 0 ? orangeSoaker : blueSoaker;
            if (soakerSlot is >= 0 and < 64)
                forbidden &= ~(1UL << soakerSlot);
            var angle = (180f - idx * 45f) * MathConstants.DegToRad;
            var (s, c) = MathF.SinCos(angle);
            goraiTowers1.Add(new GoraiTowerEntry
            {
                Position = new Vector3(Center.X + 11f * s, 0f, Center.Z + 11f * c),
                Radius = 4f,
                MinSoakers = 1,
                MaxSoakers = 1,
                ForbiddenSoakers = forbidden,
                Activation = default,
                Gen = ++serial,
            });
        }
    }

    private void AddC022GoraiTower2(Vector3 pos, bool blue)
    {
        goraiTowers2.Add(new GoraiTowerEntry
        {
            Position = pos,
            Radius = 4f,
            MinSoakers = 0,
            MaxSoakers = 0,
            ForbiddenSoakers = 0xFUL,
            IsBlue = blue,
            Activation = default,
            Gen = ++serial,
        });
        ++goraiTowers2CreatedCount;
    }

    private void EnableNextC022GoraiTowers2()
    {
        var blueSlot = C02AmrCount("MalformedPrayer2") / 4 + 1;
        ulong forbiddenOrange = 0;
        foreach (var p in C02AmrLivingParty())
            if (ViewerSlot(p) is >= 0 and < 16 && (goraiPlayerBlueBits & (1UL << (ViewerSlot(p) * 4 + blueSlot))) != 0)
                forbiddenOrange |= 1UL << ViewerSlot(p);
        var forbiddenBlue = forbiddenOrange ^ 0xFUL;
        var limit = Math.Min(4, goraiTowers2.Count);
        for (var i = 0; i < limit; ++i)
        {
            var t = goraiTowers2[i];
            t.ForbiddenSoakers = t.IsBlue ? forbiddenBlue : forbiddenOrange;
            goraiTowers2[i] = t;
        }
    }

    private bool StartC022Gorai(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                if (aid == 34100u && c02AmrSampleRadius > 20f)
                    goraiArenaBorder = new(++serial, rule, actor, Center, 0f, Activation(actor, 0.5d))
                    { ShapeOverride = new GoraiBorderTemplate(Center) };
                return true;
            case "TorchingTorment":
                if (aid == 34098u)
                {
                    goraiTormentCaster = actor;
                    goraiTormentTarget = Actors.GetValueOrDefault(cast.TargetId);
                    goraiTormentActivation = Activation(actor);
                }
                return true;
            case "FlameAndSulphur":
                if (aid is 34057u or 34058u)
                {
                    var act = Activation(actor, 3.1f);
                    var splitting = aid == 34058u;
                    var flameShape = splitting ? GoraiFlameSplitShape : GoraiFlameExpandShape;
                    var rockShape = splitting ? GoraiRockSplitShape : GoraiRockExpandShape;
                    foreach (var f in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB893u).OrderBy(a => a.BirthOrder))
                    {
                        var rot = f.Actor.Rotation;
                        if (splitting)
                        {
                            var (s, c) = MathF.SinCos(rot);
                            var ox = c * 7.5f;
                            var oz = -s * 7.5f;
                            goraiFlameSulphurAoes.Add((flameShape, DungeonEncounter.QuantizedDungeonPosition(new Vector3(f.Actor.Position.X + ox, 0f, f.Actor.Position.Z + oz)), rot, act, ++serial));
                            goraiFlameSulphurAoes.Add((flameShape, DungeonEncounter.QuantizedDungeonPosition(new Vector3(f.Actor.Position.X - ox, 0f, f.Actor.Position.Z - oz)), rot, act, ++serial));
                        }
                        else
                        {
                            goraiFlameSulphurAoes.Add((flameShape, DungeonEncounter.QuantizedDungeonPosition(f.Actor.Position), rot, act, ++serial));
                        }
                    }
                    foreach (var r in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB894u).OrderBy(a => a.BirthOrder))
                        goraiFlameSulphurAoes.Add((rockShape, DungeonEncounter.QuantizedDungeonPosition(r.Actor.Position), r.Actor.Rotation, act, ++serial));
                }
                return true;
            case "Thundercall":
                if (aid is 34085u or 34123u)
                {
                    goraiThundercallOrbs.Clear();
                    goraiThundercallOrbs.AddRange(Actors.Values
                        .Where(a => !a.Destroyed && a.Actor.Oid is 0x3F62u or 0x3F64u)
                        .OrderBy(a => a.BirthOrder));
                    var sumX = 0f;
                    var sumZ = 0f;
                    foreach (var o in goraiThundercallOrbs)
                    {
                        sumX += o.Actor.Position.X - Center.X;
                        sumZ += o.Actor.Position.Z - Center.Z;
                    }
                    var targetCenter = new Vector3(Center.X + sumX, 0f, Center.Z + sumZ);
                    goraiThundercallSafeOrb = goraiThundercallOrbs.MaxBy(o => DistanceSquared(o.Actor.Position, targetCenter));
                    goraiThundercallMiniTarget = Actors.GetValueOrDefault(cast.TargetId);
                }
                return true;
            case "CloudToGround":
                if (aid is 34089u or 34125u)
                {
                    var rot = cast.Rotation ?? 0f;
                    var (s, c) = MathF.SinCos(rot);
                    var pos = actor.Actor.Position with { Y = 0 };
                    var lenSq = DistanceSquared(pos, Center);
                    goraiExaflares.Add(new(new(++serial, rule, actor, pos, rot, Activation(actor)),
                        new Vector3(6f * s, 0f, 6f * c), lenSq > 100f ? 7 : 3, 3, 1.1d));
                    ++goraiExaflareVer;
                }
                return true;
            case "FightingSpirits":
                if (aid is 34092u or 34127u)
                    goraiFightingKnockbacks.Add((cast.Location with { Y = 0 }, Activation(actor), ++serial));
                return true;
            default:
                return false;
        }
    }

    private bool FinishC022Gorai(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
            case "TorchingTorment":
            case "SealOfScurryingSparks":
            case "FlameAndSulphur":
            case "ImpurePurgationBait":
            case "Thundercall":
            case "Flintlock":
            case "RousingReincarnation":
            case "MalformedPrayer1":
            case "PointedPurgation":
            case "CloudToGround":
            case "WorldlyPursuitLast":
            case "MalformedReincarnation":
            case "MalformedPrayer2":
                return true;
            case "FightingSpirits":
                if (spell.ActionId is 34092u or 34127u)
                    goraiFightingKnockbacks.RemoveAll(k => DistanceSquared(k.Origin, spell.Location) <= 1f);
                return true;
            case "WorldlyPursuitBait":
                if (spell.ActionId == 34091u)
                    UpdateC022WorldlyPursuitBait();
                return true;
            default:
                return false;
        }
    }

    private void UpdateC022WorldlyPursuitBait()
    {
        var num = C02AmrCount("WorldlyPursuitBait");
        var slot = Array.IndexOf(goraiWorldlyOrder, num);
        goraiWorldlyBaiter = slot >= 0 ? Party.FirstOrDefault(p => p.Slot == slot) is { } pm ? Actors.GetValueOrDefault(pm.EntityId) : null : null;
    }

    private void C022GoraiEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C02AmrHas("Unenlightenment") && action is 34101u or 34133u)
            c02AmrCounts["Unenlightenment"] = C02AmrCount("Unenlightenment") + 1;

        if (C02AmrHas("TorchingTorment") && action is 34099u or 34132u)
        {
            goraiTormentCaster = null;
            goraiTormentTarget = null;
            c02AmrCounts["TorchingTorment"] = C02AmrCount("TorchingTorment") + 1;
        }

        if (C02AmrHas("SealOfScurryingSparks"))
        {
            if (action is 34053u or 34105u && goraiSparksStackResolve != default)
            {
                c02AmrCounts["SealOfScurryingSparks"] = C02AmrCount("SealOfScurryingSparks") + 1;
                goraiSparksStacks.Clear();
                goraiSparksStackResolve = default;
                UpdateC022SparksMechanic();
            }
            else if (action is 34054u or 34106u && goraiSparksSpreadResolve != default)
            {
                c02AmrCounts["SealOfScurryingSparks"] = C02AmrCount("SealOfScurryingSparks") + 1;
                goraiSparksSpreads.Clear();
                goraiSparksSpreadResolve = default;
                UpdateC022SparksMechanic();
            }
        }

        if (C02AmrHas("FlameAndSulphur")
            && action is 34059u or 34060u or 34062u or 34063u or 34108u or 34109u or 34111u or 34112u)
        {
            c02AmrCounts["FlameAndSulphur"] = C02AmrCount("FlameAndSulphur") + 1;
            goraiFlameSulphurAoes.Clear();
        }

        if (C02AmrHas("ImpurePurgationBait") && action is 34096u or 34130u)
        {
            c02AmrCounts["ImpurePurgationBait"] = C02AmrCount("ImpurePurgationBait") + 1;
            goraiImpureBaitTargets.Clear();
        }

        if (C02AmrHas("Thundercall"))
        {
            if (action is 34085u or 34123u)
            {
                goraiThundercallMiniTarget = null;
                goraiThundercallSafeOrb = null;
                var hitSet = targets != null ? new HashSet<ulong>(targets) : null;
                var act = Now.AddSeconds(4.2d);
                foreach (var o in goraiThundercallOrbs)
                    goraiThundercallAoes.Add((hitSet?.Contains(o.Actor.Id) == true, o.Actor.Position with { Y = 0 }, act, ++serial));
            }
            else if (action is 34082u or 34083u or 34121u or 34122u)
            {
                goraiThundercallAoes.RemoveAll(a => DistanceSquared(a.Origin, caster.Actor.Position) <= 1f);
                c02AmrCounts["Thundercall"] = C02AmrCount("Thundercall") + 1;
            }
        }

        if (C02AmrHas("Flintlock"))
        {
            if (action is 34085u or 34123u)
            {
                goraiFlintlockSource = Primary;
                Array.Clear(goraiFlintlockRoles);
                foreach (var p in C02AmrLivingParty())
                    if (ViewerSlot(p) is >= 0 and < 64)
                        goraiFlintlockRoles[ViewerSlot(p)] = p.Actor.Id == mainTarget
                            ? GladiatorChargeRole.Target
                            : GladiatorIsTank(p) ? GladiatorChargeRole.Share : GladiatorChargeRole.ShareNotFirst;
            }
            else if (action is 34087u or 34124u)
            {
                c02AmrCounts["Flintlock"] = C02AmrCount("Flintlock") + 1;
                goraiFlintlockSource = null;
            }
        }

        if (C02AmrHas("RousingReincarnation") && action is 34067u or 34180u)
            c02AmrCounts["RousingReincarnation"] = C02AmrCount("RousingReincarnation") + 1;

        if (C02AmrHas("MalformedPrayer1") && action is 34073u or 34075u or 34116u or 34118u)
        {
            var next = C02AmrCount("MalformedPrayer1") + 1;
            c02AmrCounts["MalformedPrayer1"] = next;
            if ((next & 1) == 0)
                UpdateC022GoraiTowers1();
        }

        if (C02AmrHas("PointedPurgation") && action is 34079u or 34120u)
        {
            var next = C02AmrCount("PointedPurgation") + 1;
            c02AmrCounts["PointedPurgation"] = next;
            goraiPurgationForbidden = (next & 2) != 0 ? ~goraiPurgationOddSoakers : goraiPurgationOddSoakers;
        }

        if (C02AmrHas("CloudToGround") && action is 34089u or 34090u or 34125u or 34126u)
        {
            c02AmrCounts["CloudToGround"] = C02AmrCount("CloudToGround") + 1;
            var pos = caster.Actor.Position with { Y = 0 };
            for (var i = 0; i < goraiExaflares.Count; ++i)
            {
                var line = goraiExaflares[i];
                if (DistanceSquared(line.Cast.Origin, pos) <= 1f)
                {
                    var rem = line.Left - 1;
                    if (rem <= 0)
                        goraiExaflares.RemoveAt(i);
                    else
                    {
                        line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                        line.Left = rem;
                    }
                    ++goraiExaflareVer;
                    break;
                }
            }
        }

        if (C02AmrHas("FightingSpirits") && action is 34092u or 34127u)
            c02AmrCounts["FightingSpirits"] = C02AmrCount("FightingSpirits") + 1;

        if (C02AmrHas("WorldlyPursuitBait") && action is 34061u or 34110u)
        {
            c02AmrCounts["WorldlyPursuitBait"] = C02AmrCount("WorldlyPursuitBait") + 1;
            UpdateC022WorldlyPursuitBait();
        }

        if (C02AmrHas("WorldlyPursuitLast") && action is 34061u or 34110u)
            c02AmrCounts["WorldlyPursuitLast"] = C02AmrCount("WorldlyPursuitLast") + 1;

        if (C02AmrHas("MalformedReincarnation") && action is 34069u or 34181u)
            c02AmrCounts["MalformedReincarnation"] = C02AmrCount("MalformedReincarnation") + 1;

        if (C02AmrHas("MalformedPrayer2") && action is 34073u or 34075u or 34116u or 34118u)
        {
            var next = C02AmrCount("MalformedPrayer2") + 1;
            c02AmrCounts["MalformedPrayer2"] = next;
            var pos = caster.Actor.Position with { Y = 0 };
            var idx = goraiTowers2.FindIndex(t => DistanceSquared(t.Position, pos) <= 1f);
            if (idx >= 0)
                goraiTowers2.RemoveAt(idx);
            if ((next & 3) == 0)
                EnableNextC022GoraiTowers2();
        }
    }

    private void UpdateC022Gorai() { }

    private int GoraiTowerNumInside(IEnumerable<BozjaActor> party, GoraiTowerEntry t)
    {
        var rSq = t.Radius * t.Radius;
        var count = 0;
        foreach (var p in party)
            if (ViewerSlot(p) is >= 0 and < 64 && (t.ForbiddenSoakers & (1UL << ViewerSlot(p))) == 0
                && DistanceSquared(p.Actor.Position, t.Position) <= rSq)
                ++count;
        return count;
    }

    private IEnumerable<BozjaAoe> C022GoraiVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
                if (goraiArenaBorder != null)
                    yield return new(goraiArenaBorder, false);
                yield break;
            case "FlameAndSulphur":
                if (Primary != null)
                    foreach (var a in goraiFlameSulphurAoes)
                        yield return new(new BozjaCast(a.Gen, rule, Primary, a.Origin, a.Rotation, a.Activation)
                        { ShapeOverride = a.Shape }, false);
                yield break;
            case "Thundercall":
                if (Primary != null)
                    foreach (var a in goraiThundercallAoes)
                        yield return new(new BozjaCast(a.Gen, rule, Primary, a.Origin, 0f, a.Activation)
                        { ShapeOverride = a.Small ? GoraiOrbSmallShape : GoraiOrbLargeShape }, false);
                yield break;
            case "CloudToGround":
                if (goraiExaflareLastVer != goraiExaflareVer || goraiExaflareLastCount != goraiExaflares.Count)
                {
                    goraiExaflarePublished.Clear();
                    BozjaExaflarePublication.Publish(goraiExaflares, Now, goraiExaflarePublished, ref serial);
                    goraiExaflareLastVer = goraiExaflareVer;
                    goraiExaflareLastCount = goraiExaflares.Count;
                }
                foreach (var a in goraiExaflarePublished)
                    yield return a;
                yield break;
            case "WorldlyPursuitLast":
                if (Primary != null && goraiWorldlyLastActivation != default)
                {
                    var rot = MathF.Atan2(Center.X - Primary.Actor.Position.X, Center.Z - Primary.Actor.Position.Z);
                    yield return new(new BozjaCast(-700250, rule, Primary, Center, rot, goraiWorldlyLastActivation)
                    { ShapeOverride = GoraiWorldlyCrossShape }, false);
                }
                yield break;
            case "MalformedPrayer1":
            case "MalformedPrayer2":
            {
                if (viewer == null || Primary == null)
                    yield break;
                var towers = C02AmrCanonical(rule.Component) == "MalformedPrayer1" ? goraiTowers1 : goraiTowers2;
                var party = C02AmrLivingParty().ToArray();
                foreach (var t in towers)
                {
                    var forbidden = ViewerSlot(viewer) is >= 0 and < 64 && (t.ForbiddenSoakers & (1UL << ViewerSlot(viewer))) != 0;
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Position) <= t.Radius * t.Radius;
                    var numInside = GoraiTowerNumInside(party, t);
                    if (forbidden || !isInside && numInside >= t.MaxSoakers)
                        yield return new(new BozjaCast(t.Gen, rule, Primary, t.Position, 0f, t.Activation)
                        { ShapeOverride = GoraiTowerShape }, false);
                }
                yield break;
            }
        }
    }

    internal IEnumerable<(BozjaActor Caster, BozjaActor Target, GeometryTemplate Shape)> C022GoraiBaitShapes(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrGorai || !Active)
            yield break;
        switch (rule.Component)
        {
            case "TorchingTorment" when goraiTormentCaster != null && goraiTormentTarget is { Actor.Dead: false }:
                yield return (goraiTormentCaster, goraiTormentTarget, GoraiTormentShape);
                break;
            case "ImpurePurgationBait" when Primary != null:
                foreach (var t in goraiImpureBaitTargets)
                    if (!t.Actor.Dead)
                        yield return (Primary, t, GoraiImpureConeShape);
                break;
            case "WorldlyPursuitBait" when Primary != null && goraiWorldlyBaiter is { Actor.Dead: false }:
                yield return (Primary, goraiWorldlyBaiter, GoraiWorldlyCrossShape);
                break;
            case "PointedPurgation":
                foreach (var (src, target) in goraiPurgationTethers)
                    if (!target.Actor.Dead)
                        yield return (src, target, GoraiPurgationConeShape);
                break;
        }
    }

    internal IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, bool Safe)> C022GoraiCustomBackground(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrGorai || !Active || rule.Component != "Flintlock" || goraiFlintlockSource == null)
            yield break;
        if (ViewerSlot(viewer) is >= 0 and < 64 and var slot
            && goraiFlintlockRoles[slot] != GladiatorChargeRole.Ignore)
        {
            var dangerous = goraiFlintlockRoles[slot] == GladiatorChargeRole.Avoid;
            var src = goraiFlintlockSource.Actor.Position;
            foreach (var p in C02AmrLivingParty())
                if (ViewerSlot(p) is >= 0 and < 64 && goraiFlintlockRoles[ViewerSlot(p)] is GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst)
                {
                    var dx = p.Actor.Position.X - src.X;
                    var dz = p.Actor.Position.Z - src.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    yield return (new RayRectangleTemplate(-4f, 4f, len), src, MathF.Atan2(dx, dz), !dangerous);
                }
        }
    }

    internal IEnumerable<(BozjaActor Actor, float Radius, bool Safe, bool Outline)> C022GoraiForegroundCircles(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrGorai || !Active)
            yield break;
        switch (rule.Component)
        {
            case "SealOfScurryingSparks":
            {
                var stacks = goraiSparksActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                var spreads = goraiSparksActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                if (spreads.Any(s => ReferenceEquals(s, viewer)))
                    yield return (viewer, 10f, false, true);
                else if (stacks.Any(s => ReferenceEquals(s, viewer)))
                    yield return (viewer, 6f, true, true);
                else if (spreads.Any(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Actor.Position)) <= 100f))
                    foreach (var s in spreads)
                        yield return (s, 10f, false, true);
                else
                    foreach (var st in stacks)
                        yield return (st, 6f, true, true);
                break;
            }
            case "Thundercall":
                foreach (var o in goraiThundercallOrbs)
                    yield return (o, o.Actor.HitboxRadius > 0f ? o.Actor.HitboxRadius : 1f, false, false);
                if (goraiThundercallMiniTarget != null)
                    yield return (goraiThundercallMiniTarget, 3f, false, true);
                if (goraiThundercallSafeOrb != null)
                    yield return (goraiThundercallSafeOrb, 1f, true, true);
                break;
            case "MalformedPrayer2" when !goraiBaitsDone2:
                foreach (var p in C02AmrLivingParty())
                    yield return (p, 4f, false, true);
                break;
        }
    }

    internal IEnumerable<(Vector3 Pos, float Radius, bool Safe)> C022GoraiTowerOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrGorai || !Active || rule.Component is not ("MalformedPrayer1" or "MalformedPrayer2"))
            yield break;
        var towers = rule.Component == "MalformedPrayer1" ? goraiTowers1 : goraiTowers2;
        var party = C02AmrLivingParty().ToArray();
        foreach (var t in towers)
        {
            if (ViewerSlot(viewer) is >= 0 and < 64 && (t.ForbiddenSoakers & (1UL << ViewerSlot(viewer))) != 0)
                continue;
            var inside = DistanceSquared(viewer.Actor.Position, t.Position) <= t.Radius * t.Radius;
            var count = GoraiTowerNumInside(party, t);
            var safe = count < t.MaxSoakers || inside && count <= t.MaxSoakers;
            if (safe || inside && count > t.MaxSoakers)
                yield return (t.Position, t.Radius, safe);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Rotation, bool Safe)> C022GoraiKnockbacks(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC02AmrGorai || !Active || C02AmrCanonical(rule.Component) != "FightingSpirits")
            yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var (origin, act, _) in goraiFightingKnockbacks)
        {
            if (WindImmune(viewer, act))
                continue;
            var dx = from.X - origin.X;
            var dz = from.Z - origin.Z;
            if (dx == 0f && dz == 0f)
                continue;
            var inv = 1f / MathF.Sqrt(dx * dx + dz * dz);
            var to = new Vector3(from.X + 16f * dx * inv, 0f, from.Z + 16f * dz * inv);
            yield return (from, to, viewer.Actor.Rotation, Arena.Contains(to, 0f));
            from = to;
        }
    }

    private IEnumerable<BozjaHint> C022GoraiHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "TorchingTorment" when goraiTormentCaster != null && goraiTormentTarget != null:
            {
                var pos = goraiTormentTarget.Actor.Position;
                if (ReferenceEquals(viewer, goraiTormentTarget))
                {
                    if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && DistanceSquared(p.Actor.Position, pos) <= 36f))
                        yield return new("Bait away from raid!");
                }
                else if (DistanceSquared(viewer.Actor.Position, pos) <= 36f)
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "SealOfScurryingSparks":
            {
                var activeSpreads = goraiSparksActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                var activeStacks = goraiSparksActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, activeSpreads, 10f, activeStacks, 6f, 2, int.MaxValue))
                    yield return h;
                break;
            }
            case "ImpurePurgationBait" when Primary != null && goraiImpureBaitTargets.Count > 0:
            {
                if (goraiImpureBaitTargets.Any(t => ReferenceEquals(t, viewer)))
                {
                    var dir = MathF.Atan2(viewer.Actor.Position.X - Primary.Actor.Position.X, viewer.Actor.Position.Z - Primary.Actor.Position.Z);
                    if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer)
                        && DungeonSourceGeometry.Contains(GoraiImpureConeShape, Primary.Actor.Position, dir, p.Actor.Position)))
                        yield return new("Bait away from raid!");
                }
                else if (goraiImpureBaitTargets.Any(t => !t.Actor.Dead
                    && DungeonSourceGeometry.Contains(GoraiImpureConeShape, Primary.Actor.Position,
                        MathF.Atan2(t.Actor.Position.X - Primary.Actor.Position.X, t.Actor.Position.Z - Primary.Actor.Position.Z),
                        viewer.Actor.Position)))
                {
                    yield return new("GTFO from baited aoe!");
                }
                break;
            }
            case "Flintlock" when goraiFlintlockSource != null && ViewerSlot(viewer) is >= 0 and < 64 and var slot:
            {
                var role = goraiFlintlockRoles[slot];
                var src = goraiFlintlockSource.Actor.Position;
                var aoes = C02AmrLivingParty()
                    .Where(p => ViewerSlot(p) is >= 0 and < 64 && goraiFlintlockRoles[ViewerSlot(p)] is GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst)
                    .Select(p =>
                    {
                        var dx = p.Actor.Position.X - src.X;
                        var dz = p.Actor.Position.Z - src.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        return (Origin: src, Dir: len > 0f ? new Vector2(dx / len, dz / len) : default, Len: len);
                    }).ToArray();
                if (role is GladiatorChargeRole.Share or GladiatorChargeRole.ShareNotFirst)
                {
                    var numShares = 0;
                    var badShare = false;
                    foreach (var aoe in aoes)
                    {
                        if (!PointInChargeRect(viewer.Actor.Position, aoe.Origin, aoe.Dir, aoe.Len, 4f)) continue;
                        if (++numShares > 1) break;
                        var distSq = DistanceSquared(viewer.Actor.Position, aoe.Origin);
                        badShare = role == GladiatorChargeRole.Share
                            ? GoraiFlintlockAnyRoleCloser(aoe, GladiatorChargeRole.ShareNotFirst, GladiatorChargeRole.TargetNotFirst, distSq)
                            : !GoraiFlintlockAnyRoleCloser(aoe, GladiatorChargeRole.Share, GladiatorChargeRole.Target, distSq);
                    }
                    if (numShares == 0) yield return new("Stay inside charge!");
                    else if (numShares > 1) yield return new("Stay in single charge!");
                    else if (badShare) yield return new(role == GladiatorChargeRole.Share ? "Move closer to charge source!" : "Hide behind tank!");
                }
                break;
            }
            case "PointedPurgation" when goraiPurgationTethers.Count > 0 && ViewerSlot(viewer) is >= 0 and < 64:
            {
                var forbidden = (goraiPurgationForbidden & (1UL << ViewerSlot(viewer))) != 0;
                if (forbidden && goraiPurgationTethers.Any(t => ReferenceEquals(t.Target, viewer)))
                    yield return new("Pass tether to a non-forbidden player!");
                else if (goraiPurgationTethers.Any(t => ReferenceEquals(t.Target, viewer)))
                {
                    var (src, target) = goraiPurgationTethers.First(t => ReferenceEquals(t.Target, viewer));
                    var dir = MathF.Atan2(target.Actor.Position.X - src.Actor.Position.X, target.Actor.Position.Z - src.Actor.Position.Z);
                    if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && DungeonSourceGeometry.Contains(GoraiPurgationConeShape, src.Actor.Position, dir, p.Actor.Position)))
                        yield return new("Bait away from raid!");
                }
                else if (goraiPurgationTethers.Any(t => DungeonSourceGeometry.Contains(GoraiPurgationConeShape, t.Source.Actor.Position,
                    MathF.Atan2(t.Target.Actor.Position.X - t.Source.Actor.Position.X, t.Target.Actor.Position.Z - t.Source.Actor.Position.Z),
                    viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "FightingSpirits":
                if (C022GoraiKnockbacks(viewer, rule).Any(m => !m.Safe))
                    yield return new("About to be knocked into danger!");
                break;
            case "WorldlyPursuitBait":
                if (ViewerSlot(viewer) is >= 0 and < 64 && goraiWorldlyOrder[ViewerSlot(viewer)] >= 0)
                    yield return new($"Order: {goraiWorldlyOrder[ViewerSlot(viewer)] + 1}", false);
                if (Primary != null && goraiWorldlyBaiter != null)
                {
                    if (ReferenceEquals(viewer, goraiWorldlyBaiter))
                    {
                        var pos = viewer.Actor.Position;
                        if (C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && DungeonSourceGeometry.Contains(GoraiWorldlyCrossShape, pos, 0f, p.Actor.Position)))
                            yield return new("Bait away from raid!");
                    }
                    else if (DungeonSourceGeometry.Contains(GoraiWorldlyCrossShape, goraiWorldlyBaiter.Actor.Position, 0f, viewer.Actor.Position))
                    {
                        yield return new("GTFO from baited aoe!");
                    }
                }
                break;
            case "MalformedPrayer1":
            case "MalformedPrayer2":
            {
                if (rule.Component == "MalformedPrayer2" && !goraiBaitsDone2)
                {
                    var rSq = 64f; // (4 * 2)^2
                    if (goraiTowers2.Any(t => DistanceSquared(t.Position, viewer.Actor.Position) <= rSq)
                        || C02AmrLivingParty().Any(p => !ReferenceEquals(p, viewer) && DistanceSquared(p.Actor.Position, viewer.Actor.Position) <= rSq))
                        yield return new("Bait away from other towers!");
                }
                var towers = rule.Component == "MalformedPrayer1" ? goraiTowers1 : goraiTowers2;
                if (towers.Count == 0)
                    yield break;
                var party = C02AmrLivingParty().ToArray();
                var gtfo = ViewerSlot(viewer) is >= 0 and < 64 && towers.Any(t => (t.ForbiddenSoakers & (1UL << ViewerSlot(viewer))) != 0
                    && DistanceSquared(viewer.Actor.Position, t.Position) <= t.Radius * t.Radius);
                if (gtfo)
                {
                    yield return new("GTFO from tower!");
                    yield break;
                }
                var soakedIndex = ViewerSlot(viewer) is >= 0 and < 64 ? towers.FindIndex(t => (t.ForbiddenSoakers & (1UL << ViewerSlot(viewer))) == 0
                    && DistanceSquared(viewer.Actor.Position, t.Position) <= t.Radius * t.Radius) : -1;
                if (soakedIndex >= 0)
                {
                    var t = towers[soakedIndex];
                    var count = GoraiTowerNumInside(party, t);
                    if (count < t.MinSoakers) yield return new("Too few soakers in the tower!");
                    else if (count > t.MaxSoakers) yield return new("Too many soakers in the tower!");
                    else yield return new("Soak the tower!", false);
                }
                else if (ViewerSlot(viewer) is >= 0 and < 64 && towers.Any(t => (t.ForbiddenSoakers & (1UL << ViewerSlot(viewer))) == 0
                    && GoraiTowerNumInside(party, t) < t.MaxSoakers))
                {
                    yield return new("Soak the tower!");
                }
                break;
            }
        }
    }

    private IEnumerable<string> C022GoraiGlobalHints(BozjaRule rule)
    {
        if (C02AmrCanonical(rule.Component) == "SealOfScurryingSparks"
            && goraiSparksSpreadResolve != default && goraiSparksStackResolve != default)
        {
            var order = goraiSparksSpreadResolve > goraiSparksStackResolve ? "Stack -> Spread" : "Spread -> Stack";
            yield return $"Debuff order: {order}";
        }
    }

    private bool GoraiFlintlockAnyRoleCloser((Vector3 Origin, Vector2 Dir, float Len) aoe,
        GladiatorChargeRole role1, GladiatorChargeRole role2, float thresholdSq)
    {
        foreach (var p in C02AmrLivingParty())
        {
            if (ViewerSlot(p) is < 0 or >= 64) continue;
            var r = goraiFlintlockRoles[ViewerSlot(p)];
            if ((r == role1 || r == role2)
                && PointInChargeRect(p.Actor.Position, aoe.Origin, aoe.Dir, aoe.Len, 4f)
                && DistanceSquared(p.Actor.Position, aoe.Origin) < thresholdSq)
                return true;
        }
        return false;
    }

    private IEnumerable<BozjaZone> C022GoraiNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "ArenaChange":
            case "FlameAndSulphur":
            case "Thundercall":
            case "CloudToGround":
            case "WorldlyPursuitLast":
                foreach (var aoe in C022GoraiVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c02amr/gorai/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "TorchingTorment" when goraiTormentTarget != null:
                if (!ReferenceEquals(viewer, goraiTormentTarget))
                    yield return new("c02amr/gorai/torment", rule.Component, default,
                        GoraiTormentShape, goraiTormentTarget.Actor.Position, 0f);
                else
                    foreach (var p in C02AmrLivingParty())
                        if (!ReferenceEquals(p, viewer))
                            yield return new($"c02amr/gorai/torment/own/{p.BirthOrder}", rule.Component, default,
                                GoraiTormentShape, p.Actor.Position, 0f);
                break;
            case "SealOfScurryingSparks":
            {
                var activeSpreads = goraiSparksActiveSpreads.Where(a => !a.Actor.Dead).ToArray();
                var activeStacks = goraiSparksActiveStacks.Where(a => !a.Actor.Dead).ToArray();
                foreach (var z in C02AmrStackSpreadNavigation(viewer, "c02amr/gorai/sparks", rule,
                    activeSpreads, 10f, goraiSparksSpreadResolve, activeStacks, 6f, 2, int.MaxValue, goraiSparksStackResolve))
                    yield return z;
                break;
            }
            case "ImpurePurgationBait" when Primary != null && goraiImpureBaitTargets.Count > 0:
                foreach (var t in goraiImpureBaitTargets)
                {
                    if (t.Actor.Dead) continue;
                    if (!ReferenceEquals(t, viewer))
                        yield return new($"c02amr/gorai/impure/{t.BirthOrder}", rule.Component, goraiImpureBaitActivation,
                            GoraiImpureConeShape, Primary.Actor.Position,
                            MathF.Atan2(t.Actor.Position.X - Primary.Actor.Position.X, t.Actor.Position.Z - Primary.Actor.Position.Z));
                    else
                        foreach (var p in C02AmrLivingParty())
                            if (!ReferenceEquals(p, viewer))
                                yield return new($"c02amr/gorai/impure/own/{p.BirthOrder}", rule.Component, goraiImpureBaitActivation,
                                    new FanTemplate(100f, 45f * MathConstants.DegToRad), Primary.Actor.Position,
                                    MathF.Atan2(p.Actor.Position.X - Primary.Actor.Position.X, p.Actor.Position.Z - Primary.Actor.Position.Z));
                }
                break;
            case "Flintlock" when goraiFlintlockSource != null && ViewerSlot(viewer) is >= 0 and < 64 and var slot:
            {
                var role = goraiFlintlockRoles[slot];
                var src = goraiFlintlockSource.Actor.Position;
                var aoes = C02AmrLivingParty()
                    .Where(p => ViewerSlot(p) is >= 0 and < 64 && goraiFlintlockRoles[ViewerSlot(p)] is GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst)
                    .Select(p =>
                    {
                        var dx = p.Actor.Position.X - src.X;
                        var dz = p.Actor.Position.Z - src.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        return (Origin: src, Rot: MathF.Atan2(dx, dz), Len: len, Id: p.BirthOrder);
                    }).ToArray();
                if (role is GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst)
                {
                    var closest = C02AmrLivingParty()
                        .Where(p => ViewerSlot(p) is >= 0 and < 64 && goraiFlintlockRoles[ViewerSlot(p)] is GladiatorChargeRole.Share or GladiatorChargeRole.ShareNotFirst)
                        .MinBy(p => DistanceSquared(p.Actor.Position, viewer.Actor.Position));
                    if (closest != null)
                    {
                        var dx = closest.Actor.Position.X - src.X;
                        var dz = closest.Actor.Position.Z - src.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        var dir = len > 0f ? new Vector2(dx / len, dz / len) : default;
                        yield return new("c02amr/gorai/flintlock/stack", rule.Component, default,
                            new JeunoInvertedRectTemplate(src, MathF.Atan2(dir.X, dir.Y), len, 0f, 2f, dir), src, 0f);
                    }
                }
                else if (role is GladiatorChargeRole.Share or GladiatorChargeRole.ShareNotFirst)
                {
                    if (aoes.Length > 0)
                    {
                        var a = aoes[0];
                        var dir = new Vector2(MathF.Sin(a.Rot), MathF.Cos(a.Rot));
                        yield return new($"c02amr/gorai/flintlock/share/{a.Id}", rule.Component, default,
                            new JeunoInvertedRectTemplate(a.Origin, a.Rot, a.Len, 0f, 4f, dir), a.Origin, 0f);
                    }
                }
                else if (role == GladiatorChargeRole.Avoid)
                {
                    foreach (var a in aoes)
                        yield return new($"c02amr/gorai/flintlock/avoid/{a.Id}", rule.Component, default,
                            new RayRectangleTemplate(-4f, 4f, a.Len), a.Origin, a.Rot);
                }
                break;
            }
            case "MalformedPrayer1":
            case "MalformedPrayer2":
            {
                var towers = rule.Component == "MalformedPrayer1" ? goraiTowers1 : goraiTowers2;
                if (towers.Count == 0 || ViewerSlot(viewer) is < 0 or >= 64)
                    yield break;
                var party = C02AmrLivingParty().ToArray();
                var inTower = false;
                var missing = false;
                var candidates = new List<Vector3>();
                var avoids = new List<GoraiTowerEntry>();
                foreach (var t in towers)
                {
                    var forbidden = (t.ForbiddenSoakers & (1UL << ViewerSlot(viewer))) != 0;
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Position) <= t.Radius * t.Radius;
                    var count = GoraiTowerNumInside(party, t);
                    var correct = count >= t.MinSoakers && count <= t.MaxSoakers;
                    if (isInside && correct) inTower = true;
                    if (count < t.MaxSoakers) missing = true;
                    if (!forbidden && (count < t.MaxSoakers || isInside && correct))
                        candidates.Add(t.Position);
                    else if (forbidden || count > t.MaxSoakers || !isInside && correct)
                        avoids.Add(t);
                }
                if (candidates.Count > 0 && (avoids.Count == 0 || inTower || missing))
                    yield return new($"c02amr/gorai/{rule.Component}/join", rule.Component, towers[0].Activation,
                        null, default, 0f, [.. candidates], JoinRadius: 4f, Goal: candidates.Count > 1);
                else if (!inTower)
                    foreach (var a in avoids)
                        yield return new($"c02amr/gorai/{rule.Component}/avoid/{a.Gen}", rule.Component, a.Activation,
                            GoraiTowerShape, a.Position, 0f);
                break;
            }
            case "PointedPurgation":
            {
                foreach (var (src, target) in goraiPurgationTethers)
                {
                    if (src.Actor.Dead) continue;
                    if (!ReferenceEquals(target, viewer))
                    {
                        var dir = MathF.Atan2(target.Actor.Position.X - src.Actor.Position.X, target.Actor.Position.Z - src.Actor.Position.Z);
                        yield return new($"c02amr/gorai/purgation/{src.BirthOrder}/{target.BirthOrder}", rule.Component, goraiPurgationActivation,
                            GoraiPurgationConeShape, src.Actor.Position, dir);
                    }
                    else
                    {
                        foreach (var p in C02AmrLivingParty())
                        {
                            if (ReferenceEquals(p, viewer)) continue;
                            var dir = MathF.Atan2(p.Actor.Position.X - src.Actor.Position.X, p.Actor.Position.Z - src.Actor.Position.Z);
                            yield return new($"c02amr/gorai/purgation/own/{p.BirthOrder}", rule.Component, goraiPurgationActivation,
                                new FanTemplate(100f, 45f * MathConstants.DegToRad), src.Actor.Position, dir);
                        }
                    }
                }
                break;
            }
            case "WorldlyPursuitBait" when Primary != null && goraiWorldlyBaiter is { Actor.Dead: false }:
                if (!ReferenceEquals(goraiWorldlyBaiter, viewer))
                    yield return new("c02amr/gorai/worldlybait", rule.Component, default,
                        GoraiWorldlyCrossShape, goraiWorldlyBaiter.Actor.Position, 0f);
                else
                    foreach (var p in C02AmrLivingParty())
                        if (!ReferenceEquals(p, viewer))
                            yield return new($"c02amr/gorai/worldlybait/own/{p.BirthOrder}", rule.Component, default,
                                GoraiWorldlyCrossShape, p.Actor.Position, 0f);
                break;
        }
    }

    private IEnumerable<BozjaDamage> C022GoraiDamage(BozjaRule rule)
    {
        switch (C02AmrCanonical(rule.Component))
        {
            case "SealOfScurryingSparks":
            {
                var spreadMask = PartyMask(a => goraiSparksActiveSpreads.Contains(a));
                if (spreadMask != 0) yield return new(spreadMask, goraiSparksSpreadResolve, "Raidwide");
                break;
            }
            case "ImpurePurgationBait" when Primary is { Actor.Dead: false } && goraiImpureBaitTargets.Count > 0:
            {
                var mask = PartyMask(p => goraiImpureBaitTargets.Contains(p));
                if (mask != 0) yield return new(mask, goraiImpureBaitActivation, "Raidwide");
                break;
            }
            case "PointedPurgation" when goraiPurgationTethers.Count > 0:
            {
                ulong mask = 0;
                foreach (var (src, target) in goraiPurgationTethers)
                    if (!src.Actor.Dead)
                        mask |= PartyMask(p => ReferenceEquals(p, target));
                if (mask != 0) yield return new(mask, goraiPurgationActivation, "Tankbuster");
                break;
            }
            case "Flintlock" when goraiFlintlockSource != null:
            {
                var src = goraiFlintlockSource.Actor.Position;
                foreach (var t in C02AmrLivingParty())
                {
                    if (ViewerSlot(t) is < 0 or >= 64 || goraiFlintlockRoles[ViewerSlot(t)] is not (GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst))
                        continue;
                    var dx = t.Actor.Position.X - src.X;
                    var dz = t.Actor.Position.Z - src.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var dir = len > 0f ? new Vector2(dx / len, dz / len) : default;
                    var mask = PartyMask(p => PointInChargeRect(p.Actor.Position, src, dir, len, 4f));
                    yield return new(mask, default, "");
                }
                break;
            }
            case "MalformedPrayer1" when goraiTowers1.Count > 0:
            {
                ulong mask = 0;
                foreach (var t in goraiTowers1)
                    mask |= PartyMask(p => ViewerSlot(p) is >= 0 and < 64 && (t.ForbiddenSoakers & (1UL << ViewerSlot(p))) == 0
                        && DistanceSquared(p.Actor.Position, t.Position) <= t.Radius * t.Radius);
                yield return new(mask, goraiTowers1[0].Activation, "");
                break;
            }
            case "MalformedPrayer2" when goraiTowers2.Count > 0:
            {
                ulong mask = 0;
                foreach (var t in goraiTowers2)
                    mask |= PartyMask(p => ViewerSlot(p) is >= 0 and < 64 && (t.ForbiddenSoakers & (1UL << ViewerSlot(p))) == 0
                        && DistanceSquared(p.Actor.Position, t.Position) <= t.Radius * t.Radius);
                yield return new(mask, goraiTowers2[0].Activation, "");
                break;
            }
        }
    }
}
