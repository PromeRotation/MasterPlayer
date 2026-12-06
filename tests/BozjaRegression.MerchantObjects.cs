using System.Numerics;
using System.Text.Json;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using PuppetSource = BossMod.Dawntrail.Variant.V01MerchantsTale.V07StonePuppet.V07StonePuppet;
using MawSource = BossMod.Dawntrail.Variant.V01NMerchantsTale.V08NYawningMaw.V08YawningMaw;

internal static partial class BozjaRegression
{
    private static void RunMerchantObjects(Action<string, Action> run)
    {
        run("MerchantObjects source resolved custom puppet arena export", MerchantObjectsArenaExport);
        run("MerchantObjects source shared enemies map first match destruction recreation priority and strip", MerchantObjectsLists);
        run("MerchantObjects source Magnetic callback actor separate target FIFO Finish death and generations", MerchantObjectsBaits);
        run("MerchantObjects source Maw cold hot Inhale nearest hitbox and map list priority", MerchantObjectsInhale);
        run("MerchantObjects native target baseline passive height fate and engaged candidates", MerchantObjectsTargetBaseline);
    }

    private static void MerchantObjectsArenaExport()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        using var source = new PuppetSource(f.Session.World, f.Session.World.Actors.Find(1)!);
        var arena = (ArenaBoundsCustom)source.Arena.Bounds;
        Check(arena.Polygon.Parts.Count == 1, "MerchantObjects source single custom arena contour");
        if (Environment.GetEnvironmentVariable("MERCHANT_OBJECTS_ARENA_EXPORT") is not { } path) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            Center = new[] { source.Arena.Center.X, source.Arena.Center.Z },
            arena.Radius,
            Parts = arena.Polygon.Parts.Select(p => p.Vertices.Select(v => new[] { v.X, v.Z }).ToArray()).ToArray(),
        }));
    }

    private static CastrumFixture MerchantObjectsFixture(bool puppet, bool combat = true)
        => new(combat, alliance: puppet ? MerchantObjectsCatalog.Puppet : MerchantObjectsCatalog.Maw)
        { ContentFinderOverride = 1066 };

    private static void MerchantObjectsState(CastrumFixture f)
    {
        var source = f.Source!;
        var expected = source.Enemies(0x4ACD);
        Check(expected.Select(a => (a.InstanceID, a.IsDead, a.IsDestroyed, a.Position.ToVec3()))
            .SequenceEqual(f.Native.MerchantObjects.Select(a => (a.Actor.Id, a.Actor.Dead, a.Destroyed, a.Actor.Position))),
            "MerchantObjects shared list ordered original actor state");
        var ai = new AIHints();
        foreach (var actor in f.Session.World.Actors.Where(a => a.OID != 0))
        {
            var enemy = new AIHints.Enemy(actor, 0, false);
            ai.PotentialTargets.Add(enemy);
            if ((uint)actor.CharacterSpawnIndex < ai.Enemies.Length) ai.Enemies[actor.CharacterSpawnIndex] = enemy;
        }
        foreach (var component in source.Components) component.AddAIHints(0, f.Viewer, default, ai);
        foreach (var enemy in ai.PotentialTargets)
            Check(enemy.Priority == (f.Native.TargetPriority(f.Native.Actors[enemy.Actor.InstanceID].Actor) ?? 0),
                "MerchantObjects invincible means priority -2 without hard forbidden target " + enemy.Actor.InstanceID);
        Check(ai.ForbiddenTargets.Count == 0, "MerchantObjects source -2 never becomes hard forbidden targets");
    }

    private static void MerchantObjectsLists()
    {
        foreach (var puppet in new[] { true, false })
        {
            using var f = MerchantObjectsFixture(puppet);
            var point = puppet ? new Vector3(129, 0, -638) : new Vector3(295, 0, 692);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x4ACD, point));
            f.Actors.Add(Cll1Fixture.Actor(31, 0x4ACD, point + new Vector3(2, 0, 2)) with { Dead = true, Targetable = false });
            f.Actors.Add(Cll1Fixture.Actor(32, 0x4ACD, point + new Vector3(2.001f, 0, 0)));
            f.Frame(0);
            MerchantObjectsState(f);
            if (puppet)
                for (var x = 115f; x < 185; x += .371f)
                    for (var z = -660f; z < -610; z += .417f)
                        Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                            "MerchantObjects resolved custom contour geometry");
            var index = (byte)(puppet ? 0x26 : 0x36);
            void Map(double t, byte mapIndex, uint state = 0x20001)
            {
                f.Frame(t, packet: new MechanicEventMapEffect(mapIndex, state),
                    native: () => f.Region.MapEffect(mapIndex, state));
                MerchantObjectsState(f);
            }
            Map(1, index, 0x40004);
            Map(2, index);
            Check(f.Native.MerchantObjects.Select(a => a.Actor.Id).SequenceEqual([31ul, 32ul]), "MerchantObjects Map removes first only");
            f.Frame(3);
            MerchantObjectsState(f);
            Map(4, index);
            Check(f.Native.MerchantObjects.Single().Actor.Id == 32, "MerchantObjects per-axis two bound included, outside retained");
            f.Actors.RemoveAll(a => a.Id == 30);
            f.Frame(5);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x4ACD, point));
            f.Frame(6);
            MerchantObjectsState(f);
            Check(f.Native.MerchantObjects.Select(a => a.Actor.Id).SequenceEqual([32ul, 30ul]), "MerchantObjects only new Created readds map removed actor");
            f.Actors.RemoveAll(a => a.Id is 30 or 31 or 32);
            f.Frame(7);
            MerchantObjectsState(f);
            Check(f.Native.TargetPriority(f.Native.Primary!.Actor) == (puppet ? -2 : null), "MerchantObjects puppet charge differs from empty gem list");
            Map(8, 0x29);
            Check(f.Native.TargetPriority(f.Native.Primary!.Actor) == null, "MerchantObjects charge releases puppet priority");
            (byte Index, Vector3 Position)[] remainingMaps = puppet
                ? [(0x27, new(150, 0, -632)), (0x28, new(179, 0, -649))]
                : [(0x37, new(287, 0, 684)), (0x38, new(297, 0, 670)), (0x39, new(313, 0, 679))];
            for (var i = 0; i < remainingMaps.Length; ++i)
            {
                var actorId = (ulong)(50 + i);
                f.Actors.Add(Cll1Fixture.Actor(actorId, 0x4ACD, remainingMaps[i].Position));
                f.Frame(9 + 2 * i);
                Map(10 + 2 * i, remainingMaps[i].Index);
                Check(f.Native.MerchantObjects.All(a => a.Actor.Id != actorId), "MerchantObjects all source Map coordinate mappings");
            }
        }
    }

    private static void MerchantObjectsBaits()
    {
        using var f = MerchantObjectsFixture(true);
        f.Frame(0);
        void Icon(double at, ulong actor, ulong target) => f.Frame(at, packet: new MechanicEventIcon(315, target, actor),
            native: () => f.Region.Icon(actor, 315, target));
        Icon(1, 100, 101);
        Icon(2, 101, 0xFFFFFFFF);
        var source = f.Source!.Components.OfType<BaitAwayIcon>().Single();
        var actual = f.Native.MerchantMagneticViews(f.NativeViewer).ToArray();
        Check(source.CurrentBaits.Count == 2 && actual.Length == 2
            && source.CurrentBaits[0].Target.InstanceID == actual[0].Cast.Target!.Actor.Id
            && actual[0].Cast.Activation == START.AddSeconds(6.1d)
            && ReferenceEquals(f.Native.MerchantMagneticTarget, f.Native.Actors[101]), "MerchantObjects Icon callback target and FIFO activation");
        f.Change(20, a => a with { Cast = f.Spell(45721, 3) });
        f.Frame(3);
        f.Change(20, a => a with { Cast = null });
        f.Frame(4);
        Check(f.Native.MerchantMagneticViews(f.NativeViewer).Count() == 2, "MerchantObjects Finish retains baits and target");
        f.Effect(5, 45721);
        Check(source.CurrentBaits.Count == 1 && f.Native.MerchantMagneticTarget == null
            && f.Native.MerchantMagneticViews(f.NativeViewer).Single().Cast.Activation == START.AddSeconds(7.1d),
            "MerchantObjects arbitrary Effect removes first only and clears callback target");
        f.Change(101, a => a with { Dead = true });
        f.Frame(6);
        Check(source.CurrentBaits.Count == 0 && !f.Native.MerchantMagneticViews(f.NativeViewer).Any(), "MerchantObjects Update prunes dead target");
        Icon(7, 100, 100);
        f.Actors.RemoveAll(a => a.Id == 100);
        f.Frame(8, compare: false);
        f.Actors.Add(Cll1Fixture.Actor(100, 0, f.Center + Vector3.UnitX * 3) with { Kind = 1, SubKind = 4 });
        f.Frame(9);
        Check(f.Native.MerchantMagneticViews(f.NativeViewer).Single().Outline
            && !ReferenceEquals(f.Native.MerchantMagneticViews(f.NativeViewer).Single().Cast.Target, f.NativeViewer)
            && source.CurrentBaits[0].Target.IsDestroyed,
            "MerchantObjects display compares viewer ID while navigation retains original target reference");
        f.Effect(10, 45721);
        f.Effect(11, 45721);
    }

    private static void MerchantObjectsInhale()
    {
        using var f = MerchantObjectsFixture(false, false);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4ACD, f.Center + Vector3.UnitX * 14) with { HitboxRadius = 9 });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4ACD, f.Center + Vector3.UnitX * 12) with { HitboxRadius = .5f });
        f.Change(20, a => a with { Cast = f.Spell(45719, 0) });
        f.Frame(0);
        f.Change(1, a => a with { InCombat = true });
        f.Frame(.1);
        Check(f.Native.MerchantInhaling, "MerchantObjects cold Start suppresses gem navigation");
        f.Change(20, a => a with { Cast = null });
        f.Frame(1);
        Check(!f.Native.MerchantInhaling && f.Native.MerchantClosestObject(f.NativeViewer)?.Actor.Id == 30,
            "MerchantObjects nearest uses unbounded raw hitbox distance");
        f.Change(20, a => a with { Cast = f.Spell(45719, 2) });
        f.Frame(2);
        f.Effect(3, 45719);
        Check(f.Native.MerchantInhaling, "MerchantObjects Effect does not end Inhale");
        f.Change(20, a => a with { Cast = null });
        f.Frame(4);
        MerchantObjectsState(f);
    }

    private static void MerchantObjectsTargetBaseline()
    {
        var center = MerchantObjectsCatalog.Maw.Center;
        var unknown = Cll1Fixture.Actor(40, 0x7777, center) with { ObjectIndex = 6, IsEnemy = true };
        Check(QuestTargetPriority.Select(1315, [unknown], 0, center, assignedPriority: _ => null) == 0,
            "MerchantObjects source passive enemy retains Undesirable baseline");
        unknown = unknown with { AggroPlayer = true };
        Check(QuestTargetPriority.Select(1315, [unknown], 0, center, assignedPriority: _ => null) == 40,
            "MerchantObjects source engaged enemy retains default zero");
        Check(QuestTargetPriority.Select(1315, [unknown with { Position = center + Vector3.UnitY * 13 }], 0, center,
            assignedPriority: _ => null) == 0, "MerchantObjects unassigned enemy retains height Invincible baseline");
        Check(QuestTargetPriority.Select(1315, [unknown with { FateId = 123 }], 0, center,
            assignedPriority: _ => null) == 0, "MerchantObjects unassigned enemy retains Fate Invincible baseline");
        Check(QuestTargetPriority.Select(1315, [unknown], 40, center, assignedPriority: _ => -2) == 0,
            "MerchantObjects protected primary remains excluded from direct selection");
    }
}
