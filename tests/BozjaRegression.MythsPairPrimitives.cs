using System.Collections;
using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using HaloneModule = BossMod.Endwalker.Alliance.A23Halone.A23Halone;
using MenphinaModule = BossMod.Endwalker.Alliance.A24Menphina.A24Menphina;
using static BossMod.Components.GenericAOEs;

internal static partial class BozjaRegression
{
    private static void RunMythsPairPrimitives(Action<string, Action> run)
    {
        run("Halone source Tetrapagos all 256 four-step combinations raw hidden predictions sticky colours first repair and foreign Finish", HaloneTetrapagosEvents);
        foreach (var delay in new[] { 10.9d, 14.8d })
            run($"Halone source Lochos {delay} repeated maps quantized center independent clock Effect count never clears", () => HaloneLochosEvents(delay));
        run("Menphina source MidnightFrost ten actions append cross-source Finish clears all and counts empty", MenphinaMidnightEvents);
        run("Menphina source WinterHalo three actions replace single cross-source Finish counts empty and reset", MenphinaWinterEvents);
        run("Halone source ThousandfoldThrust locked overwrite ordinary Finish and five Effects never clear source AOE", HaloneThrustEvents);
        run("Halone source WillOfTheFury five stages ordered duplicates wrong position Finish counts cached Update and empty guard", HaloneWillEvents);
        run("Halone source Octagons all eight boolean arenas repeated maps fixed warning holes unknown removal and no history rebuild", HaloneOctagonEvents);
    }

