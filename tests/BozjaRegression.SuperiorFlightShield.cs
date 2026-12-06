using System.Reflection;
using BossMod;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunSuperiorFlightShield(Action<string, Action> run)
    {
        run("SuperiorFlight Shield source original assignment slots tether status fallback missing beta and loss", SuperiorFlightAssignments);
        run("SuperiorFlight Shield source target hints all potential Invincible preserves assigned Pointless", SuperiorFlightShieldTargets);
        run("SuperiorFlight Shield source cold high slot retires only failed module no later components", SuperiorFlightColdFailure);
        run("SuperiorFlight Shield source hot snapshot tether gain install once loss retries old slot", SuperiorFlightSnapshotFailure);
        run("SuperiorFlight Shield source queued failure preserves batch prefix and blocks later Effect", SuperiorFlightQueuedFailure);
        run("SuperiorFlight Shield source nonempty replacement failed Lose tracks new input old physical identity", SuperiorFlightReplacementFailure);
        run("SuperiorFlight Shield source hot created actor tether precedes status gain normal and high slots", SuperiorFlightCreatedOrder);
    }

    private static (BossModule Module, BossComponent Shield) SuperiorFlightShieldSource(CastrumFixture f)
    {
        var assembly = typeof(BossModule).Assembly;
        var type = assembly.GetType("BossMod.Shadowbringers.Alliance.A22SuperiorFlightUnits.A22SuperiorFlightUnits", true)!;
        var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Session.World.Actors.Find(30)!])!;
        var shield = (BossComponent)Activator.CreateInstance(assembly.GetType(type.Namespace + ".ShieldProtocol", true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;
        return (module, shield);
    }

    private static CastrumFixture SuperiorFlightShieldFixture()
    {
        var f = AegisOracleFixture();
        foreach (var (id, oid) in new[] { (30UL, 0x2E10u), (31UL, 0x2E11u), (32UL, 0x2E12u), (33UL, 0x233Cu) })
            f.Actors.Add(Cll1Fixture.Actor(id, oid, f.Center));
        f.Frame(0, compare: false);
        return f;
    }

    private static void SuperiorFlightAssignments()
    {
        using var f = SuperiorFlightShieldFixture();
        var (module, source) = SuperiorFlightShieldSource(f);
        using (module)
        {
            var native = new SuperiorFlightShield();
            var primary = f.Native.Actors[30]; var beta = f.Native.Actors[31]; var chi = f.Native.Actors[32];
            Actor?[] Assignments() => (Actor?[])source.GetType().GetField("AssignedBoss")!.GetValue(source)!;
            void Compare()
            {
                var expected = Assignments();
                for (var slot = 0; slot < 24; ++slot)
                    Check(expected[slot]?.InstanceID == native.AssignedBoss[slot]?.Actor.Id, "SuperiorFlight Shield all24 slot identity");
            }
            void Status(uint id, bool gained, BozjaActor? cachedBeta, BozjaActor? cachedChi)
            {
                var status = new ActorStatus(id, 0, START.AddSeconds(1), 0);
                if (gained) source.OnStatusGain(f.Viewer, ref status); else source.OnStatusLose(f.Viewer, ref status);
                native.Status(0, id, gained, primary, cachedBeta, cachedChi);
                Compare();
            }
            source.OnTethered(f.Viewer, new ActorTetherInfo(7, 30));
            native.Tether(0, 7, primary); Compare();
            Status(2289, true, null, null);
            Check(ReferenceEquals(native.AssignedBoss[0], primary), "SuperiorFlight missing cold Beta leaves prior tether assignment");
            module.GetType().GetMethod("UpdateModule", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(module, null);
            Compare(); // Caching a boss does not replay a prior status.
            Status(2289, true, beta, chi);
            source.OnUntethered(f.Viewer, new ActorTetherInfo(7, 31));
            Compare();
            Check(ReferenceEquals(native.AssignedBoss[0], beta), "SuperiorFlight untether does not clear slot");
            Status(2288, false, beta, chi);
            Check(native.AssignedBoss[0] == null, "SuperiorFlight unrelated protocol loss clears current slot");
            source.OnTethered(f.Viewer, new ActorTetherInfo(7, 999));
            native.Tether(0, 7, null); Compare();
            Status(2290, true, beta, chi);
            f.Party[0] = new(0, "", 101); f.Party[1] = new(1, "", 100); f.Frame(1, compare: false);
            Compare();
            Check(ReferenceEquals(native.AssignedBoss[0], chi) && native.AssignedBoss[1] == null, "SuperiorFlight roster swap retains slot assignments");
            f.Actors.RemoveAll(a => a.Id == 32); f.Frame(2, compare: false);
            f.Actors.Add(Cll1Fixture.Actor(32, 0x2E12, f.Center)); f.Frame(3, compare: false);
            module.GetType().GetMethod("UpdateModule", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(module, null);
            Check(ReferenceEquals(module.GetType().GetField("BossChi")!.GetValue(module), Assignments()[0])
                && chi.Destroyed && !ReferenceEquals(chi, f.Native.Actors[32]), "SuperiorFlight cached destroyed boss reference is not replaced");
            Compare();
            native.Clear(); Check(native.AssignedBoss.All(a => a == null), "SuperiorFlight new component lifecycle clears24 assignments");
        }
    }

    private static void SuperiorFlightShieldTargets()
    {
        using var f = SuperiorFlightShieldFixture();
        var (module, source) = SuperiorFlightShieldSource(f);
        using (module)
        {
            var native = new SuperiorFlightShield();
            source.OnTethered(f.Viewer, new ActorTetherInfo(7, 30));
            native.Tether(0, 7, f.Native.Actors[30]);
            foreach (var id in new[] { 30UL, 31UL, 32UL, 33UL })
            {
                f.Change(100, a => a with { TargetId = id }); f.Frame(0, compare: false);
                var hints = new BossComponent.TextHints();
                source.AddHints(0, f.Viewer, hints);
                Check((hints.Count != 0) == native.WrongBoss(0, f.Native.Actors[id]), "SuperiorFlight boss-only wrong-target text");
            }
            var ai = new AIHints();
            foreach (var id in new[] { 30UL, 31UL, 32UL, 33UL })
                ai.PotentialTargets.Add(new(f.Session.World.Actors.Find(id)!, 0, false));
            ai.PotentialTargets[0].Priority = 5;
            ai.PotentialTargets[2].Priority = AIHints.Enemy.PriorityPointless;
            source.AddAIHints(0, f.Viewer, default, ai);
            Check(ai.PotentialTargets[0].Priority == 5 && native.Priority(0, f.Native.Actors[30]) == null,
                "SuperiorFlight assigned target preserves incoming priority");
            Check(ai.PotentialTargets[1].Priority == -2 && ai.PotentialTargets[2].Priority == -1
                && ai.PotentialTargets[3].Priority == -2 && native.Priority(0, f.Native.Actors[33]) == -2,
                "SuperiorFlight all unassigned potential targets Invincible with Pointless setter protection");
            Check(!native.Tether(24, 7, f.Native.Actors[30]) && !native.Status(63, 2288, true, f.Native.Actors[30], null, null),
                "SuperiorFlight fixed24 boundary rejects unsupported source array indices without claiming Party64");
        }
    }

    private static void SuperiorHighMember(CastrumFixture f)
    {
        f.Party.RemoveAll(p => p.EntityId == 101);
        f.Party.Add(new(24, "", 101));
    }

    private static void SuperiorFlightColdFailure()
    {
        foreach (var tether in new[] { true, false })
        {
            using var f = SuperiorFixture(false);
            SuperiorHighMember(f);
            f.Change(101, a => tether
                ? a with { Tethers = [new ReplayTether(7, 1)] }
                : a with { Statuses = [new ReplayStatus(2288, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
            f.Change(20, a => a with { Cast = f.Spell(20393) });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            Check(f.Source == null && !f.Native.Active && f.Native.Primary == null
                && f.Native.SuperiorLoadError != null && f.Native.SequenceError == null
                && f.Native.SuperiorAoes.Turns.Count == 0 && f.Native.SuperiorBeta == null,
                "SuperiorFlight failed first Shield unloads before all fourteen later activations");
            f.Frame(2);
            Check(f.Source == null && f.Native.Primary == null, "SuperiorFlight retired original actor never requeues");
            var independent = f.Region.Encounters.Single(e => e.IsAegis);
            f.Actors.Add(Cll1Fixture.Actor(50, AegisCatalog.Definition.PrimaryOid, f.Center) with { InCombat = true });
            f.Frame(3, compare: false);
            Check(independent.Active && f.Native.SequenceError == null, "SuperiorFlight cold unload leaves independent Aegis updating");
        }
        using var missing = SuperiorFixture(false);
        SuperiorHighMember(missing);
        missing.Change(101, a => a with { Statuses = [new ReplayStatus(2289, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
        missing.Frame(0); missing.Change(1, a => a with { InCombat = true }); missing.Frame(1);
        Check(missing.Native.Active && missing.Native.SuperiorLoadError == null && missing.Native.SuperiorBeta != null,
            "SuperiorFlight cold missing cached Beta skips array access before later cache update");
    }

    private static void SuperiorFlightSnapshotFailure()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        SuperiorHighMember(f); f.Frame(.1);
        f.Change(101, a => a with { Tethers = [new ReplayTether(7, 1)] });
        f.Frame(1, shieldFailure: true);
        Check(f.Session.World.Actors.Find(101)!.Tether.Target == 1 && f.Native.Actors[101].ObservedTether.Target == 1,
            "SuperiorFlight failing snapshot tether already installed both physical tethers");
        f.Frame(2);
        Check(f.Native.Active && f.Native.SequenceError == null, "SuperiorFlight unchanged tether does not callback again");
        f.Change(101, a => a with { Statuses = [new ReplayStatus(2288, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
        f.Frame(3, shieldFailure: true);
        Check(f.Session.World.Actors.Find(101)!.Statuses[59].ID == 2288 && f.Native.Actors[101].Statuses[59]?.Id == 2288,
            "SuperiorFlight failing Gain installed new real status slot");
        f.Frame(4);
        Check(f.Native.SequenceError == null, "SuperiorFlight unchanged status Gain not replayed");
        f.Change(101, a => a with { Statuses = [] });
        f.Frame(5, shieldFailure: true); f.Frame(6, shieldFailure: true);
        Check(f.Session.World.Actors.Find(101)!.Statuses[59].ID == 2288 && f.Native.Actors[101].Statuses[59]?.Id == 2288,
            "SuperiorFlight failing Lose retains old slot and deletion retries next frame");
        SuperiorHighMember(f);
        f.Party.RemoveAll(p => p.EntityId == 101); f.Party.Add(new(1, "", 101));
        // Source and MP callbacks use the previous committed Party. Finish the
        // failed physical operation directly after restoring that input.
        f.Session.Execute(new PartyState.OpModify(24, PartyState.EmptySlot));
        f.Native.CompleteSynchronize(f.Party.ToArray(), 100);
        f.Frame(7);
        Check(f.Native.SequenceError == null && f.Native.Actors[101].Statuses[59] == null
            && f.Session.World.Actors.Find(101)!.Statuses[59].ID == 0, "SuperiorFlight restored valid input unlocks failed Lose");
    }

    private static void SuperiorFlightQueuedFailure()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        SuperiorHighMember(f); f.Frame(.1);
        f.Change(20, a => a with { Cast = f.Spell(20393, 1) }); f.Frame(1);
        var batch = new MechanicFeedEvent[]
        {
            new MechanicEventActionEffect(20, 1, 20414, 0, 0, default, 0, 0, 0, []),
            new MechanicEventTether(101, 7, 1),
            new MechanicEventActionEffect(20, 1, 20589, 0, 0, default, 0, 0, 0, []),
        };
        void Pending()
        {
            f.Region.Effect(20, 20414);
            f.Region.Tether(101, 7, 1);
            f.Region.Effect(20, 20589);
        }
        f.Frame(2, packets: batch, native: Pending, shieldFailure: true);
        f.Frame(3, native: Pending, shieldFailure: true);
        var command = f.Source!.Components.Single(c => c.GetType().Name == "ManeuverMissileCommand");
        Check(((BossMod.Components.CastCounter)command).NumCasts == 2 && f.Native.SuperiorRaidwideCasts == 2
            && f.Native.SuperiorAoes.Turns.Count == 1 && f.Native.Active,
            "SuperiorFlight hot failed queued batch retains successful prefix and blocks later Sharp Effect");
        f.Party.RemoveAll(p => p.EntityId == 101); f.Party.Add(new(1, "", 101));
        f.Frame(4, native: Pending);
        Check(f.Native.SequenceError == null && f.Native.SuperiorRaidwideCasts == 3 && f.Native.SuperiorAoes.Turns.Count == 0,
            "SuperiorFlight valid committed Party replays whole pending batch then clears it");
    }

    private static void SuperiorFlightReplacementFailure()
    {
        using var f = SuperiorFixture(); f.Frame(0);
        f.Change(101, a => a with { Statuses = [new ReplayStatus(2288, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
        f.Frame(1); SuperiorHighMember(f); f.Frame(2);
        f.Change(101, a => a with { Statuses = [new ReplayStatus(999, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
        f.Frame(3, shieldFailure: true);
        f.Frame(4);
        Check(f.Native.SequenceError == null && f.Native.Actors[101].Statuses[59]?.Id == 2288
            && f.Session.World.Actors.Find(101)!.Statuses[59].ID == 2288
            && f.Native.Actors[101].SuperiorTrackedStatuses![59]?.Id == 999,
            "SuperiorFlight source new tracked replacement suppresses retry while old physical protocol remains");
        f.Change(101, a => a with { Statuses = [new ReplayStatus(999, 1, 1, START.AddSeconds(30)) { SlotIndex = 59 }] });
        f.Frame(5, shieldFailure: true); f.Frame(6);
        Check(f.Native.Actors[101].SuperiorTrackedStatuses![59]?.Param == 1 && f.Native.SequenceError == null,
            "SuperiorFlight changed replacement Param retries physical old Lose once then suppresses same snapshot");
        f.Change(101, a => a with { Statuses = [] });
        f.Frame(7, shieldFailure: true); f.Frame(8, shieldFailure: true);
    }

    private static void SuperiorFlightCreatedOrder()
    {
        foreach (var high in new[] { false, true })
        {
            using var f = SuperiorFixture(); f.Frame(0);
            f.Party.Add(new(high ? 24 : 8, "", 108)); f.Frame(1);
            f.Actors.Add(Cll1Fixture.Actor(108, 0, f.Center) with
            {
                Kind = 1, SubKind = 4, Tethers = [new ReplayTether(7, 1)],
                Statuses = [new ReplayStatus(2289, 0, 1, START.AddSeconds(30)) { SlotIndex = 59 }],
            });
            f.Frame(2, compare: !high, shieldFailure: high);
            if (high)
            {
                Check(f.Native.Actors[108].Statuses[59] == null && f.Session.World.Actors.Find(108)!.Statuses[59].ID == 0
                    && f.Native.Actors[108].ObservedTether.Target == 1, "SuperiorFlight created high Tether fails before any new status installation");
                f.Frame(3, shieldFailure: true);
                Check(f.Native.Actors[108].Statuses[59]?.Id == 2289 && f.Session.World.Actors.Find(108)!.Statuses[59].ID == 2289,
                    "SuperiorFlight created failed tether next snapshot reaches and installs failed Gain");
                f.Frame(4);
                Check(f.Native.SequenceError == null, "SuperiorFlight created failed tether and Gain both suppress unchanged third snapshot");
            }
            else
            {
                var assignments = (Actor?[])f.Source!.Components.Single(c => c.GetType().Name == "ShieldProtocol")
                    .GetType().GetField("AssignedBoss")!.GetValue(f.Source.Components.Single(c => c.GetType().Name == "ShieldProtocol"))!;
                Check(ReferenceEquals(f.Native.SuperiorShield.AssignedBoss[8], f.Native.SuperiorBeta)
                    && assignments[8]?.OID == 0x2E11, "SuperiorFlight created valid actor status Beta overwrites earlier tether Alpha");
            }
        }
    }
}
