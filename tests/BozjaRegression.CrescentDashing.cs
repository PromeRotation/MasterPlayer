using System.Numerics;
using BossMod;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunCrescentDashing(Action<string, Action> run)
        => run("Crescent Dashing source dynamic charges marker promotion tombstones and exact expiry", CrescentDashingSource);

    private static void CrescentDashingSource()
    {
        using var f = AegisOracleFixture();
        f.Frame(0);
        var type = typeof(BossModule).Assembly.GetType("BossMod.Dawntrail.Foray.CriticalEngagement.CE211DoubledTrouble.DoubledTrouble", true)!;
        using var module = (BossModule)Activator.CreateInstance(type, [f.Session.World, f.Viewer])!;
        var source = CrescentCEComponent(module, "DashingCuts");
        var native = new CrescentDashingCuts();
        var actor = f.NativeViewer;
        void Compare()
        {
            native.Prune(f.Native.Now);
            CompareHeavyFlightAoes(source, native.Pending.Select(p => p.Aoe).ToArray(), f);
            Check(source.NumCasts == native.NumCasts, "Dashing source event count");
            var pending = ((System.Collections.IEnumerable)source.GetType().GetField("_pending", BYREGOT_FLAGS)!
                .GetValue(source)!).Cast<object>().ToArray();
            for (var i = 0; i < pending.Length; ++i)
            {
                var t = pending[i].GetType();
                var aoe = (BossMod.Components.GenericAOEs.AOEInstance)t.GetProperty("AOE")!.GetValue(pending[i])!;
                Check((uint)t.GetProperty("ActionID")!.GetValue(pending[i])! == native.Pending[i].Action
                    && aoe.ActorID == native.Pending[i].Actor, "Dashing forecast promoted actor identity");
            }
        }
        void Frame(double at)
        {
            f.Frame(at, compare: false);
            source.Update();
            Compare();
        }
        void Start(uint action, float total, Vector3 target, bool seen = false)
        {
            var cast = new ActorCastInfo { Action = new(ActionType.Spell, action),
                TotalTime = total, Location = target, Rotation = new(-2.3f), EventHappened = seen };
            source.OnCastStarted(f.Viewer, cast);
            actor.Cast = new ReplayCast(action, 0, target, -2.3f, f.Native.Now,
                f.Native.Now.AddSeconds(total), false, seen) { TotalTime = total, IsSpell = true };
            actor.Elapsed = 0;
            native.Start(actor, f.Native.Now.AddSeconds(total + .3f), f.Native.Now);
            Compare();
        }
        void Effect(uint action, Vector3 target, uint sequence)
        {
            source.OnEventCast(f.Viewer, new(new(ActionType.Spell, action), 0, 0, 0, target, sequence, 0, default));
            native.Effect(actor, action, target, sequence, f.Native.Now);
            Compare();
        }
        var origin = f.Viewer.Position.ToVec3();
        Start(0xBF9C, 2, origin + Vector3.UnitX * 13);
        Frame(.1); Effect(0xB7DA, origin + Vector3.UnitZ * 12, 10);
        Frame(.2); Effect(0xB7DA, origin + Vector3.UnitX * 19, 10);
        Frame(.3); Effect(0xB7DA, origin - Vector3.UnitX * 15, 0);
        Frame(.4); Effect(0xB7DA, origin + Vector3.UnitZ * 20, 0);
        Check(native.Pending.Count == 3, "Dashing at most two marker predictions");
        Frame(2.3); Effect(0xBF9C, default, 20);
        Start(0xBF9C, -.3f, origin + Vector3.UnitX * 13);
        Frame(7);
        Start(0xBF9D, 2, origin + Vector3.UnitZ * 12);
        Check(native.Pending.Count == 2 && native.Pending[0].Actor == actor.Actor.Id, "Actual short cast replaces matching anonymous prediction");
        Effect(0xBF9D, default, 30);
        Effect(0xBF9D, default, 30);
        Frame(9.3); Effect(0xBF9D, default, 31);
        Frame(16.3);
        Frame(16.3001);
        Frame(18.3);
        Frame(18.3001);
        Start(0xBF9C, 1, origin + Vector3.UnitX * .05f);
        Check(native.Pending.Count == 0, "Dashing rejects degenerate route");
        Start(0xBF9C, 1, origin + Vector3.UnitX * 8, true);
        Start(0xBF9C, 1, origin + Vector3.UnitX * 8);
        source.OnActorDeath(f.Viewer);
        native.RemoveActor(actor.Actor.Id);
        Compare();
    }
}
