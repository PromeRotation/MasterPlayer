using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using AlthykModuleMarker = BossMod.Endwalker.Alliance.A22AlthykNymeia.A22AlthykNymeia;

internal static partial class BozjaRegression
{
    private static BossComponent ActivateAlthykSource(CastrumFixture f, string name)
    {
        var type = typeof(AlthykModuleMarker).Assembly.GetType(typeof(AlthykModuleMarker).Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateAlthyk(name);
        return f.Source!.Components.Single(c => c.GetType().Name == name);
    }

    private static void AlthykIntegratedCustom()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = AlthykFixture(); f.Frame(0);
            f.Frame(.1, packet: new MechanicEventMapEffect(0, 0x20001), native: () => f.Region.MapEffect(0, 0x20001));
            f.Change(20, a => a with { Cast = f.Spell(31299, .2, 6.7f) }); f.Frame(.2);
            Check(f.Native.Visible(f.NativeViewer).Single().SafeColor, "Althyk inverse safe display");
            var zone = f.Native.Navigation(f.NativeViewer).Single(z => z.Component == "Axioma");
            var geometry = f.Native.ConvertNavigation(zone, f.Center, 25).Single();
            for (var x = 25f; x <= 75; x += .731f)
                for (var z = -775f; z <= -725; z += .713f)
                    Check(geometry.Contains(new(x, 0, z), 0) == (zone.Distance(x, z) <= 0),
                        "Althyk actual inverse host geometry predicate");
            Check(geometry.GetContours().Count > 0 && geometry.IntersectsSegment(new(30, 0, -750), new(70, 0, -750), 0),
                "Althyk inverse navigation segment and finite contours");
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            if (!cold) ActivateAlthykSource(f, "Hydrorythmos");
            f.Change(20, a => a with { Cast = f.Spell(31296, .4) }); f.Frame(.4);
            if (cold) { ActivateAlthykSource(f, "Hydrorythmos"); f.Tick(.4); }
            f.Effect(.5, 31296); f.Effect(.6, 31297);
            f.Change(20, a => a with { Cast = null }); f.Frame(.7);
            if (!cold) ActivateAlthykSource(f, "Hydrostasis");
            for (var i = 0; i < 3; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center + Vector3.UnitX * (i * 5 - 5))
                    with { Cast = f.Spell((uint)(31291 + i), 1, 16 + i * 3) });
            f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(17.3))] });
            f.Frame(1);
            if (cold) { ActivateAlthykSource(f, "Hydrostasis"); f.Tick(1); }
            void CompareMovement()
            {
                var source = f.Source!.Components.OfType<GenericKnockback>().Single();
                var expected = source.CalculateMovements(0, f.Viewer);
                var actual = f.Native.AlthykMovements(f.NativeViewer).ToArray();
                Check(expected.Select(m => (m.from.ToVec3(), m.to.ToVec3())).SequenceEqual(actual.Select(m => (m.From, m.To))),
                    "Althyk source integrated strict immunity and sequential projection");
            }
            CompareMovement();
            f.Change(100, a => a with { Statuses = [new(160, 0, 100, START.AddSeconds(18))] }); f.Frame(1.1); CompareMovement();
            f.Change(100, a => a with { Statuses = [] }); f.Frame(1.2); CompareMovement();
            f.Change(31, a => a with { Cast = null }); f.Frame(1.3); CompareMovement();
            Check(f.Native.AlthykHydrostasis.NumCasts == 1, "Althyk Finish different source pops queue head");
        }
    }

    private static void AlthykIntegratedPetrai()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = AlthykFixture(); f.Frame(0);
            f.Change(100, a => a with { ClassJob = 19 }); f.Change(101, a => a with { ClassJob = 21 });
            if (!cold) ActivateAlthykSource(f, "Petrai");
            f.Change(20, a => a with { Cast = f.Spell(31304, .1, target: 100) }); f.Frame(.1);
            if (cold) { ActivateAlthykSource(f, "Petrai"); f.Tick(.1); }
            Check(f.Native.AlthykPetrai.Activation == f.Native.Activation(f.Native.Actors[20], 1), "Althyk Petrai exact finish plus one");
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            Check(f.Native.AlthykPetrai.Active, "Althyk Petrai ordinary Finish retains source and target");
            f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 20 }); f.Frame(.3);
            f.Change(101, a => a with { Position = f.Center + Vector3.UnitZ * 20 }); f.Frame(.4);
            f.Effect(.5, 31305);
            Check(!f.Native.AlthykPetrai.Active && f.Native.AlthykPetrai.NumCasts == 1, "Althyk Petrai arbitrary Effect resolves");
            f.Effect(.6, 31305); Check(f.Native.AlthykPetrai.NumCasts == 2, "Althyk empty Effect raw counter");
            f.Change(20, a => a with { Cast = f.Spell(31304, .7, target: 999) }); f.Frame(.7);
            Check(f.Native.AlthykPetrai.Active && f.Native.AlthykPetrai.Target == null, "Althyk missing target retains tank predicted damage");
        }
    }
}
