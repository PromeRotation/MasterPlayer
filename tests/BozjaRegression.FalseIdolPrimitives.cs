using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunFalseIdolPrimitives(Action<string, Action> run)
    {
        run("FalseIdol source interference FIFO strict six two second boundaries sticky risky and final color", FalseIdolInterferenceOrder);
        run("FalseIdol source interference exact quantized geometry ignored inputs empty Effect and owner reset", FalseIdolInterferenceGeometry);
        run("FalseIdol source Crash map insertion exact cardinal first and later clocks empty Effect resets", FalseIdolCrashEvents);
        run("FalseIdol source UnevenFooting Created overwrite locked quantized rectangle EAnim and ordinary Finish", FalseIdolUnevenEvents);
        run("FalseIdol source Towerfall hidden until exactly two ordinary knockbacks sticky risky and reset", FalseIdolTowerfallEvents);
        run("FalseIdol source Distortion first eye only exact ninety degree normal inverse zero vector FIFO", FalseIdolDistortionEvents);
        RunFalseIdolLighterNote(run);
        RunFalseIdolArena(run);
        RunFalseIdolShockwave(run);
        RunFalseIdolFull(run);
    }

    private static (BossModule Module, GenericAOEs Component) FalseIdolInterferenceSource(CastrumFixture f, string name = "MagicalInterference")
    {
        var assembly = typeof(BossModule).Assembly;
        const string NS = "BossMod.Shadowbringers.Alliance.A35FalseIdol.";
        var module = (BossModule)Activator.CreateInstance(assembly.GetType(NS + "A35FalseIdol", true)!,
            [f.Session.World, f.Session.World.Actors.Find(1)!])!;
        var component = (GenericAOEs)Activator.CreateInstance(assembly.GetType(NS + name, true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;
        return (module, component);
    }

    private static void CompareFalseIdolInterference(GenericAOEs source, FalseIdolInterference native, Actor viewer)
    {
        var expected = source.ActiveAOEs(0, viewer).ToArray();
        var actual = native.Visible().ToArray();
        Check(expected.Length == actual.Length, "FalseIdol exact strict visible prefix");
        var raw = ((IEnumerable<GenericAOEs.AOEInstance>)source.GetType().GetField("_aoes", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!).ToArray();
        Check(raw.Length == native.Aoes.Count, "FalseIdol hidden FIFO entries retained");
        for (var i = 0; i < raw.Length; ++i)
        {
            var e = raw[i]; var a = native.Aoes[i];
            Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation && e.Activation == a.Activation
                && e.Risky == a.Risky && (e.Color == Colors.Danger) == a.Danger, "FalseIdol raw list field " + i);
            for (var x = a.Origin.X - 15; x < a.Origin.X + 15; x += 1.713f)
                for (var z = a.Origin.Z - 55; z < a.Origin.Z + 55; z += 2.197f)
                    Check(e.Check(new(x, z)) == a.Shape.Resolve(a.Origin, a.Rotation, null).Contains(new(x, 0, z), 0),
                        "FalseIdol independent source rectangle geometry");
        }
    }

    private static void FalseIdolInterferenceOrder()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        var (module, source) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var native = new FalseIdolInterference();
            var actor = f.Session.World.Actors.Find(1)!;
            // Direct component callbacks isolate animation timing from activation.
            // The real actor in the oracle is created with the required object OID.
            f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB169, new(-700.1234f, 0, -712.5678f)) with { Rotation = .731f });
            f.Frame(0);
            actor = f.Session.World.Actors.Find(31)!;
            foreach (var at in new[] { 0d, 1.9999999d, 2d, 5.9999999d, 6d, 8d })
            {
                f.Session.BeginFrame(START.AddSeconds(at));
                source.OnActorEAnim(actor, 0x00010002);
                native.Animation(actor.OID, 0x00010002, actor.Position.ToVec3(), actor.Rotation.Rad, f.Session.World.CurrentTime);
            }
            _ = source.ActiveAOEs(0, f.Viewer);
            _ = native.Visible().Take(1).ToArray();
            Check(native.Aoes[1].Risky, "FalseIdol a partial consumer still mutates the whole visible prefix");
            CompareFalseIdolInterference(source, native, f.Viewer);
            Check(native.Visible().Count() == 4 && native.Aoes[1].Risky && !native.Aoes[2].Risky,
                "FalseIdol exact 2s and 6s thresholds preserve strictness");
            for (var i = 0; i < 8; ++i)
            {
                source.OnEventCast(actor, new(new(ActionType.Spell, 23509), 0, 0, 0, default, 0, 0, default));
                native.Effect(23509);
                CompareFalseIdolInterference(source, native, f.Viewer);
            }
            Check(native.Aoes.Count == 0, "FalseIdol excess Effects do not invent entries");
        }
    }

    private static void FalseIdolInterferenceGeometry()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB169, new(-699.9731f, 0, -701.3357f)) with { Rotation = -1.193f });
        f.Frame(0);
        var (module, source) = FalseIdolInterferenceSource(f);
        using (module)
        {
            var native = new FalseIdolInterference();
            var actor = f.Session.World.Actors.Find(31)!;
            foreach (var (oid, state) in new[] { (0x1EB169u, 0x00040008u), (1u, 0x00010002u), (0x1EB169u, 0x00010002u) })
            {
                var input = oid == actor.OID ? actor : f.Session.World.Actors.Find(1)!;
                source.OnActorEAnim(input, state);
                native.Animation(oid, state, input.Position.ToVec3(), input.Rotation.Rad, START);
                CompareFalseIdolInterference(source, native, f.Viewer);
            }
            source.OnEventCast(actor, new(new(ActionType.Spell, 23508), 0, 0, 0, default, 0, 0, default));
            native.Effect(23508);
            CompareFalseIdolInterference(source, native, f.Viewer);
            Check(native.Aoes.Single().Risky && !native.Aoes.Single().Danger,
                "FalseIdol final single entry promoted risky but never red");
            native.Clear();
            Check(!native.Visible().Any(), "FalseIdol owner reset");
        }
    }

    private static void CompareFalseIdolVisible(GenericAOEs source, IReadOnlyList<SuperiorFlightAoe> actual, Actor viewer)
    {
        var expected = source.ActiveAOEs(0, viewer).ToArray();
        Check(expected.Length == actual.Count, "FalseIdol exact active list length");
        for (var i = 0; i < actual.Count; ++i)
        {
            var e = expected[i]; var a = actual[i];
            Check(e.Origin.ToVec3() == a.Origin && e.Rotation.Rad == a.Rotation && e.Activation == a.Activation
                && e.Risky == a.Risky && e.Color == (a.Danger ? Colors.Danger : 0), "FalseIdol active raw field " + i);
            var geometry = a.Shape.Resolve(a.Origin, a.Rotation, null);
            for (var x = a.Origin.X - 85; x < a.Origin.X + 85; x += 3.713f)
                for (var z = a.Origin.Z - 85; z < a.Origin.Z + 85; z += 3.197f)
                    Check(e.Check(new(x, z)) == geometry.Contains(new(x, 0, z), 0), "FalseIdol source rectangle membership");
        }
    }

    private static void FalseIdolCrashEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        var (module, source) = FalseIdolInterferenceSource(f, "Crash");
        using (module)
        {
            var native = new FalseIdolCrash();
            foreach (var index in new byte[] { 7, 12, 8, 10, 13 })
            {
                source.OnMapEffect(index, 0x00200010); native.Map(index, 0x00200010, START);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            Check(native.Aoes.Count == 3 && native.Aoes[0].Activation == START.AddSeconds(8.8d),
                "FalseIdol first Crash map batch insertion order");
            for (var i = 0; i < 2; ++i)
            {
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 23525), 0, 0, 0, default, 0, 0, default)); native.Effect(23525);
            }
            f.Session.BeginFrame(START.AddSeconds(1000));
            source.OnMapEffect(9, 0x00200010); native.Map(9, 0x00200010, f.Session.World.CurrentTime);
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 23524), 0, 0, 0, default, 0, 0, default)); native.Effect(23524);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            Check(native.Aoes.Single().Activation == START.AddSeconds(1006.8d), "FalseIdol later Crash is 6.8d even after empty Effect");
            native.Clear(); Check(native.Aoes.Count == 0, "FalseIdol Crash owner clear");
        }
    }

    private static void FalseIdolUnevenEvents()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB16C, new(-712.137f, 0, -693.277f)) with { Rotation = .371f });
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EB16C, new(-706.221f, 0, -720.433f)) with { Rotation = 2.137f });
        f.Frame(0);
        var (module, source) = FalseIdolInterferenceSource(f, "UnevenFooting");
        using (module)
        {
            var native = new FalseIdolUnevenFooting();
            foreach (var id in new ulong[] { 31, 32 })
            {
                var actor = f.Session.World.Actors.Find(id)!;
                source.OnActorCreated(actor); native.Created(actor.OID, actor.Position.ToVec3(), actor.Rotation.Rad, START);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                actor.PosRot = new(actor.Position.ToVec3() + Vector3.UnitX, actor.Rotation.Rad + .1f);
                source.OnActorEAnim(actor, 0x00010002); native.Animation(actor.OID, 0x00010002);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
                source.OnActorEAnim(actor, 0x00040008); native.Animation(actor.OID, 0x00040008);
                CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            }
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 23521) }); native.Finish(23521);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, 23522) }); native.Finish(23522);
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
            native.Clear();
        }
    }

    private static void FalseIdolTowerfallEvents()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB16D, new(-710.137f, 0, -693.277f)) with { Rotation = -.391f });
        f.Frame(0);
        var (module, source) = FalseIdolInterferenceSource(f, "Towerfall");
        using (module)
        {
            var native = new FalseIdolTowerfall();
            var actor = f.Session.World.Actors.Find(31)!;
            source.OnActorCreated(actor); native.Created(actor.OID, actor.Position.ToVec3(), actor.Rotation.Rad, START);
            foreach (var action in new uint[] { 23539, 23538, 23538, 23538, 23540, 23538, 23538 })
            {
                source.OnCastFinished(f.Viewer, new() { Action = new(ActionType.Spell, action) }); native.Finish(action);
                CompareFalseIdolVisible(source, native.Visible(), f.Viewer);
                var sourceCount = (int)source.GetType().GetField("numKnockbacks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
                Check(sourceCount == native.Knockbacks, "FalseIdol exactly two counter, not at least two");
            }
            Check(native.Aoes.Count == 0 && native.Knockbacks == 2, "FalseIdol Towerfall Finish clears list independently of later KB count");
            native.Clear(); Check(native.Knockbacks == 0, "FalseIdol Towerfall owner clear");
        }
    }

    private static void FalseIdolDistortionEvents()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB16A, new(-700.137f, 0, -706.277f)));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EB16B, new(-692.221f, 0, -705.433f)));
        f.Frame(0);
        var assembly = typeof(BossModule).Assembly;
        const string NS = "BossMod.Shadowbringers.Alliance.A35FalseIdol.";
        using var module = (BossModule)Activator.CreateInstance(assembly.GetType(NS + "A35FalseIdol", true)!,
            [f.Session.World, f.Session.World.Actors.Find(1)!])!;
        var source = (GenericGaze)Activator.CreateInstance(assembly.GetType(NS + "Distortion", true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [module], null)!;
        var native = new FalseIdolDistortion();
        foreach (var id in new ulong[] { 31, 32 })
        {
            var actor = f.Session.World.Actors.Find(id)!;
            source.OnActorEAnim(actor, 0x00010002); native.Animation(actor.OID, 0x00010002, actor.Position.ToVec3(), START);
        }
        void Compare()
        {
            var expected = source.ActiveEyes(0, f.Viewer).ToArray();
            Check(expected.Length == native.Eyes.Count, "FalseIdol raw Eye list retains hidden later eyes");
            for (var i = 0; i < expected.Length; ++i)
                Check(expected[i].Position.ToVec3() == native.Eyes[i].Position && expected[i].Activation == native.Eyes[i].Activation
                    && expected[i].Inverted == native.Eyes[i].Inverted && expected[i].Forward.Rad == native.Eyes[i].Forward,
                    "FalseIdol raw Eye fields " + i);
            foreach (var position in new[] { new Vector3(-700, 0, -710), new Vector3(-690, 0, -700),
                native.Eyes.FirstOrDefault()?.Position ?? new Vector3(-700, 0, -700) })
                foreach (var rotation in new[] { 0f, MathF.PI, MathF.PI / 2, -MathF.PI / 2, .737f })
                {
                    f.Viewer.PosRot = new(position, rotation);
                    var viewer = new ReplayActorState { Position = position, Rotation = rotation };
                    var text = new BossComponent.TextHints(); source.AddHints(0, f.Viewer, text);
                    var hint = native.Hint(viewer);
                    Check(text.Count == (hint == null ? 0 : 1) && (hint == null || text[0].Item1 == hint.Text),
                        "FalseIdol first-eye hint at exact half-plane and source zero normalization");
                    var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
                    var direction = native.Direction(viewer);
                    Check(ai.ForbiddenDirections.Count == (direction == null ? 0 : 1), "FalseIdol exactly one gaze navigation direction");
                    if (direction is { } d)
                        Check(ai.ForbiddenDirections[0].center.Rad == d.Center && ai.ForbiddenDirections[0].halfWidth.Rad == d.HalfWidth
                            && ai.ForbiddenDirections[0].activation == d.Activation, "FalseIdol exact normal and inverted ninety-degree tuple");
                }
        }
        Compare();
        foreach (var action in new uint[] { 23529, 23531, 23532, 23531 })
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action); Compare();
        }
        native.Clear();
    }
}