    private static void HaloneOctagonEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new HaloneModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        for (var mask = 0; mask < 8; ++mask)
        {
            module.Arena.Bounds = HaloneModule.DefaultBounds;
            var source = MythsPairComponent(module, "Octagons");
            var native = new HaloneOctagons();
            Check(native.Arena == null && native.Aoes.Length == 0, "Halone cold component does not invent prior Map input.");
            void Compare()
            {
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                if (native.Arena == null) return;
                Check(native.Arena.Position == module.Arena.Center.ToVec3(), "Halone resolved boolean center differs.");
                for (var x = -731f; x < -669; x += .713f)
                    for (var z = 569f; z < 631; z += .797f)
                        Check(module.Arena.Bounds.Contains(new(x - module.Arena.Center.X, z - module.Arena.Center.Z))
                            == native.Arena.Contains(new(x, 0, z), 0),
                            $"Halone boolean first membership difference mask={mask}/{x}/{z}.");
                foreach (var contour in ((MasterPlayer.Mechanics.Dungeons.AllianceArenaGeometry)native.Arena).RelativeContours)
                    foreach (var p in contour)
                    {
                        var world = native.Arena.Position + new Vector3(p.X, 0, p.Y);
                        foreach (var point in new[] { world, world with { X = MathF.BitIncrement(world.X) },
                            world with { Z = MathF.BitDecrement(world.Z) } })
                            Check(module.Arena.Bounds.Contains(new(point.X - module.Arena.Center.X, point.Z - module.Arena.Center.Z))
                                == native.Arena.Contains(point, 0), "Halone boolean exact world boundary ULP differs.");
                    }
            }
            void Map(byte index, uint state)
            {
                source.OnMapEffect(index, state); native.Map(index, state, f.Session.World.CurrentTime);
                Compare();
            }
            Map(5, 0x00100008); Check(native.Aoes.Length == 0, "Halone only index7 warns.");
            Map(7, 0x00100008);
            var firstClock = native.Aoes.Single().Activation;
            f.Frame(mask + 1);
            Map(7, 0x00100008);
            Check(native.Aoes.Single().Activation != firstClock, "Halone repeated telegraph replaces activation.");
            var originalWarning = native.Aoes.Single();
            var indices = new byte[] { 6, 7, 5 };
            for (var bit = 0; bit < 3; ++bit)
                if ((mask & (1 << bit)) == 0)
                {
                    Map(indices[bit], 0x00200004); Map(indices[bit], 0x00200004);
                    Check(ReferenceEquals(originalWarning, native.Aoes.Single()), "Halone removal keeps fixed original three-hole warning.");
                }
            Map(99, 0x00200004);
            Check(native.Remaining == mask && native.Arena != null, "Halone unknown disappear still rebuilds arena.");
            Map(5, 0x00020001); Check(native.Aoes.Length == 1, "Halone index5 activate must not clear warning.");
            Map(7, 0x00020001);
            Check(native.Aoes.Length == 0 && native.Remaining == mask, "Halone reactivation does not replenish removed octagons.");
        }
    }

    private static void HaloneThrustEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new HaloneModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = MythsPairComponent(module, "ThousandfoldThrust");
        var native = new HaloneThousandfoldThrust();
        var caster = f.Session.World.Actors.Find(20)!;
        var spell = NaldthalSpell(32087, new(-700.137f, 18, 600.731f), -.713f);
        foreach (var action in new uint[] { 32082, 32083, 32084, 32085, 32088 })
        {
            var ignored = NaldthalSpell(action);
            source.OnCastStarted(caster, ignored); native.Start(action, default, 0, START);
        }
        Check(native.Aoes.Length == 0 && source.ActiveAOEs(0, f.Viewer).Length == 0, "Halone no synthetic Thrust from visuals.");
        source.OnCastStarted(caster, spell);
        native.Start(32087, spell.LocXZ.ToVec3(), spell.Rotation.Rad, module.CastFinishAt(spell));
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        var original = native.Aoes.Single();
        source.OnCastFinished(caster, spell);
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        for (var i = 0; i < 7; ++i)
        {
            var action = i == 0 ? 32087u : 32088u;
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            Check(source.NumCasts == native.NumCasts && ReferenceEquals(original, native.Aoes.Single()),
                "Halone Thrust Effect cannot consume or retime locked AOE.");
        }
        spell = NaldthalSpell(32087, new(-701.731f, 0, 603.137f), 1.37f);
        source.OnCastStarted(caster, spell);
        native.Start(32087, spell.LocXZ.ToVec3(), spell.Rotation.Rad, module.CastFinishAt(spell));
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        Check(native.Aoes.Length == 1 && !ReferenceEquals(original, native.Aoes[0]), "Halone new first cast overwrites single Thrust.");
        native.Clear(); Check(native.Aoes.Length == 0 && native.NumCasts == 0, "Halone Thrust retirement clears history.");
    }

    private static void HaloneWillEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new HaloneModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (ConcentricAOEs)MythsPairComponent(module, "WillOfTheFury");
        var native = new HaloneWillOfTheFury();
        var caster = f.Session.World.Actors.Find(20)!;
        var origin = new Vector3(-700.137f, 0, 600.731f);
        void Compare()
        {
            Check(source.NumCasts == native.NumCasts && source.Sequences.Count == native.Sequences.Count,
                "Halone concentric sequence count or recognized Finish count differs.");
            for (var i = 0; i < source.Sequences.Count; ++i)
                Check(source.Sequences[i].Origin.ToVec3() == native.Sequences[i].Origin
                    && source.Sequences[i].NumCastsDone == native.Sequences[i].Stage
                    && source.Sequences[i].NextActivation == native.Sequences[i].Activation,
                    $"Halone first concentric raw difference {i}.");
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        void Start()
        {
            var spell = NaldthalSpell(32094, origin, .713f);
            source.OnCastStarted(caster, spell); native.Start(32094, origin, module.CastFinishAt(spell));
            Compare();
        }
        void Finish(uint action, Vector3 point)
        {
            var spell = NaldthalSpell(action, point, -1.37f);
            source.OnCastFinished(f.Viewer, spell); native.Finish(action, point, f.Session.World.CurrentTime);
            Compare();
            source.Update(); native.Update(); Compare();
        }
        Finish(32094, origin);
        Check(native.NumCasts == 0, "Halone empty Finish does not call AdvanceSequence.");
        Start(); Start();
        source.Update(); native.Update(); Compare();
        Finish(32094, origin + Vector3.UnitX * 1.001f);
        Check(native.NumCasts == 1 && native.Sequences.All(s => s.Stage == 0), "Halone unmatched valid Finish counts before matching.");
        Finish(999, origin);
        for (var stage = 0; stage < 5; ++stage)
        {
            f.Frame(stage + 1);
            // Source AlmostEqual is per-axis, so the diagonal corner is valid.
            Finish(32094u + (uint)stage, origin + new Vector3(1, 0, 1));
            Finish(32094u + (uint)stage, origin);
        }
        Check(native.Sequences.Count == 0 && native.NumCasts == 11 && native.Aoes.Count == 0,
            "Halone exactly five ordinary Finishes per sequence complete both duplicate origins.");
        Finish(32098, origin);
        Check(native.NumCasts == 11, "Halone empty tail Finish does not inflate counter.");
        native.Clear();
    }

    private static GenericAOEs MythsPairComponent(BossModule module, string name)
        => (GenericAOEs)Activator.CreateInstance(module.GetType().Assembly.GetType(module.GetType().Namespace + "." + name, true)!,
            BYREGOT_FLAGS, null, [module], null)!;

    private static void HaloneTetrapagosEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new HaloneModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var caster = f.Session.World.Actors.Find(20)!;
        caster.PosRot = new(new Vector3(-700.137f, 17, 600.731f), .371f);
        var actions = new uint[] { 32070, 32071, 32072, 32073 };
        for (var pattern = 0; pattern < 256; ++pattern)
        {
            var source = MythsPairComponent(module, "Tetrapagos");
            var native = new HaloneTetrapagos();
            void Compare()
            {
                var raw = ((IEnumerable)source.GetType().GetField("_aoes", BYREGOT_FLAGS)!.GetValue(source)!).Cast<AOEInstance>().ToArray();
                Check(raw.Length == native.Aoes.Count && source.NumCasts == native.NumCasts,
                    $"Halone raw list and counter pattern={pattern}");
                for (var j = 0; j < raw.Length; ++j)
                {
                    var e = raw[j]; var a = native.Aoes[j];
                    Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation && e.Activation == a.Activation
                        && e.Risky == a.Risky && e.Color == (a.Danger ? Colors.Danger : 0),
                        $"Halone first raw difference pattern={pattern} index={j}");
                    var geometry = a.Shape.Resolve(a.Origin, a.Rotation, null);
                    for (var x = a.Origin.X - 32; x <= a.Origin.X + 32; x += 4.713f)
                        for (var z = a.Origin.Z - 32; z <= a.Origin.Z + 32; z += 4.197f)
                            Check(e.Check(new(x, z)) == geometry.Contains(new(x, 0, z), 0),
                                $"Halone raw shape pattern={pattern} index={j} point={x}/{z}");
                }
                Check(source.ActiveAOEs(0, f.Viewer).Length == native.Visible().Count(),
                    "Halone visible first-three contract distinct from raw fourth");
            }
            for (var i = 0; i < 4; ++i)
            {
                var action = actions[(pattern >> (i * 2)) & 3];
                var cast = NaldthalSpell(action, new(-700.137f + i * 2, 50, 600.731f - i), -.731f);
                source.OnCastStarted(caster, cast);
                native.Start(action, cast.LocXZ.ToVec3(), caster.Rotation.Rad, module.CastFinishAt(cast, 7.3d));
                Compare();
                source.Update(); native.Update(); Compare();
            }
            Check(native.Aoes.Count == 4 && native.Visible().Count() == 3 && native.Aoes[0].Danger,
                "Halone hidden fourth stays queued while first becomes red");
            var ignored = NaldthalSpell(32074);
            source.OnCastFinished(f.Viewer, ignored); native.Finish(32074, default); Compare();
            for (var i = 0; i < 6; ++i)
            {
                // Finish action, source actor and location need not correspond
                // to the first queued prepare; the source pops by list order.
                var finish = NaldthalSpell(32078 + (uint)(i % 4), new(-711.731f + i, 0, 619.137f));
                source.OnCastFinished(f.Viewer, finish); native.Finish(finish.Action.ID, finish.LocXZ.ToVec3());
                Compare(); source.Update(); native.Update(); Compare();
            }
            Check(native.NumCasts == 6 && native.Aoes.Count == 0, "Halone valid empty Finish still counts");
            native.Clear(); Check(native.NumCasts == 0 && native.Aoes.Count == 0, "Halone owner clear");
        }
    }

    private static void HaloneLochosEvents(double delay)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new HaloneModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = MythsPairComponent(module, delay == 10.9d ? "Lochos1" : "Lochos2");
        var native = new HaloneLochos(delay);
        module.Arena.Center = new(-700.137f, 600.731f);
        var center = module.Arena.Center.ToVec3();
        foreach (var index in new byte[] { 0, 8, 9, 8, 10, 11, 12 })
        {
            source.OnMapEffect(index, 0x00020001); native.Map(index, 0x00020001, center, START);
            source.OnMapEffect(index, 0x00200010); native.Map(index, 0x00200010, center, START);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        Check(native.Aoes.Count == 5 && native.Aoes[0].Origin == native.Aoes[2].Origin,
            "Halone Lochos duplicate Map is not deduplicated");
        foreach (var action in new uint[] { 32090, 32091, 32092, 32092 })
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        Check(source.NumCasts == native.NumCasts && native.NumCasts == 3 && native.Aoes.Count == 5,
            "Halone Lochos Effects count without clearing Map AOEs");
        f.Session.BeginFrame(START.AddSeconds(1000));
        source.OnMapEffect(11, 0x00200010); native.Map(11, 0x00200010, center, f.Session.World.CurrentTime);
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        Check(native.Aoes[^1].Activation == START.AddSeconds(1000).AddSeconds(delay)
            && native.Aoes[0].Activation == START.AddSeconds(delay), "Halone Lochos frozen per-Map double clock");
        native.Clear(); Check(native.Aoes.Count == 0 && native.NumCasts == 0, "Halone Lochos owner clear");
    }

    private static void MenphinaMidnightEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new MenphinaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = MythsPairComponent(module, "MidnightFrostWaxingClaw");
        var native = new MenphinaMidnightFrost();
        var caster = f.Session.World.Actors.Find(20)!;
        foreach (var action in new uint[] { 31693, 31694, 31697, 31698, 31709, 31710, 31722, 31723, 31712, 31713, 31703 })
        {
            var cast = NaldthalSpell(action, new(800.137f, 50, 750.731f), .731f);
            source.OnCastStarted(caster, cast); native.Start(action, cast.LocXZ.ToVec3(), cast.Rotation.Rad, module.CastFinishAt(cast));
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        Check(native.Aoes.Count == 10, "Menphina Midnight all ten true actions append; visual ignored");
        foreach (var action in new uint[] { 31703, 31713, 31693, 31722 })
        {
            source.OnCastFinished(f.Viewer, NaldthalSpell(action)); native.Finish(action);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            Check(source.NumCasts == native.NumCasts, "Menphina Midnight counter includes empty valid Finish");
        }
        Check(native.NumCasts == 3 && native.Aoes.Count == 0, "Menphina Midnight foreign Finish clears shared list");
        native.Clear(); Check(native.NumCasts == 0, "Menphina Midnight owner clear");
    }

    private static void MenphinaWinterEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new MenphinaModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = MythsPairComponent(module, "WinterHalo");
        var native = new MenphinaWinterHalo();
        var caster = f.Session.World.Actors.Find(20)!;
        foreach (var action in new uint[] { 31687, 31711, 31724, 31686 })
        {
            var cast = NaldthalSpell(action, new(800.137f + action % 7, 50, 750.731f), -.731f);
            source.OnCastStarted(caster, cast); native.Start(action, cast.LocXZ.ToVec3(), cast.Rotation.Rad, module.CastFinishAt(cast));
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            Check(native.Aoes.Length == 1, "Menphina Winter replaces single record and ignores visual");
        }
        foreach (var action in new uint[] { 31686, 31687, 31724, 31711 })
        {
            source.OnCastFinished(f.Viewer, NaldthalSpell(action)); native.Finish(action);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            Check(source.NumCasts == native.NumCasts, "Menphina Winter empty Finish count");
        }
        Check(native.Aoes.Length == 0 && native.NumCasts == 3, "Menphina Winter foreign Finish clears latest cast");
        native.Clear(); Check(native.NumCasts == 0 && native.Aoes.Length == 0, "Menphina Winter owner clear");
    }
}
