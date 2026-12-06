using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Replay;

internal static partial class CrescentFateVariantRegression
{
    internal static void InconstantGardenerFullTest()
    {
        using var f = new Fixture("InconstantGardener");
        f.World.Execute(new BossMod.ClientState.OpActiveFateChange(
            new(f.Fate.Id, f.Fate.Center, f.Fate.Radius, 0, 0, 0)));
        typeof(OpenWorldFate).GetMethod("UpdateFateArena",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(f.Module, null);

        // 1. Standard AOE casts: GardenersHymn (48032), OdeOfTheUnderfoot (48037)
        f.Cast(48032u, total: 3f, location: new(102f, 0f, 102f));
        f.Compare("GardenersHymn cast");
        f.End();
        f.Compare("GardenersHymn finish");

        f.Cast(48037u, total: 3f, location: new(98f, 0f, 98f));
        f.Compare("OdeOfTheUnderfoot cast");

        // 2. SeededLightBurst (0x4C43 seed -> 0x4C42 48032 caster.Position prediction + 3.5s -> 48033 cast/effect)
        f.Add(new()
        {
            Id = 29u,
            Oid = 0x4C42u,
            Kind = 2,
            SubKind = 5,
            Hp = 100,
            MaxHp = 100,
            Position = new(108f, 0f, 100f),
        });
        f.Add(new()
        {
            Id = 30u,
            Oid = 0x4C43u,
            Kind = 2,
            SubKind = 5,
            Hp = 100,
            MaxHp = 100,
            Position = new(108f, 0f, 100f),
        });
        f.Sync();
        f.Cast(48032u, source: 29u, total: 3f, location: new(112f, 0f, 100f));
        CheckGardenerExtras(f, "SeededLightBurst predicted from 48032");

        f.Cast(48033u, source: 30u, total: 3.5f, location: new(108f, 0f, 100f));
        CheckGardenerExtras(f, "SeededLightBurst replaced by 48033 cast");

        f.Effect(48033u, source: 30u, sequence: 11u);
        f.Sync();
        CheckGardenerExtras(f, "SeededLightBurst removed by 48033 Effect");

        // 3. IambicMarch (StatusDrivenForcedMarch: 5142 Forward, 5143 AboutFace, 1257 ForcedMarch)
        void Status(uint sid, bool gain, double duration = 4d)
        {
            f.World.Execute(gain
                ? new BossMod.ActorState.OpStatus(100u, 0, new(sid, 0, f.Now.AddSeconds(duration), 1u))
                : new BossMod.ActorState.OpStatus(100u, 0, new()));
            f.Set(100u, a =>
            {
                var list = a.Statuses.Where(s => s.Id != sid).ToList();
                if (gain)
                    list.Add(new(sid, 0, 1u, f.Now.AddSeconds(duration)) { SlotIndex = 0 });
                return a with { Statuses = list.ToArray() };
            });
            f.Sync();
        }

        f.Set(100u, a => a with { Position = new(100f, 0f, 100f), Rotation = 0f });
        f.Actor(100u).PosRot = new(100f, 0f, 100f, 0f);
        f.Sync();

        Status(5142u, true, 3.0d); // Forward (+2s * 6.6 = +13.2y South -> inside safe arena if facing safe)
        CheckGardenerExtras(f, "ForcedMarch Forward pending safe");

        Status(5142u, false);
        f.Set(100u, a => a with { Position = new(100f, 0f, 125f), Rotation = 0f });
        f.Actor(100u).PosRot = new(100f, 0f, 125f, 0f);
        Status(5142u, true, 3.0d); // Marching further South goes outside radius 40 arena -> unsafe destination
        CheckGardenerExtras(f, "ForcedMarch out of bounds hint/goal");

        Status(5142u, false);
        f.End();
        f.Set(100u, a => a with { Position = new(100f, 0f, 100f), Rotation = 0f });
        f.Actor(100u).PosRot = new(100f, 0f, 100f, 0f);
        Status(5143u, true, 3.0d); // AboutFace from safe center
        CheckGardenerExtras(f, "ForcedMarch AboutFace safe facing");

        Status(5143u, false);
        f.End(source: 29u);
        f.End(source: 30u);
        f.End(source: 2u);
    }

    private static void CheckGardenerExtras(Fixture f, string label)
    {
        var viewer = f.Actors.Single(a => a.Id == 100u);
        var srcViewer = f.Actor(100u);

        var burstComp = f.Module.Components.Single(c => c.GetType().Name == "Burst");
        var expectedBursts = ((GenericAOEs)burstComp).ActiveAOEs(0, srcViewer).ToArray();
        var actualBursts = f.Native("Burst");
        Check(expectedBursts.Length == actualBursts.Length,
            $"InconstantGardener Burst count ({label}): src={expectedBursts.Length} nat={actualBursts.Length}");
        for (var i = 0; i < actualBursts.Length; ++i)
        {
            Check(expectedBursts[i].Activation == actualBursts[i].Activation
                && MathF.Abs(expectedBursts[i].Origin.X - actualBursts[i].Origin.X) < 0.01f
                && MathF.Abs(expectedBursts[i].Origin.Z - actualBursts[i].Origin.Z) < 0.01f,
                $"InconstantGardener Burst[{i}] ({label}) mismatch");
        }

        var marchComp = (StatusDrivenForcedMarch)f.Module.Components.Single(c => c.GetType().Name == "IambicMarch");
        var srcMoves = marchComp.ForcedMovements(srcViewer);
        var natMoves = f.Model.GardenerForcedMovements(viewer);
        Check(srcMoves.Count == natMoves.Count,
            $"InconstantGardener March moves ({label}): src={srcMoves.Count} nat={natMoves.Count}");
        for (var i = 0; i < natMoves.Count; ++i)
        {
            Check(Vector3.DistanceSquared(srcMoves[i].from.ToVec3(), natMoves[i].From) < 0.001f
                && Vector3.DistanceSquared(srcMoves[i].to.ToVec3(), natMoves[i].To) < 0.001f,
                $"InconstantGardener March segment {i} ({label}) mismatch");
        }

        var srcHints = new BossComponent.TextHints();
        marchComp.AddHints(0, srcViewer, srcHints);
        var natHint = f.Model.GardenerHint(viewer);
        Check((srcHints.Count > 0) == (natHint != null),
            $"InconstantGardener March hint ({label}): src={srcHints.Count} nat={natHint}");

        var ai = new AIHints();
        marchComp.AddAIHints(0, srcViewer, default, ai);
        var eval = f.Model.EvaluateGardenerMarch(viewer);
        var natNav = f.Model.GardenerNavigation(viewer);
        Check(ai.GoalZones.Count == natNav.Count(z => z.Goal),
            $"InconstantGardener March Goal count ({label}): src={ai.GoalZones.Count} nat={natNav.Count(z => z.Goal)}");
        Check(ai.ForbiddenZones.Count == natNav.Count(z => !z.Goal),
            $"InconstantGardener March Forbidden count ({label}): src={ai.ForbiddenZones.Count} nat={natNav.Count(z => !z.Goal)}");
        if (eval.NeedGoalZone && ai.GoalZones.Count == 1)
        {
            var goalGeo = natNav.Single(z => z.Goal).Shape!.Resolve(f.Model.Center, 0f, null);
            for (var x = -25f; x <= 25f; x += 5f)
                for (var z = -25f; z <= 25f; z += 5f)
                {
                    var p = new Vector3(100f + x, 0f, 100f + z);
                    Check((ai.GoalZones[0](new(p.X, p.Z)) > 0f) == goalGeo.Contains(p, 0f),
                        $"InconstantGardener March Goal point ({label}) ({p.X},{p.Z})");
                }
        }
    }
}
