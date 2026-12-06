using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunCompound(Action<string, Action> run)
    {
        run("Compound source full twenty three components phase late cache and exact completion", CompoundLifecycle);
        foreach (var rule in CompoundCatalog.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Spread or BozjaRuleKind.CircleBait
            && r.Component != "FourPartsResolveCircle"))
            run("Compound source full standard cold raw Finish " + rule.Component, () => CompoundStandard(rule));
        run("Compound source full phase radial knockback overwrite effect immunity and bool SDF", CompoundPhaseKnockbackTest);
        run("Compound source full live transfer post Tether actor movement and late R011 promotion", CompoundLiveTransfer);
        run("Compound source full tower live Created cached original AI versus moved display", CompoundLiveTower);
        run("Compound source full Disdain nonreset counter three clocks original target death", CompoundDisdainTest);
        run("Compound source full two icons ignore targetID independent FIFO original source", CompoundIcons);
        run("Compound source full cold phase current tether and cast no icon history", CompoundColdPhase);
        run("Compound source full Disdain nontarget exact fixed direction SDF and all three Effects", CompoundNonTarget);
        run("Compound source full twenty four stack capacity high slots live deaths and replacement", CompoundPartyStack);
        run("Compound source full multiple towers ordered old navigation centers live Party64", CompoundPartyTowers);
        run("Compound source full projected geometry points zero origin ULP and segment crossings", CompoundGeometry);
        run("Compound source full original P2 generation retained after destruction and replacement", CompoundBossGeneration);
        run("Compound source full empty BossP2 enemy cache Created order survives dictionary slot reuse", CompoundBossCacheOrder);
        run("Compound source full Puppet cache initializes only after matched target and boss miss", CompoundPuppetCacheOrder);
        run("Compound source full Created Player Pet Buddy Chocobo filtering preserves tether delivery", CompoundCreatedTypes);
    }

    private static CastrumFixture CompoundFixture(bool phaseOne = false, bool combat = true)
    {
        var f = new CastrumFixture(combat: combat, alliance: CompoundCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x2EC6, f.Center) with { Targetable = phaseOne });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x2EC7, f.Center + new Vector3(12, 0, -12)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x233C, f.Center + new Vector3(20, 0, -20)));
        f.Frame(0);
        if (phaseOne) f.Frame(.001);
        return f;
    }

    private static void CompoundRawCompare(CastrumFixture f)
    {
        var source = f.Source!;
        Check(source.StateMachine.ActivePhaseIndex == f.Native.AlliancePhase, "Compound exact active phase");
        var boss = (Actor?)source.GetType().GetField("BossP2")!.GetValue(source);
        Check(boss?.InstanceID == f.Native.CompoundBoss?.Actor.Id && boss?.IsDestroyed == f.Native.CompoundBoss?.Destroyed,
            "Compound original BossP2 cached reference lifetime");
        foreach (var kb in source.Components.OfType<GenericKnockback>())
        {
            var rule = f.Native.ActiveRules.Single(r => r.Component == kb.GetType().Name);
            var expected = kb.ActiveKnockbacks(0, f.Viewer).ToArray();
            var native = rule.Component == "MechanicalLacerationPhaseChange"
                ? f.Native.CompoundPhaseKnockback is { } phase ? new[] { phase } : []
                : f.Native.CompoundDisdain.Knockbacks(f.NativeViewer, f.Native.CompoundBoss);
            Check(expected.Length == native.Length, "Compound active knockback count " + rule.Component);
            for (var i = 0; i < expected.Length; ++i)
                Check(expected[i].Origin.ToVec3() == native[i].Origin && expected[i].Distance == native[i].Distance
                    && expected[i].Activation == native[i].Activation && expected[i].IgnoreImmunes
                    && (native[i].Direction == null || expected[i].Direction.Rad == native[i].Direction),
                    "Compound raw knockback origin clock distance direction ignoreImmunes " + i);
            var movements = kb.CalculateMovements(0, f.Viewer);
            var actual = f.Native.CompoundMovements(f.NativeViewer, rule).ToArray();
            Check(movements.Count == actual.Length, "Compound movement count");
            for (var i = 0; i < actual.Length; ++i)
                Check(movements[i].from.ToVec3() == actual[i].From && movements[i].to.ToVec3() == actual[i].To,
                    "Compound exact sequential endpoints " + i);
            if (rule.Component == "ThreePartsDisdainKnockback")
                Check(kb.NumCasts == f.Native.CompoundDisdain.NumCasts, "Compound poison cast counter");
        }
        foreach (var tower in source.Components.OfType<GenericTowers>())
        {
            var expected = tower.ActiveTowers(0, f.Viewer);
            Check(expected.Length == f.Native.Towers.Length, "Compound raw tower count");
            for (var i = 0; i < expected.Length; ++i)
                Check(expected[i].Position.ToVec3() == f.Native.Towers[i].Origin && expected[i].Activation == f.Native.Towers[i].Activation,
                    "Compound raw tower moved coordinates clock");
        }
    }

    private static void CompoundLifecycle()
    {
        using var f = CompoundFixture();
        Check(f.Source!.Components.Count() == 7 && f.Native.ActiveRules.Count() == 7, "Compound P0 seven components");
        f.Change(1, a => a with { Hp = 0, Dead = true }); f.Frame(.1);
        Check(f.Native.Active && f.Native.AlliancePhase == 0, "Compound primary HP0 dead does not finish P0");
        f.Change(30, a => a with { Targetable = true }); f.Frame(.2);
        Check(f.Source.Components.Count() == 16 && f.Native.ActiveRules.Count() == 16 && f.Native.Casts.Count == 0, "Compound transition sixteen components cleared P0");
        f.Change(30, a => a with { Dead = true, Hp = 0 }); f.Frame(.3);
        Check(f.Native.Active, "Compound P2 dead alone does not complete");
        f.Actors.RemoveAll(a => a.Id == 1); f.Frame(.4);
        Check(!f.Native.Active && f.Native.Completed, "Compound primary destruction AND cached P2 dead completes");
    }

    private static void CompoundStandard(BozjaRule rule)
    {
        var phaseOne = Array.IndexOf(CompoundCatalog.Definition.Rules.ToArray(), rule) >= 7;
        using var f = CompoundFixture(phaseOne);
        var at = .1;
        f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], at, .01f, f.Center + new Vector3(1.137f, 0, .271f)) }); f.Frame(at);
        f.Frame(.17);
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(!f.Native.Casts.Any(c => c.Rule == rule), "Compound actual watched Finish removes");
    }

    private static void CompoundPhaseKnockbackTest()
    {
        using var f = CompoundFixture();
        f.Frame(20);
        Check(f.Native.CompoundPhaseKnockback != null, "Compound KB no predicted clock expiry");
        f.Effect(20.1, 21461);
        Check(f.Native.CompoundPhaseKnockback == null, "Compound phase real Effect clear");
        f.Actors.Add(Cll1Fixture.Actor(33, 0x2EC6, f.Center));
        f.Frame(21);
        Check(f.Native.CompoundPhaseKnockback!.Value.Activation == START.AddSeconds(21).AddSeconds(3.8d), "Compound Created overwrites phase KB");
    }

    private static void CompoundLiveTransfer()
    {
        using var f = CompoundFixture(true);
        f.Change(20, a => a with { Cast = f.Spell(20888, .1, 10), Position = f.Center + new Vector3(20.9f, 0, -20.9f) }); f.Frame(.1);
        f.Frame(.2, packet: new MechanicEventTether(31, 116, 32), native: () => f.Region.Tether(31, 116, 32));
        Check(f.Native.CompoundTransfers.Blades.Count == 1, "Compound actual tether moves blade");
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.CompoundTransfers.Blades.Count == 0, "Compound real caster Finish clears blades");
        f.Change(20, a => a with { Cast = f.Spell(20901, .4, 10, f.Center + new Vector3(20, 0, -20)) }); f.Frame(.4);
        Check(f.Native.CompoundTransfers.MovedLasers == 1, "Compound original independent tether survived blade consumption");
        f.Change(20, a => a with { Cast = null }); f.Frame(.5);
        Check(f.Native.CompoundTransfers.Lasers.Count == 1, "Compound visual Finish retains laser");
        f.Change(20, a => a with { Cast = f.Spell(21531, .6) }); f.Frame(.6);
        f.Change(20, a => a with { Cast = null }); f.Frame(.7);
        Check(f.Native.CompoundTransfers.Lasers.Count == 0, "Compound helper laser Finish clears group");
    }

    private static void CompoundLiveTower()
    {
        using var f = CompoundFixture(true);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB06D, f.Center + new Vector3(20.137f, 0, -20.271f))); f.Frame(.1);
        f.Frame(.2, packet: new MechanicEventTether(31, 116, 32), native: () => f.Region.Tether(31, 116, 32));
        Check(f.Native.Towers.Single().Origin == f.Native.Actors[31].Actor.Position, "Compound tower drawing moved source");
        var nav = f.Native.NavigationForHost(f.NativeViewer).Single();
        Check(nav.Join!.Single() == f.Native.CompoundTransfers.Towers[0].InitialOrigin, "Compound tower old cached navigation center");
        f.Effect(.3, 20903);
        Check(f.Native.Towers.Length == 0, "Compound explosion clears towers");
    }

    private static void CompoundDisdainTest()
    {
        using var f = CompoundFixture(true);
        f.Effect(.1, 20892);
        f.Change(20, a => a with { Cast = f.Spell(20891, .2, 6) }); f.Frame(.2);
        Check(f.Native.CompoundDisdain.NumCasts == 1, "Compound prior no-target Effect poisons Start");
        f.Change(20, a => a with { Cast = null }); f.Frame(.3);
        Check(f.Native.Casts.Any(c => c.Rule.Component == "ThreePartsDisdainStack"), "Compound Finish retains stack");
        f.Effect(.4, 20891);
        f.Change(20, a => a with { Cast = f.Spell(20891, .5, 7, target: 101) }); f.Frame(.5);
        Check(f.Native.CompoundDisdain.NumCasts == 2, "Compound repeated Start keeps NumCasts");
        f.Effect(.6, 20893);
        Check(f.Native.CompoundDisdain.Target == null && f.Native.CompoundDisdain.NumCasts == 0, "Compound third Effect clears target and counter");
        f.Change(20, a => a with { Cast = null }); f.Frame(.7);
        f.Change(20, a => a with { Cast = f.Spell(20891, .8, 6) }); f.Frame(.8);
        f.Change(100, a => a with { Dead = true }); f.Frame(.9);
        Check(f.Native.CompoundDisdain.Target == null && !f.Native.Casts.Any(c => c.Rule.Component == "ThreePartsDisdainStack"), "Compound raw first dead stack and KB target cleared");
    }

    private static void CompoundIcons()
    {
        using var f = CompoundFixture(true);
        foreach (var (at, icon) in new[] { (.1, 79u), (.2, 80u), (.3, 81u), (.4, 82u) })
            f.Frame(at, packet: new MechanicEventIcon(icon, 101, 100), native: () => f.Region.Icon(100, icon, 101));
        Check(f.Native.Casts.Where(c => c.Rule.Component == "FourPartsResolveCircle").All(c => c.Target!.Actor.Id == 100
            && ReferenceEquals(c.Source, f.Native.CompoundBoss)), "Compound circle event actor target ignores TargetID source cached P2");
        f.Effect(.5, 20896);
        Check(f.Native.SeekerBaits.Count == 1 && f.Native.Casts.Count(c => c.Rule.Component == "FourPartsResolveCircle") == 2, "Compound rect FIFO independent circle");
        f.Change(100, a => a with { Dead = true }); f.Frame(.6);
        Check(f.Native.SeekerBaits.Count == 0 && !f.Native.Casts.Any(c => c.Rule.Component == "FourPartsResolveCircle"), "Compound both icon target Dead removals");
    }

    private static void CompoundColdPhase()
    {
        using var f = CompoundFixture();
        f.Change(31, a => a with { Tethers = [new(116, 32)] });
        f.Change(20, a => a with { Cast = f.Spell(20901, .1, 10, f.Center + new Vector3(20, 0, -20)) });
        f.Change(30, a => a with { Targetable = true }); f.Frame(.1);
        Check(f.Native.CompoundTransfers.MovedLasers == 1 && f.Native.CompoundTransfers.BladeTethers.Count == 1
            && f.Native.CompoundTransfers.TowerTethers.Count == 1, "Compound cold current tether per component only once");
        Check(!f.Native.SeekerBaits.Any(), "Compound no invented icon history at phase cold activation");
    }

    private static void CompoundNonTarget()
    {
        using var f = CompoundFixture(true);
        f.Change(101, a => a with { Position = f.NativeViewer.Actor.Position + Vector3.UnitZ * 2.137f });
        f.Change(20, a => a with { Cast = f.Spell(20891, .1, 6, target: 101) }); f.Frame(.1);
        var rule = f.Native.ActiveRules.Single(r => r.Component == "ThreePartsDisdainKnockback");
        Check(f.Native.CompoundMovements(f.NativeViewer, rule).Count() == 3, "Compound nearby nontarget receives three knockbacks");
        f.Change(30, a => a with { Position = f.Center + new Vector3(-2.137f, 0, .271f) }); f.Frame(.2);
        f.Effect(.3, 20891);
        Check(f.Native.CompoundMovements(f.NativeViewer, rule).Count() == 2, "Compound two remaining after first real Effect");
        f.Effect(.4, 20892);
        Check(f.Native.CompoundMovements(f.NativeViewer, rule).Single().Knockback.Distance == 12, "Compound final twelve after second real Effect");
        f.Effect(.5, 20893);
        Check(!f.Native.CompoundMovements(f.NativeViewer, rule).Any(), "Compound third real Effect removes knockback");
    }

    private static void CompoundPartyStack()
    {
        using var f = CompoundFixture(true);
        foreach (var slot in Enumerable.Range(8, 16).Concat([24, 63]))
        {
            var id = (ulong)(100 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.NativeViewer.Actor.Position) with { Kind = 1, SubKind = 4 });
            f.Party.Add(new(slot, "", id));
        }
        foreach (var id in Enumerable.Range(100, 8))
            f.Change((ulong)id, a => a with { Position = f.NativeViewer.Actor.Position });
        f.Change(20, a => a with { Cast = f.Spell(20891, .1, 6) }); f.Frame(.1);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && h.Risky), "Compound twenty six exceeds max24");
        f.Change(124, a => a with { Dead = true }); f.Change(163, a => a with { Dead = true }); f.Frame(.2);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && !h.Risky), "Compound exactly24 satisfied");
        f.Party.RemoveAll(p => p.Slot == 23); f.Frame(.3);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && h.Risky), "Compound current leave under24");
        f.Change(123, a => a with { Oid = 0x1234 }); f.Party.Add(new(23, "", 123)); f.Frame(.4);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stack!" && !h.Risky), "Compound same slot NPC member counted");
    }

    private static void CompoundPartyTowers()
    {
        using var f = CompoundFixture(true);
        var first = f.Center + new Vector3(-15.137f, 0, -15.271f);
        var second = f.Center + new Vector3(15.137f, 0, 15.271f);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB06D, first));
        f.Actors.Add(Cll1Fixture.Actor(41, 0x1EB06D, second));
        f.Actors.Add(Cll1Fixture.Actor(163, 0x1234, new((int)first.X, 0, (int)first.Z)));
        f.Party.Add(new(63, "", 163));
        f.Frame(.1);
        Check(f.Native.NumInside(f.Native.Towers[0]) == 1 && f.Native.NumInside(f.Native.Towers[1]) == 0, "Compound tower current slot63 NPC counts");
        f.Change(163, a => a with { Dead = true }); f.Frame(.2);
        Check(f.Native.NumInside(f.Native.Towers[0]) == 0, "Compound tower excludes current dead member");
        f.Change(163, a => a with { Dead = false, Oid = 0 }); f.Frame(.3);
        f.Party.RemoveAll(p => p.Slot == 63); f.Frame(.4);
        Check(f.Native.NumInside(f.Native.Towers[0]) == 0, "Compound tower excludes nonparty player after leave");
    }

    private static void CompoundBossGeneration()
    {
        using var f = CompoundFixture(true);
        f.Frame(.1, packet: new MechanicEventIcon(79, 101, 100), native: () => f.Region.Icon(100, 79, 101));
        var original = f.Native.CompoundBoss;
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x2EC6, f.Center + Vector3.UnitZ * 13)); f.Frame(.3);
        Check(ReferenceEquals(original, f.Native.CompoundBoss) && original!.Destroyed, "Compound BossP2 retains destroyed original");
        f.Frame(.4, packet: new MechanicEventIcon(80, 101, 100), native: () => f.Region.Icon(100, 80, 101));
        Check(ReferenceEquals(f.Native.SeekerBaits.Single().Source, original), "Compound new Icon keeps cached original source");
    }

    private static void CompoundGeometry()
    {
        var center = CompoundCatalog.Center;
        var random = new Random(2402);
        foreach (var origin in new[] { center, center + new Vector3(3.137f, 0, -7.271f), center + Vector3.UnitX * 29 })
            foreach (var distance in new[] { 10f, 28f, 20f, 12f })
            {
                var template = new CompoundKnockbackTemplate(center, origin, distance, 28);
                var source = new SDKnockbackInAABBSquareAwayFromOrigin(new(center.X, center.Z), new(origin.X, origin.Z), distance, 28);
                var geometry = template.Resolve(center, 0, null);
                var points = new List<Vector3> { center, origin };
                for (var i = 0; i < 256; ++i)
                    points.Add(center + new Vector3((float)random.NextDouble() * 60 - 30, 0, (float)random.NextDouble() * 60 - 30));
                foreach (var x in new[] { center.X - 28 + distance, center.X + 28 - distance })
                    foreach (var boundary in new[] { MathF.BitDecrement(x), x, MathF.BitIncrement(x) })
                        points.Add(new(boundary, 0, center.Z));
                foreach (var point in points)
                {
                    var expected = source.Distance(new(point.X, point.Z));
                    Check(expected == template.SourceDistance(point.X, point.Z), "Compound raw bool projection zero/ULP/random source");
                    Check((expected == 0) == geometry.Contains(point, 0), "Compound geometry preserves exact source point membership");
                }
                for (var i = 0; i < 128; ++i)
                {
                    var start = points[random.Next(points.Count)];
                    var end = points[random.Next(points.Count)];
                    var crosses = Enumerable.Range(0, 513).Any(j =>
                    {
                        var p = Vector3.Lerp(start, end, j / 512f);
                        return source.Distance(new(p.X, p.Z)) == 0;
                    });
                    Check(!crosses || geometry.IntersectsSegment(start, end, 0), "Compound projected segment never misses source forbidden sample");
                }
                Check(geometry.GetContours().Count > 0, "Compound contour publication exists");
            }
    }

    private static void CompoundBossCacheOrder()
    {
        using var f = new CastrumFixture(alliance: CompoundCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x233C, f.Center));
        f.Frame(0);
        Check(f.Native.CompoundBoss == null, "Compound initial empty P2 query");
        f.Actors.RemoveAll(a => a.Id is 31 or 32); f.Frame(.1);
        f.Actors.Add(Cll1Fixture.Actor(41, 0x2EC6, f.Center) with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(42, 0x2EC6, f.Center + Vector3.UnitX * 10));
        f.Frame(.2);
        Check(f.Native.CompoundBoss?.Actor.Id == 41, "Compound first Created P2 wins despite dictionary recycled slots");
        f.Frame(.3);
        Check(f.Native.AlliancePhase == 0, "Compound second targetable P2 does not replace cached first");
    }

    private static void CompoundPuppetCacheOrder()
    {
        using var f = CompoundFixture(true);
        var source = f.Center - Vector3.UnitX * 10;
        f.Change(31, a => a with { Position = source, Rotation = .1f });
        f.Actors.Add(Cll1Fixture.Actor(33, 0x2EC7, source) with { Rotation = 1.3f });
        f.Change(20, a => a with { Position = f.Center + new Vector3(20, 0, -20), Cast = f.Spell(20889, .1, 10) }); f.Frame(.1);
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(34, 0x2EC7, source) with { Rotation = 2.3f }); f.Frame(.3);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 20 });
        f.Frame(.4, packet: new MechanicEventTether(33, 116, 32), native: () => f.Region.Tether(33, 116, 32));
        Check(f.Native.CompoundTransfers.Blades.Single().Rotation == 2.3f,
            "Compound first actual lazy query selects dictionary-first newly created Puppet");
    }

    private static void CompoundCreatedTypes()
    {
        using var f = CompoundFixture();
        var originalClock = f.Native.CompoundPhaseKnockback!.Value.Activation;
        foreach (var (kind, subkind) in new[] { (1, 4), (2, 2), (2, 3), (2, 9) })
        {
            var id = (ulong)(40 + subkind);
            f.Actors.Add(Cll1Fixture.Actor(id, 0x2EC6, f.Center) with { Kind = (byte)kind, SubKind = (byte)subkind });
        }
        f.Frame(.1);
        Check(f.Native.CompoundPhaseKnockback!.Value.Activation == originalClock, "Compound excluded Created cannot overwrite phase KB");
        f.Change(30, a => a with { Targetable = true }); f.Frame(.2);
        foreach (var (kind, subkind) in new[] { (1, 4), (2, 2), (2, 3), (2, 9) })
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + subkind), 0x1EB06D, f.Center) with { Kind = (byte)kind, SubKind = (byte)subkind });
        f.Frame(.3);
        Check(f.Native.Towers.Length == 0, "Compound excluded cold and hot Created cannot create towers");
        f.Frame(.4, packet: new MechanicEventTether(42, 117, 999), native: () => f.Region.Tether(42, 117, 999));
        Check(f.Native.CompoundTransfers.Spirals.Count == 1, "Compound Pet tether remains accepted independently of Created filter");
    }
}
