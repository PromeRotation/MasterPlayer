using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using AlthykModule = BossMod.Endwalker.Alliance.A22AlthykNymeia.A22AlthykNymeia;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunAlthyk(Action<string, Action> run)
    {
        run("Althyk source Axioma three polygon Check normal inverted indexed distance and display", AlthykRiftGeometry);
        run("Althyk source Axioma map Start order shared clock finish and custom hint", AlthykAxiomaEvents);
        run("Althyk source Hydrorythmos spell rotation duplicate effects dynamic center and unbounded count", AlthykHydrorythmosEvents);
        run("Althyk source Hydrostasis exact hidden queue sorting cross caster Finish and sequential projection", AlthykHydrostasisEvents);
        run("Althyk source Spinners last selection gaze shared clock slot59 original actor and raw stay move", AlthykSpinnersEvents);
        run("Althyk source full Gaze branch timeline metadata actor casts component windows overdue and dual death", () => AlthykTimelineBranch(true));
        run("Althyk source full StayMove branch timeline metadata actor casts component windows overdue and dual death", () => AlthykTimelineBranch(false));
        run("Althyk source integrated cold custom polygons hydra FIFO strict immunity actual host geometry", AlthykIntegratedCustom);
        run("Althyk source integrated Petrai cold shared tanks original target Finish Effect missing target", AlthykIntegratedPetrai);
        run("Althyk source primary generation manager rebind retains dual boss phase", AlthykPrimaryGeneration);
    }

    private static BossComponent AlthykComponent(BossModule module, string name)
        => (BossComponent)Activator.CreateInstance(typeof(AlthykModule).Assembly.GetType(typeof(AlthykModule).Namespace + "." + name, true)!,
            BYREGOT_FLAGS, null, [module], null)!;

    private static void AlthykRiftGeometry()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new AlthykModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)AlthykComponent(module, "Axioma");
        source.OnMapEffect(0, 0x20001);
        var aoe = source.ActiveAOEs(0, f.Viewer)[0];
        var normal = aoe.Shape.Distance(aoe.Origin, aoe.Rotation);
        var inverted = aoe.Shape.InvertedDistance(aoe.Origin, aoe.Rotation);
        var native = new AlthykRiftTemplate(module.Center.ToVec3(), false);
        var nativeInverted = new AlthykRiftTemplate(module.Center.ToVec3(), true);
        var checkedPoints = 0;
        void Compare(float x, float z)
        {
            var point = new WPos(x, z);
            var expected = aoe.Check(point);
            Check(native.Check(point.ToVec3()) == expected && nativeInverted.Check(point.ToVec3()) == expected,
                $"Althyk rift Check at {x:R}/{z:R}");
            var distance = normal.Distance(point);
            var distanceInverted = inverted.Distance(point);
            Check(native.Distance(x, z) == distance && nativeInverted.Distance(x, z) == distanceInverted,
                $"Althyk rift SDF at {x:R}/{z:R}: {native.Distance(x,z):R}/{distance:R}, inverse {nativeInverted.Distance(x,z):R}/{distanceInverted:R}");
            ++checkedPoints;
        }
        for (var x = 24f; x <= 76; x += .173f)
            for (var z = -776f; z <= -724; z += .197f)
                Compare(x, z);
        foreach (var contour in AlthykRiftVertices.Contours)
            foreach (var vertex in contour)
            {
                Compare(vertex.X, vertex.Y);
                Compare(MathF.BitIncrement(vertex.X), vertex.Y);
                Compare(MathF.BitDecrement(vertex.X), vertex.Y);
                Compare(vertex.X, MathF.BitIncrement(vertex.Y));
                Compare(vertex.X, MathF.BitDecrement(vertex.Y));
            }
        Check(checkedPoints > 79000, "Althyk rift nonempty mesh and float boundary oracle");
        var normalShape = native.Resolve(module.Center.ToVec3(), 0, null);
        var invertedShape = nativeInverted.Resolve(module.Center.ToVec3(), 0, null);
        Check(normalShape.GetContours().Count == 3 && invertedShape.GetContours().Count == 3,
            "Althyk rift display retains three contours under inverted navigation");
    }

    private static void AlthykAxiomaEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new AlthykModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)AlthykComponent(module, "Axioma");
        var native = new AlthykAxioma();
        void Compare()
        {
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            var actual = native.Visible;
            Check(expected.Length == (actual == null ? 0 : 1), "Althyk Axioma presence");
            if (actual == null) return;
            Check(expected[0].Activation == actual.Activation && expected[0].Risky == actual.Risky,
                "Althyk Axioma exact clock no autonomous expiration");
            foreach (var point in new[] { new WPos(70, -728), new WPos(50, -750) })
            {
                f.Viewer.PosRot = new(point.ToVec3(), 0);
                var hints = new TextHints(); source.AddHints(0, f.Viewer, hints);
                var hint = native.Hint(point.ToVec3());
                Check(hints.Count == (hint == null ? 0 : 1), "Althyk Axioma override hint count");
                if (hint != null) Check(hints[0].Item1 == hint.Text && hints[0].Item2 == hint.Risky, "Althyk Axioma override hint");
                var distance = expected[0].ShapeDistance!.Distance(point);
                Check(((AlthykRiftTemplate)actual.Shape).Distance(point.X, point.Z) == distance,
                    "Althyk Axioma shape distance inversion preserves Check");
            }
        }
        void Map(byte index, uint state)
        {
            source.OnMapEffect(index, state); native.Map(index, state, module.Center.ToVec3()); Compare();
        }
        void Start(uint action)
        {
            var spell = NaldthalSpell(action, default);
            source.OnCastStarted(f.Viewer, spell); native.Start(action, module.CastFinishAt(spell)); Compare();
        }
        void Finish(uint action)
        {
            source.OnCastFinished(f.Viewer, NaldthalSpell(action, default)); native.Finish(action); Compare();
        }
        Compare(); Start(31299); Map(1, 0x20001); Map(0, 0x20001);
        Check(native.Visible!.Activation == DateTime.MaxValue, "Althyk Start before Map retains MaxValue");
        Finish(31299); Start(31299);
        Check(native.Visible!.Activation != DateTime.MaxValue, "Althyk Map before Start publishes cast finish");
        Map(0, 0x20001); Finish(1); Finish(31299); Start(1);
    }

    private static void AlthykHydrorythmosEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new AlthykModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)AlthykComponent(module, "Hydrorythmos");
        var native = new AlthykHydrorythmos();
        void Compare()
        {
            CompareFalseIdolVisible(source, native.Visible(module.Center.ToVec3()).ToArray(), f.Viewer);
            Check(source.NumCasts == native.NumCasts, "Althyk Hydrorythmos raw count");
        }
        Compare();
        foreach (var rotation in new[] { 0f, .731f, -2.31f })
        {
            var spell = NaldthalSpell(31296, default, rotation);
            source.OnCastStarted(f.Viewer, spell); native.Start(31296, rotation, module.CastFinishAt(spell)); Compare();
            for (var count = 0; count < 11; ++count)
            {
                var action = count % 2 == 0 ? 31296u : 31297u;
                source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
                native.Effect(action, f.Session.World.CurrentTime); Compare();
            }
            module.Arena.Center += new WDir(.731f, -1.37f); Compare();
        }
        f.Frame(200, compare: false); Compare();
    }

    private static void AlthykHydrostasisEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new AlthykModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericKnockback)AlthykComponent(module, "Hydrostasis");
        var native = new AlthykHydrostasis();
        void Compare()
        {
            var expected = source.ActiveKnockbacks(0, f.Viewer).ToArray();
            Check(source.NumCasts == native.NumCasts && expected.Length == native.Sources.Count, "Althyk Hydrostasis queue visibility and raw Finish counter");
            for (var i = 0; i < expected.Length; ++i)
                Check(expected[i].Origin.ToVec3() == native.Sources[i].Origin
                    && expected[i].Activation == native.Sources[i].Activation && expected[i].Distance == 28,
                    "Althyk Hydrostasis locked position and exact sorted activation");
            var movements = source.CalculateMovements(0, f.Viewer);
            var actual = native.Movements(f.Viewer.Position.ToVec3(), _ => false).ToArray();
            Check(movements.Count == actual.Length, "Althyk Hydrostasis sequential projection count");
            for (var i = 0; i < actual.Length; ++i)
                Check(movements[i].from.ToVec3() == actual[i].From && movements[i].to.ToVec3() == actual[i].To,
                    $"Althyk Hydrostasis projection first difference {i}: {movements[i]} versus {actual[i]}");
        }
        void Add(uint action, float x)
        {
            var actor = f.Session.World.Actors.Find(20)!;
            actor.PosRot = new(new Vector3(x, 0, -740), 0);
            var spell = NaldthalSpell(action, default);
            source.OnCastStarted(actor, spell); native.Start(action, actor.Position.ToVec3(), module.CastFinishAt(spell)); Compare();
        }
        void Finish(uint action)
        {
            source.OnCastFinished(f.Viewer, NaldthalSpell(action, default)); native.Finish(action); Compare();
        }
        f.Viewer.PosRot = new(new Vector3(50.731f, 0, -752.137f), 0);
        Add(31294, 40); Add(31291, 40); Add(31292, 50); Add(31293, 60);
        Check(native.Sources.Count == 3, "Althyk exactly three publishes sources");
        Add(32698, 70); Check(!native.Active && native.Sources.Count == 0, "Althyk four hides all before Finish");
        Finish(31294); Finish(31291); Finish(31292); Finish(31293); Finish(32698);
        Check(native.NumCasts == 5 && native.Active, "Althyk empty Finish increments and retains active latch");
        source.OnTethered(f.Viewer, new(219, 999)); native.Tether(219, f.Viewer.Position.ToVec3(), f.Session.World.CurrentTime); Compare();
        Finish(31294);
        Add(31291, f.Viewer.Position.X);
    }

    private static void AlthykSpinnersEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new AlthykModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var select = AlthykComponent(module, "SpinnersWheelSelect");
        var stay = (StayMove)AlthykComponent(module, "SpinnersWheelStayMove");
        var native = new AlthykSpinnersWheel();
        var sourceActor = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var nativeGaze = new AlthykSpinnersWheel(sourceActor, 3385);
        module.Enemies(0x3CE0).Add(f.Session.World.Actors.Find(20)!);
        var gaze = (GenericGaze)AlthykComponent(module, "SpinnersWheelArcaneAttraction");
        void Status(int slot, uint id, bool gain, DateTime expiration)
        {
            var actor = f.Viewer;
            if (slot == 59)
                f.Session.Execute(new PartyState.OpModify(59, new PartyState.Member(actor.InstanceID, actor.InstanceID, false, "")));
            if (slot == 59)
                f.Session.Execute(new PartyState.OpModify(0, PartyState.EmptySlot));
            if (slot < 0)
                f.Session.Execute(new PartyState.OpModify(59, PartyState.EmptySlot));
            var status = new ActorStatus(id, 999, expiration, 0);
            if (gain)
            {
                select.OnStatusGain(actor, ref status); stay.OnStatusGain(actor, ref status); gaze.OnStatusGain(actor, ref status);
            }
            else
            {
                select.OnStatusLose(actor, ref status); stay.OnStatusLose(actor, ref status); gaze.OnStatusLose(actor, ref status);
            }
            native.Status(slot, new(id, 0, 999, expiration), gain);
            nativeGaze.Status(slot, new(id, 0, 999, expiration), gain);
            Check(Convert.ToInt32(select.GetType().GetField("SelectedBranch")!.GetValue(select)) == native.SelectedBranch,
                "Althyk last matching Gain selects branch no Lose reset");
            Check((int)stay.GetType().GetField("ActiveDebuffs")!.GetValue(stay)! == native.ActiveDebuffs,
                "Althyk raw ActiveDebuffs duplicate counter");
            var eyes = gaze.ActiveEyes(59, actor).ToArray();
            var eye = nativeGaze.Eye(59);
            Check(eyes.Length == (eye == null ? 0 : 1), "Althyk gaze real affected slot59");
            if (eye != null) Check(eyes[0].Position.ToVec3() == eye.Position && eyes[0].Activation == eye.Activation, "Althyk gaze shared activation from invalid slot");
        }
        Status(59, 3385, true, START.AddSeconds(10));
        Status(-1, 3385, true, START.AddSeconds(20));
        Status(59, 3385, false, START.AddSeconds(20));
        Status(59, 3387, true, START.AddSeconds(30));
        Status(59, 3522, true, default); Status(59, 3522, true, default);
        Status(59, 3523, false, default); Status(59, 3522, false, default); Status(59, 3522, false, default);
        Status(59, 3388, true, START.AddSeconds(30));
        void Hint(Vector3 previous, bool dead, bool cast, ulong target)
        {
            var actor = f.Viewer;
            actor.PrevPosRot = new(previous, 0);
            actor.IsDead = dead;
            actor.TargetID = target;
            actor.CastInfo = cast ? NaldthalSpell(1, default) : null;
            var text = new TextHints(); stay.AddHints(59, actor, text);
            var actual = native.Hint(59, f.Actors.Single(a => a.Id == 100) with
            { Position = actor.Position.ToVec3(), Dead = dead, TargetId = target, Cast = cast ? f.Spell(1) : null }, previous, f.Session.World.CurrentTime);
            Check(text.Count == (actual == null ? 0 : 1), "Althyk StayMove source hint count");
            if (actual != null) Check(text[0].Item1 == actual.Text && text[0].Item2 == actual.Risky, "Althyk source self comparison exact hint");
            var ai = new AIHints(); stay.AddAIHints(59, actor, default, ai);
            var special = native.SpecialMode(59);
            Check(ai.ImminentSpecialMode.activation == (special?.Activation ?? default), "Althyk death clears after one hint before AI output");
        }
        Hint(f.Viewer.Position.ToVec3() + Vector3.UnitX, false, false, 0);
        Hint(f.Viewer.Position.ToVec3() + Vector3.UnitY, false, false, 0);
        Hint(new(float.NaN, 0, 1), false, false, 0);
        Status(59, 3387, true, default); Hint(f.Viewer.Position.ToVec3(), false, false, 0);
        Hint(f.Viewer.Position.ToVec3(), false, true, 0);
        Hint(f.Viewer.Position.ToVec3(), true, false, 1);
        Hint(f.Viewer.Position.ToVec3(), false, false, 0);
    }
}
