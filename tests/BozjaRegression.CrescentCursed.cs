using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;

internal static partial class BozjaRegression
{
    private static void RunCrescentCursed(Action<string, Action> run)
    {
        run("Crescent Cursed source validated all actions boundary and raidwide", CrescentCursedOrdinary);
        run("Crescent Cursed source gas lane live actor pulse dedup strict expiry and obstacles", CrescentCursedGas);
        run("Crescent Cursed source barrier ordered raw damage evidence status slots and priority", CrescentCursedBarrier);
    }

    private static void CrescentCursedOrdinary()
    {
        using var f = CrescentCEFixture(CrescentCursedCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in CrescentCursedCatalog.Definition.Rules.Single(r => r.Component == "CursedResurgenceAOEs").Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2) }); f.Frame(time);
            DisplacementEffect(f, time += 2.3d, action);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
        }
        foreach (var action in new uint[] { 0xBC90, 0xBC95 })
        {
            f.Change(1, a => a with { Cast = f.Spell(action, time, total: 2) }); f.Frame(time);
            f.Change(1, a => a with { Cast = null }); f.Frame(time += .1d);
        }
    }

    private static void CrescentCursedGas()
    {
        using var f = CrescentCEFixture(CrescentCursedCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4C47, f.Center + new Vector3(5.5f, 0, 10)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x4C47, f.Center + new Vector3(5.501f, 0, 10)));
        f.Frame(0);
        f.Change(20, a => a with { Position = f.Center, Cast = f.Spell(0xBC89, .1, total: 2) with { Rotation = 0 } }); f.Frame(.1);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "CauterizedNecrohaze") == 1,
            "Cauterize lane includes exact half-width 5.5 and excludes outside");
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 12, Rotation = .713f });
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        void Catching(double at) => f.Frame(at,
            packet: new MechanicEventActionEffect(30, 1, 0xBC8B, 0, 0, default, 300, 0, 0, []),
            native: () => f.Region.Effect(30, 0xBC8B, globalSequence: 300));
        Catching(.3);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "CauterizedNecrohaze"),
            "Catching source resolves while persistent gas remains");
        Catching(.4);
        Check(((GenericAOEs)f.Source!.Components.Single(c => c.GetType().Name == "CauterizedNecrohaze")).NumCasts
            == f.Native.CrescentCatchingNumCasts && f.Native.CrescentCatchingNumCasts == 2,
            "Catching duplicates retain source count");
        void Pulse(double time, uint action = 0xBC8C, uint sequence = 100)
            => f.Frame(time, packet: new MechanicEventActionEffect(20, 1, action, 0, 0, default, sequence, 0, 0, []),
                native: () => f.Region.Effect(20, action, globalSequence: sequence));
        Pulse(.5);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 7 }); f.Frame(.6);
        Pulse(.7);
        f.Frame(1.4);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "MovingNecrohaze") == 1,
            "Pulse remains at exact .9 lifetime; duplicate does not extend");
        f.Frame(1.4001);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "MovingNecrohaze"), "Strict pulse expiry");
        Pulse(1.5);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "MovingNecrohaze"), "Permanent event dedup after expiry");
        Pulse(1.6, sequence: 0); Pulse(1.7, sequence: 0);
        f.Change(20, a => a with { Dead = true }); f.Frame(1.8);
        f.Change(20, a => a with { Dead = false }); f.Frame(1.9);
        Pulse(2, 0xBC8D);
        Pulse(2.1, 0xBC94);
        Check(((GenericAOEs)f.Source.Components.Single(c => c.GetType().Name == "MovingNecrohaze")).NumCasts
            == f.Native.CrescentMovingGasNumCasts && f.Native.CrescentMovingGasNumCasts == 4,
            "Moving gas counts zero sequences and distinct actions, deactivate only clears active");
        f.Change(30, a => a with { Dead = true }); f.Frame(2.2);
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(2.3);
        f.Frame(4.4); f.Frame(4.4001);
    }

    private static void CrescentCursedBarrier()
    {
        using var f = CrescentCEFixture(CrescentCursedCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4C48, f.Center) with
        {
            Rotation = 0,
            Statuses = [new ReplayStatus(1125, 0, 30, START.AddSeconds(100)) { SlotIndex = 59 }],
        });
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 8, TargetId = 30 });
        f.Frame(0);
        var parry = (DirectionalParry)f.Source!.Components.Single(c => c.GetType().Name == "MagicBarrierDirectionalParry");
        void Compare()
        {
            Check(parry.ActorStates.OrderBy(p => p.Key).SequenceEqual(f.Native.CrescentBarrier.States.OrderBy(p => p.Key)),
                "Barrier exact active side states");
            var ai = new AIHints();
            foreach (var id in new ulong[] { 1, 30 })
            {
                var actor = f.Session.World.Actors.Find(id);
                if (actor == null) continue;
                var enemy = new AIHints.Enemy(actor, 0, false);
                ai.PotentialTargets.Add(enemy);
                ai.Enemies[actor.CharacterSpawnIndex] = enemy;
            }
            foreach (var component in f.Source!.Components) component.AddAIHints(0, f.Viewer, default, ai);
            foreach (var target in ai.PotentialTargets)
                Check(target.Priority == (f.Native.CrescentCursedTargetPriority(f.NativeViewer,
                    f.Native.Actors[target.Actor.InstanceID].Actor) ?? 0), "Barrier target priority source parity");
            var goals = f.Native.NavigationForHost(f.NativeViewer).Where(z => z.Goal).ToArray();
            Check(ai.GoalZones.Count == goals.Length, "Barrier safe-side goal count");
            for (var i = 0; i < goals.Length; ++i)
                for (var x = f.Center.X - 19; x < f.Center.X + 19; x += .713f)
                    for (var z = f.Center.Z - 19; z < f.Center.Z + 19; z += .793f)
                        Check(ai.GoalZones[i](new(x, z)) == (goals[i].Shape.Resolve(goals[i].Origin, 0, null)!
                            .Contains(new(x, 0, z), 0) ? goals[i].GoalPriority : 0), "Barrier exact 20-weight radius4 goal");
        }
        void Effect(double at, ulong raw, uint sequence = 1, byte type = 1, ulong source = 100)
        {
            var effects = new ulong[8]; effects[0] = raw;
            f.Frame(at, packet: new MechanicEventActionEffect(source, type, 10, 0, 0, default, sequence, 0, 0,
                [new(999, []), new(30, effects)]),
                native: () => f.Region.CrescentCursedPlayerEffect(new NativeActionEffectEvent
                {
                    SourceId = source, ActionType = type, ActionId = 10, GlobalSequence = sequence,
                    Targets = [999, 30], RawEffects = [new ulong[8], effects],
                }));
            Compare();
        }
        Compare();
        Effect(0, 3UL | 100UL << 48); // same-clock evidence is ignored
        Effect(.1, 3UL | 0x80UL << 40 | 100UL << 48, 2); // AtSource damage
        Effect(.2, 3UL | 0x10UL << 40 | 100UL << 48, 3); // damage immunity flag
        Effect(.3, 3, 4); // zero damage
        Effect(.4, 7, 5); // front immune
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 8 }); f.Frame(.5);
        Effect(.6, 75, 5); // duplicate source/sequence from another side ignored
        Effect(.7, 75, 6); // left immune
        f.Change(100, a => a with { Position = f.Center - Vector3.UnitZ * 8 }); f.Frame(.8);
        Effect(.9, 7, 7); // three immune sides -> right safe
        Check(f.Native.CrescentBarrier.States[30] == 7, "Three immune faces infer remaining right");
        f.Change(30, a => a with { Statuses = [] }); f.Frame(1); Compare();
        f.Change(30, a => a with { Statuses = [new(1125, 0, 30, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(1.1); Compare();
        f.Change(100, a => a with { Position = f.Center }); f.Frame(1.2);
        Effect(1.3, 5UL | 0x40UL << 40 | 1UL << 32, 8); // center has no side
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 8 }); f.Frame(1.4);
        Effect(1.5, 5UL | 0x40UL << 40 | 1UL << 32, 9); // extended positive value
        Check(f.Native.CrescentBarrier.States[30] == 14, "Positive blocked extended damage conclusively opens front");
        f.Change(30, a => a with { Dead = true }); f.Frame(1.6); Compare();
        var time = 2d;
        foreach (var (kind, subKind) in new (byte, byte)[] { (2, 2), (2, 3), (2, 9) })
        {
            f.Change(30, a => a with { Dead = false, Statuses = [] }); f.Frame(time);
            f.Actors.RemoveAll(a => a.Id == 40);
            f.Actors.Add(Cll1Fixture.Actor(40, 0, f.Center - Vector3.UnitX * 8) with { Kind = kind, SubKind = subKind });
            f.Change(30, a => a with { Statuses = [new(1125, 0, 30, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Frame(time += .1d);
            Effect(time += .1d, 6UL | 1UL << 48, 1, source: 40);
            Check(f.Native.CrescentBarrier.States[30] == 7, "Pet Chocobo and Buddy each infer right safe side");
            time += .1d;
        }
        f.Change(30, a => a with { Statuses = [] }); f.Frame(time);
        f.Change(30, a => a with { Statuses = [new(1125, 0, 30, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(time += .1d);
        Effect(time += .1d, 3UL | 1UL << 48, 100, type: 2); // not a Spell
        Effect(time += .1d, 3UL | 1UL << 48, 101, source: 20); // NPC cannot teach
        f.Native.CrescentCursedPlayerEffect(new NativeActionEffectEvent
            { SourceId = 100, Targets = [30], RawEffects = [new ulong[8]] });
        f.Native.CrescentCursedPlayerEffect(new NativeActionEffectEvent
            { SourceId = 100, ActionType = 1, Targets = [30] });
        Check(f.Native.CrescentBarrier.States[30] == 15, "Missing old evidence never invents safe side");
        f.Change(30, a => a with { Statuses = [new(680, 12, 30, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(time += .1d); Compare();
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(time += .1d); Compare();
    }
}
