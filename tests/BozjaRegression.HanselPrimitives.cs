using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using HanselSource = BossMod.Shadowbringers.Alliance.A32HanselGretel.A32HanselGretel;

internal static partial class BozjaRegression
{
    private static void RunHanselPrimitives(Action<string, Action> run)
    {
        run("Hansel source primitives Created explosion frozen quantized offset raw clock ordinary Finish FIFO", HanselExplosionOracle);
        run("Hansel source primitives shield prediction real status Gain overrides Lose preserves upper bits", HanselShieldOracle);
    }

    private static BossComponent HanselComponent(HanselSource module, string name)
        => (BossComponent)Activator.CreateInstance(typeof(HanselSource).Assembly.GetType(typeof(HanselSource).Namespace + "." + name, true)!,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, [module], null)!;

    private static void HanselExplosionOracle()
    {
        using var f = AegisOracleFixture();
        f.Actors.Add(Cll1Fixture.Actor(50, 0x31A7, new(-791.137f, 0, -938.271f)) with { Rotation = .713f });
        f.Frame(0, compare: false);
        using var module = new HanselSource(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)HanselComponent(module, "Explosion");
        var native = new HanselExplosions();
        var actor = f.Session.World.Actors.Find(50)!;
        Created(actor);
        Created(actor); // Repeated Created appends; Finish removes one ID match.
        source.OnActorCreated(f.Viewer);
        native.Created(100, 0, f.Viewer.Position.ToVec3(), f.Viewer.Rotation.Rad, f.Native.Now);
        Compare();
        var frozen = native.Items[0].Aoe;
        f.Change(50, a => a with { Dead = true, Targetable = false, Position = new(-780, 0, -930), Rotation = 2 });
        f.Frame(100, compare: false);
        source.OnActorDestroyed(actor);
        source.OnEventCast(actor, new(new(ActionType.Spell, 23655), 0, 0, 0, default, 0, 0, default));
        Compare();
        Check(ReferenceEquals(frozen, native.Items[0].Aoe), "Hansel Explosion no death Destroy Effect TTL mutation");
        Finish(50, 999); Finish(20, 23655); Finish(50, 23655);
        Check(native.Items.Count == 1, "Hansel Explosion watched caster ID removes first only");
        Finish(50, 23655);
        Check(native.Items.Count == 0, "Hansel Explosion second Finish consumes second");
        Created(actor);
        native.Clear();
        Check(native.Items.Count == 0, "Hansel Explosion full component clear");

        void Created(Actor value)
        {
            source.OnActorCreated(value);
            native.Created(value.InstanceID, value.OID, value.Position.ToVec3(), value.Rotation.Rad, f.Native.Now);
            Compare();
        }
        void Finish(ulong id, uint action)
        {
            source.OnCastFinished(f.Session.World.Actors.Find(id)!, new ActorCastInfo { Action = new(ActionType.Spell, action) });
            native.Finish(id, action);
            Compare();
        }
        void Compare()
        {
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(expected.Length == native.Items.Count, "Hansel Explosion raw count");
            for (var i = 0; i < expected.Length; ++i)
            {
                var e = expected[i];
                var a = native.Items[i];
                Check(e.ActorID == a.Source && e.Origin.ToVec3() == a.Aoe.Origin
                    && e.Rotation.Rad == a.Aoe.Rotation && e.Activation == a.Aoe.Activation,
                    "Hansel Explosion source exact raw fields");
                var view = new BozjaCast(1, new("Explosion", [23655], BozjaRuleKind.Aoe, a.Aoe.Shape),
                    f.Native.Actors[20], a.Aoe.Origin, a.Aoe.Rotation, a.Aoe.Activation);
                foreach (var x in new[] { -26f, -25f, 0f, 25f, 26f })
                    foreach (var z in new[] { -1f, 0f, 2f, 4f, 5f })
                    {
                        var direction = e.Rotation.ToDirection();
                        var point = e.Origin + x * direction.OrthoR() + z * direction;
                        Check(e.Check(point) == view.Contains(point.ToVec3()),
                            "Hansel Explosion source rectangle frozen transform");
                    }
            }
        }
    }

    private static void HanselShieldOracle()
    {
        using var f = AegisOracleFixture(); f.Frame(0, compare: false);
        using var module = new HanselSource(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (DirectionalParry)HanselComponent(module, "UpgradedShield");
        var native = new HanselShield();
        var actor = f.Session.World.Actors.Find(20)!;
        Start(999); Start(23659);
        Check(!native.Active && native.State(20) == 224, "Hansel prediction not active lower nibble");
        Status(680, 0xF3, true);
        Check(native.Active && native.State(20) == 3, "Hansel real Gain clears predictions and masks low four bits");
        Start(23657);
        Check(native.State(20) == 227, "Hansel new prediction preserves active sides");
        Status(680, 0, false);
        Check(!native.Active && native.State(20) == 224, "Hansel Lose preserves prediction");
        Status(2539, 15, true); Status(680, 0, true);
        Check(native.States.Count == 1 && native.State(20) == 0, "Hansel zero Gain retains assigned empty entry");
        Status(680, 12, true); Status(680, 0, false);
        Check(native.States.Count == 0, "Hansel actual Lose removes empty state");
        native.Clear();
        Check(native.States.Count == 0, "Hansel shield component clear");

        void Start(uint action)
        {
            source.OnCastStarted(actor, new ActorCastInfo { Action = new(ActionType.Spell, action) });
            native.Start(actor.InstanceID, action);
            Compare();
        }
        void Status(uint status, ushort extra, bool gain)
        {
            var value = new ActorStatus(status, extra, START.AddSeconds(30), actor.InstanceID);
            if (gain) source.OnStatusGain(actor, ref value);
            else source.OnStatusLose(actor, ref value);
            native.Status(actor.InstanceID, status, extra, gain);
            Compare();
        }
        void Compare() => Check(source.ActorState(20) == native.State(20) && source.Active == native.Active
            && source.ActorStates.Count == native.States.Count, "Hansel exact shield source dictionary lifecycle");
    }
}
