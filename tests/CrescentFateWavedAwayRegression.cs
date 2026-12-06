using System.Numerics;
using BossMod;
using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Spatial.Geometry;

internal static partial class CrescentFateVariantRegression
{
    private static void RunWavedAway(Action<string, Action> run)
    {
        run("Crescent WavedAway source five components ordinary color clock and actual activation", WavedStandard);
        run("Crescent WavedAway source paired exaflare actor transforms cached Finish risk coordinate effects and retirement", WavedSequence);
        run("Crescent WavedAway source duplicate original caster first WaveSet Finish and no timeout", WavedDuplicates);
        run("Crescent WavedAway source strong goal raw scores sampled conversion and half second retention", WavedGoalContract);
    }

    private static void WavedStandard()
    {
        foreach (var action in new uint[] { 47383,47386,47385,47387 })
            foreach (var cold in new[] { false,true })
            {
                using var f = new Fixture("WavedAway", !cold);
                f.Cast(action);
                if (cold) f.Activate();
                f.Compare("ordinary cold hot");
                Check(f.Model.Definition.Rules.Select(r => r.Component).SequenceEqual(
                    f.Module.Components.Select(c => c.GetType().Name)), "WavedAway five activation order");
                f.Effect(999); f.Compare("unrelated Effect");
                f.End(); f.Compare("Finish");
            }
    }

    private static void WavedMove(Fixture f, ulong id, Vector3 position, float rotation = 0)
    {
        f.Set(id, a => a with { Position = position, Rotation = rotation });
        f.Actor(id).PosRot = new(position, rotation);
        f.Sync();
    }

    private static void WavedSequence()
    {
        foreach (var cold in new[] { false,true })
        foreach (var rotation in new[] { 0f,.7f,4.2f })
        {
            using var f = new Fixture("WavedAway", !cold);
            WavedMove(f,2,f.Value(2).Position,rotation);
            var origin = f.Value(2).Position;
            var step = new Vector3(-(float)Math.Cos(rotation),0,(float)Math.Sin(rotation)) * 5f;
            f.Cast(47387);
            if (cold) f.Activate();
            f.Compare("paired lines first actor rotation zero distinct spell");
            Check(f.Native("StormWave").Length == 4 && f.Native("StormWave").All(c => !c.Risky && c.AoeColor),
                "Waved future and imminent are initially display only");
            var before = f.Native("StormWave");
            f.FinishAs(47387, 2, default);
            Check(f.Native("StormWave").SequenceEqual(before), "Waved Finish changed cached output before Update");
            f.Update(); f.Compare("Finish marks only imminent risky");
            Check(f.Native("StormWave").Count(c => c.Risky) == 2, "Waved actual Finish enables two current waves");
            f.Advance(30); f.Compare("no timeout cached future time");
            foreach (var sign in new[] { 1,-1 })
                for (var i = 0; i < 4; ++i)
                {
                    WavedMove(f,3,origin + step * sign * (1 + i));
                    var old = f.Native("StormWave");
                    f.Effect(i % 2 == 0 ? 47387u : 47388u, 3, 91);
                    Check(f.Native("StormWave").SequenceEqual(old), "Waved Effect refreshed before Update");
                    f.Update(); f.Compare("coordinate advancement " + sign + "/" + i);
                }
            Check(f.Native("StormWave").Length == 0, "Waved both original lines retired after four explosions each");
        }
    }

    private static void WavedDuplicates()
    {
        using var f = new Fixture("WavedAway");
        f.Cast(47387); f.End();
        f.Cast(47387); f.Compare("same ID second pair unstarted");
        Check(f.Native("StormWave").Count(c => c.Risky) == 2, "Waved second pair inherits no previous Finish");
        f.End(); f.Compare("Finish finds first WaveSet only");
        Check(f.Native("StormWave").Count(c => c.Risky) == 2, "Waved Finish incorrectly marks all same-ID sets");
        f.Advance(40); f.Compare("all unexpired by time");
        WavedMove(f,3,new(0,0,0));
        f.Effect(47388,3,1); f.Update(); f.Compare("unmatched Effect no materialized line");
        f.World.Execute(new ActorState.OpDestroy(2)); f.Actors.RemoveAll(a => a.Id == 2);
        f.Sync(); f.Compare("destroy does not clear predicted waves");
    }

    private static void WavedGoalContract()
    {
        using var f = new Fixture("WavedAway");
        var component = f.Module.Components.Single(c => c.GetType().Name == "StormWaveStart");
        var offset = new Vector3((float)Math.Cos(.4f),0,-(float)Math.Sin(.4f));
        Check(f.Model.WaveGoals(0).Length == 0, "Waved initial goal cache empty");
        f.Add(f.Value(2) with { Id = 4 }); f.Sync();
        var ids = new ulong[] { 2,3,4 };
        for (var i = 0; i < ids.Length; ++i)
            f.Cast(47387,ids[i],location: new Vector3(100,0,100) + offset * (i-1) * 4);
        Check(f.Model.WaveGoals(0).Length == 0, "Waved new goals respect previous half-second evaluation");
        var hints = new AIHints();
        component.AddAIHints(0,f.Actor(100),default,hints);
        for (var x = -35; x <= 35; x += 2)
            for (var z = -35; z <= 35; z += 2)
            {
                var point = new Vector3(100+x+.13f,0,100+z+.21f);
                var score = hints.GoalZones.Sum(g => MathF.Max(0,g(new(point.X,point.Z))));
                Check(score == f.Model.WaveGoalScore(point), "Waved exact goal100 summed raw score");
            }
        f.Advance(.5);
        var expected = MasterPlayer.MechanicHost.MechanicHintsConvert.ConvertGoalZones(hints.GoalZones,new(100,100),40,0);
        var actual = f.Model.WaveGoals(0);
        Check(expected.Count > 0 && expected.Count == actual.Length, "Waved strong overlap survives existing fill-ratio consumer");
        for (var i = 0; i < actual.Length; ++i)
        {
            var a = (WorldPolygonGeometry)actual[i].Shape!.Resolve(actual[i].Origin,actual[i].Rotation,null);
            var e = (WorldPolygonGeometry)expected[i].Template.Resolve(expected[i].Position,expected[i].Rotation,null);
            Check(a.WorldPoints.SequenceEqual(e.WorldPoints) && actual[i].Goal, "Waved exact sampled polygon");
        }
        foreach (var id in ids) f.End(id);
        Check(f.Model.WaveGoals(0).SequenceEqual(actual), "Waved cached goal retained until next evaluation");
        f.Advance(.5);
        Check(f.Model.WaveGoals(0).Length == 0, "Waved next goal evaluation releases removed casts");
    }
}
