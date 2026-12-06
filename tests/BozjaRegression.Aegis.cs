using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Mechanics.Quests;

internal static partial class BozjaRegression
{
    private static void RunAegis(Action<string, Action> run)
    {
        run("Aegis source manifest eleven lifecycle true arena hole client identity", AegisManifest);
        foreach (var rule in AegisCatalog.Definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.TimedCastHint))
            foreach (var action in rule.Actions)
                run($"Aegis source standard {rule.Component} {action} cold live clock ordinary Finish", () => AegisStandard(action));
        run("Aegis source integrated three cannon queues independent real Effect no Finish timeout", AegisIntegratedCannons);
        run("Aegis source Surface event actor repeats dead revive no history Lock clear all", AegisSurfaceSpread);
        run("Aegis source HighPowered event actor max eight nine colors dynamic join full avoid", AegisStackCapacity);
        run("Aegis source HighPowered empty Effect counter poisoning exact fallback and original targets", AegisStackCounter);
        run("Aegis source AntiPersonnel original primary targetID fallback FIFO dead update tankbuster", AegisBait);
        run("Aegis source marker source boundary clamp and lazy enemy list input priority", AegisMarkers);
        run("Aegis source LifesLastSong three visible prefix hidden Finish promotion", AegisHiddenPrefix);
        run("Aegis source multiple stack candidates exact one overlap danger raw and published complement", AegisMultipleStacks);
        run("Aegis source high slot masks original Actor generation destroyed retention fresh icons", AegisGenerations);
        run("Aegis source active module target priority legal candidates Pointless callback scope", AegisTargets);
    }

    private static CastrumFixture AegisFixture(bool combat = true) => new(combat, alliance: AegisCatalog.Definition);

    private static void AegisManifest()
    {
        using var f = AegisFixture(); f.Frame(0);
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(9642)?.Singular.ToString() == AegisCatalog.Definition.Name
            && Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(736)?.TerritoryType.RowId == 917, "Aegis real client identity");
        Check(f.Source!.Components.Count == 11, "Aegis eleven actual components");
        Check(!f.Native.Arena.Contains(f.Center, 0), "Aegis source hole preserved");
        for (var x = f.Center.X - 35; x < f.Center.X + 35; x += .373f)
            for (var z = f.Center.Z - 35; z < f.Center.Z + 35; z += .411f)
                Check(f.Source.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "Aegis resolved polygon union minus hole");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(1);
        Check(!f.Native.Active, "Aegis default HP0 phase completion");
    }

    private static void AegisStandard(uint action)
    {
        using var f = AegisFixture(false);
        f.Change(20, a => a with { Cast = f.Spell(action, total: 5.2f) }); f.Frame(0);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.7);
        f.Frame(100);
        f.Change(20, a => a with { Cast = null }); f.Frame(101);
        Check(!f.Native.Casts.Any(c => c.Rule.Actions.Contains(action)), "Aegis ordinary watched Finish");
    }

    private static void AegisIntegratedCannons()
    {
        using var f = AegisFixture(); f.Frame(0);
        var at = .5;
        foreach (var action in new[] { 20595u, 20603u, 20608u, 20595u })
        {
            f.Change(20, a => a with { Cast = f.Spell(action, at, total: 5.2f) }); f.Frame(at);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + .1);
            at += .2;
        }
        Check(f.Native.Visible(f.NativeViewer).Count() == 20, "Aegis all three queues concurrently nonempty including repeated Beam");
        f.Effect(2, 20597); f.Effect(3, 20606);
        Check(f.Native.AegisCannons.Collider.Count == 0 && f.Native.AegisCannons.Beam.Count == 10
            && f.Native.AegisCannons.Refraction.Count == 5, "Aegis Collider clear retains both other queues");
        f.Frame(1000);
        f.Effect(1001, 20596); f.Effect(1002, 20609);
        Check(!f.Native.Visible().Any(), "Aegis only matching real Effect empties own queues");
    }

    private static void AegisIcon(CastrumFixture f, double at, uint icon, ulong actor, ulong target = 0)
        => f.Frame(at, packet: new MechanicEventIcon(icon, target, actor),
            native: () => f.Region.Icon(actor, icon, target));

    private static void AegisSurfaceSpread()
    {
        using var f = AegisFixture(false);
        AegisIcon(f, 0, 23, 100, 101);
        f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
        Check(!f.Native.Casts.Any(), "Aegis no historical icon invented on cold activation");
        AegisIcon(f, 1, 23, 100, 101); AegisIcon(f, 1.1, 23, 100, 101);
        Check(f.Native.Casts.Count == 2 && f.Native.Casts.All(c => c.Target == f.NativeViewer), "Aegis Surface uses original event Actor and keeps repeats");
        f.Change(100, a => a with { Dead = true }); f.Frame(2);
        Check(f.Native.Casts.Count == 2 && !f.Native.Spreads(AegisCatalog.Definition.Rules[2]).Any(), "Aegis Surface dead hides without deleting");
        f.Change(100, a => a with { Dead = false }); f.Frame(3);
        f.Effect(4, 20625);
        Check(!f.Native.Casts.Any() && f.Native.AegisCannons.Surface.Count == 1, "Aegis Lock clears all spreads and appends frozen ground circle independently");
        for (var i = 0; i < 10; ++i) f.Effect(5 + i, 20626);
    }

    private static void AegisStackCapacity()
    {
        using var f = AegisFixture(); f.Frame(0);
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Position = f.Center + Vector3.UnitX * 15 });
        f.Frame(.1);
        AegisIcon(f, 1, 62, 100, 101);
        var stack = f.Native.Casts.Single();
        Check(f.Native.StackSafe(stack, f.Native.Actors[101]), "Aegis eight is satisfied");
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center + Vector3.UnitX * 15) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(63, "", 163)); f.Frame(2);
        Check(!f.Native.StackSafe(stack, f.Native.Actors[101]), "Aegis nine makes other viewer outline dangerous");
        f.Change(100, a => a with { Dead = true }); f.Frame(3);
        f.Change(100, a => a with { Dead = false }); f.Frame(4);
        f.Frame(5, packet: new MechanicEventActionEffect(20, 1, 20627, 999, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 20627, 999));
        Check(f.Native.AegisFinishedStacks == 1 && !f.Native.Casts.Any(), "Aegis wrong target Effect fallback pops first original stack");
    }

    private static void AegisStackCounter()
    {
        using var f = AegisFixture(); f.Frame(0);
        f.Effect(.1, 20627);
        AegisIcon(f, 1, 62, 100);
        f.Effect(2, 20627);
        Check(f.Native.AegisStackCounter == 2 && f.Native.Casts.Count == 1 && f.Native.AegisFinishedStacks == 0,
            "Aegis source empty-list increment prevents later equality and keeps stack");
    }

    private static void AegisBait()
    {
        using var f = AegisFixture(); f.Frame(0);
        AegisIcon(f, 1, 198, 100, 101);
        AegisIcon(f, 1.1, 198, 102, 999);
        Check(f.Native.Casts.Select(c => c.Target!.Actor.Id).SequenceEqual([101UL, 102UL]), "Aegis resolved targetID then event Actor fallback");
        f.Change(20, a => a with { Cast = f.Spell(20624, 2) }); f.Frame(2);
        f.Change(20, a => a with { Cast = null }); f.Frame(3);
        Check(f.Native.Casts.Count == 2, "Aegis ordinary Finish cannot consume icon bait");
        f.Frame(4, packet: new MechanicEventActionEffect(20, 1, 20624, 102, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 20624, 102));
        Check(f.Native.Casts.Single().Target!.Actor.Id == 102, "Aegis watched Effect FIFO ignores MainTarget");
        f.Change(102, a => a with { Dead = true }); f.Frame(5);
        Check(!f.Native.Casts.Any(), "Aegis dead target removed on Update");
    }

    private static void AegisMarkers()
    {
        Console.WriteLine($"INFO Aegis marker CPU AVX512={System.Runtime.Intrinsics.X86.Avx512F.IsSupported} AVX2={System.Runtime.Intrinsics.X86.Avx2.IsSupported} FMA={System.Runtime.Intrinsics.X86.Fma.IsSupported}");
        using var f = AegisFixture(false); f.Frame(0);
        for (var i = 0; i < 2048; ++i)
            foreach (var radius in new[] { 8f, 11f, 28f, 50f })
            {
                var angle = i * (2 * MathF.PI / 2048);
                var point = f.Center + new Vector3(MathF.Sin(angle) * radius, 0, MathF.Cos(angle) * radius);
                var pos = new WPos(point.X, point.Z);
                var expected = f.Source!.Arena.InBounds(pos) ? pos.ToVec3() : f.Source.Arena.ClampToBounds(pos).ToVec3();
                Check(f.Native.AegisMarkerPoint(point) == expected,
                    $"Aegis exact custom marker clamp {i}/{radius:R} native={f.Native.AegisMarkerPoint(point)} source={expected}");
            }
        f.Actors.Add(Cll1Fixture.Actor(70, 0x2ECB, f.Center + Vector3.UnitX * 15)); f.Frame(1);
        Check(f.Native.AegisEnemies().Select(a => a.Actor.Id).SequenceEqual([1UL, 70UL]), "Aegis precombat Primary then lazy FlightUnit");
        f.Actors.RemoveAll(a => a.Id == 70); f.Frame(2);
        f.Actors.Add(Cll1Fixture.Actor(71, 0x2ECB, f.Center - Vector3.UnitX * 15)); f.Frame(3);
        Check(f.Native.AegisEnemies().Select(a => a.Actor.Id).SequenceEqual([1UL, 71UL]), "Aegis cached enemy removes original and appends creation");
        f.Change(1, a => a with { InCombat = true }); f.Frame(4);
        Check(f.Native.TargetPriority(f.Actors.Single(a => a.Id == 71)) == 1
            && f.Native.TargetPriority(f.Actors.Single(a => a.Id == 20)) == 0, "Aegis all potential targets get source module priority");
    }

    private static void AegisHiddenPrefix()
    {
        using var f = AegisFixture(); f.Frame(0);
        for (var i = 0; i < 5; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                with { Cast = f.Spell(21427, 1 + i, total: 30) });
            f.Frame(1 + i);
        }
        Check(f.Native.Visible().Count() == 3 && f.Native.Casts.Count == 5, "Aegis fourth fifth retained hidden");
        f.Change(34, a => a with { Cast = null }); f.Frame(6);
        Check(f.Native.Visible().Count() == 3 && f.Native.Casts.Count == 4, "Aegis hidden ordinary Finish removes matching source only");
        f.Change(30, a => a with { Cast = null }); f.Frame(7);
        Check(f.Native.Visible().Select(a => a.Cast.Source.Actor.Id).SequenceEqual([31UL, 32UL, 33UL]), "Aegis hidden tail promoted in original order");
    }

    private static void AegisMultipleStacks()
    {
        using var f = AegisFixture(); f.Frame(0);
        var point = f.Center + Vector3.UnitX * 15;
        for (var i = 0; i < 8; ++i) f.Change((ulong)(100 + i), a => a with { Position = point });
        f.Frame(.1);
        AegisIcon(f, 1, 62, 101); AegisIcon(f, 2, 62, 102);
        var zone = f.Native.Navigation(f.NativeViewer).Single();
        var sourceHints = new AIHints();
        f.Source!.CalculateAIHints(0, f.Viewer, default, sourceHints);
        var sourceDistance = sourceHints.ForbiddenZones.Single().Item1.Distance(new(point.X, point.Z));
        Check(zone.ExclusiveJoin && zone.Join is { Length: 2 } && sourceDistance < 0
            && zone.Distance(point.X, point.Z) == sourceDistance, "Aegis two identical quantized candidates overlap exact source danger");
        var quantizedCenter = zone.Join![0];
        Check(zone.Distance(quantizedCenter.X, quantizedCenter.Z) == -6, "Aegis repeated candidates exact center full radius danger");
        var geometry = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
        Check(geometry.Contains(point, 0) && geometry.GetContours().Count == 1, "Aegis duplicate candidates leave no false safe hole in published contour");
        f.Change(102, a => a with { Position = point + Vector3.UnitX * 3 }); f.Frame(3);
        zone = f.Native.Navigation(f.NativeViewer).Single();
        geometry = f.Native.ConvertNavigation(zone, f.Center, f.Native.SampleRadius).Single();
        Check(geometry.Contains(point, 0) && !geometry.Contains(point - Vector3.UnitX * 5, 0),
            "Aegis partial overlap dangerous with exactly-one candidate side safe");
        AegisIcon(f, 4, 62, 103);
        Check(f.Native.Navigation(f.NativeViewer).Single().Distance(point.X, point.Z) < 0, "Aegis three overlapping candidates cannot use parity as substitute for exactly-one");
        var tangent = new BozjaZone("tangent", "HighPoweredLaser", START, null, default, 0,
            [Vector3.Zero, new(3, 0, 6)], ExclusiveJoin: true);
        var exact = new BozjaVirtueTowerGeometry(tangent, default, 30);
        foreach (var epsilon in new[] { 0f, 1e-5f, .3f })
        {
            var start = new Vector3(-5, 0, 0);
            var end = new Vector3(5, 0, 0);
            Check(!exact.Contains(start, epsilon) && !exact.Contains(end, epsilon)
                && exact.Contains(new(3, 0, 0), epsilon), "Aegis tangent overlap endpoints safe and middle danger");
            Check(exact.IntersectsSegment(start, end, epsilon) && exact.IntersectsSegment(end, start, epsilon),
                "Aegis exclusive complement segment catches other circle outside tolerance boundary in both directions");
        }
    }

    private static void AegisGenerations()
    {
        using var f = AegisFixture(); f.Frame(0);
        f.Party.RemoveAll(p => p.EntityId == 101);
        f.Party.Add(new(63, "", 101)); f.Frame(.1);
        AegisIcon(f, 1, 23, 101, 100);
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Mask == 1UL << 63,
            "Aegis Surface actor at actual slot63 publishes high bit");
        AegisIcon(f, 2, 198, 100, 101);
        var original = f.Native.Actors[101];
        Check(f.Native.DamageForHost(f.NativeViewer).Count(d => d.Mask == 1UL << 63) == 2,
            "Aegis Anti targetID at slot63 preserves independent mask");
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(3);
        f.Actors.Add(Cll1Fixture.Actor(101, 0, f.Center - Vector3.UnitX * 15) with { Kind = 1, SubKind = 4 });
        f.Frame(4);
        Check(original.Destroyed && f.Native.Casts.All(c => ReferenceEquals(c.Target, original))
            && !ReferenceEquals(f.Native.Actors[101], original), "Aegis same ID replacement never steals original icon targets");
        AegisIcon(f, 5, 198, 100, 101);
        Check(ReferenceEquals(f.Native.Casts.Last().Target, f.Native.Actors[101]), "Aegis new icon captures current generation");
        f.Change(101, a => a with { Dead = true }); f.Frame(6);
        Check(f.Native.Casts.Count == 2 && f.Native.Casts.All(c => ReferenceEquals(c.Target, original)),
            "Aegis Dead update removes fresh bait while destroyed original survives");
    }

    private static void AegisTargets()
    {
        using var f = AegisFixture(); f.Frame(0);
        var boss = f.Actors[0] with { IsEnemy = true, ObjectIndex = 2 };
        var flight = boss with { Id = 70, Oid = 0x2ECB, ObjectIndex = 4, Position = f.Center + Vector3.UnitX * 20 };
        var actors = new[] { boss, flight };
        Check(QuestTargetPriority.Select(917, actors, 1, f.Center, assignedPriority: f.Native.TargetPriority) == 70,
            "Aegis module priority overrides closer current boss");
        Check(QuestTargetPriority.Select(917, [boss, flight with { Hp = 1 }], 70, f.Center,
            assignedPriority: f.Native.TargetPriority) == 1, "Aegis Pointless resists FlightUnit priority");
        Check(QuestTargetPriority.Select(917, [boss, flight with { ObjectIndex = 5 }], 70, f.Center,
            assignedPriority: f.Native.TargetPriority) == 1, "Aegis odd index excluded from potential targets");
        Check(QuestTargetPriority.Select(917, actors, 70, f.Center) == 0,
            "Aegis active module callback does not enable unrelated quest territory selection");
    }
}
