using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using NaldthalModule = BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunNaldthalRoles(Action<string, Action> run)
    {
        run("Naldthal source Golden shared tankbuster role hints tank masks raw navigation missing target and original Finish", NaldthalGoldenEvents);
        run("Naldthal source Scales duplicate original weights live positions no Lose cleanup safe display separate offset AI", NaldthalScalesEvents);
    }

    private static void NaldthalGoldenEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericSharedTankbuster)NaldthalComponent(module, "GoldenTenet");
        var native = new NaldthalGoldenTenet();
        var actor = f.Session.World.Actors.Find(20)!;
        var originalSource = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var players = f.Party.Select(p => (p.Slot, Actor: new BozjaActor(f.Actors.Single(a => a.Id == p.EntityId)))).ToArray();
        foreach (var (slot, player) in players)
        {
            var job = slot < 2 ? 19u : 24u;
            player.Actor = player.Actor with { ClassJob = job, Position = new(750f + slot * 4, 0, -750) };
            var original = f.Session.World.Actors.Find(player.Actor.Id)!;
            original.Class = (Class)job;
            original.PosRot = new(player.Actor.Position, .731f);
        }
        void Compare()
        {
            Check(source.Active == native.Active && source.NumCasts == native.NumCasts, "Naldthal Golden active and actual Effect counter");
            foreach (var (_, viewer) in players)
            {
                var sourceViewer = f.Session.World.Actors.Find(viewer.Actor.Id)!;
                var expectedHints = new TextHints(); source.AddHints(0, sourceViewer, expectedHints);
                Check(expectedHints.SequenceEqual(native.Hints(viewer, players).Select(h => (h.Text, h.Risky))), "Naldthal Golden risky and satisfied role hints");
                var ai = new AIHints(); source.AddAIHints(0, sourceViewer, default, ai);
                var zones = native.Navigation(viewer, players).ToArray();
                Check(ai.ForbiddenZones.Count == zones.Length, "Naldthal Golden raw role navigation count");
                for (var i = 0; i < zones.Length; ++i)
                {
                    Check(ai.ForbiddenZones[i].Item2 == zones[i].Activation, "Naldthal Golden raw navigation clock");
                    for (var x = 740f; x <= 785; x += .713f)
                        for (var z = -758f; z <= -742; z += .731f)
                            Check(ai.ForbiddenZones[i].Item1.Distance(new(x, z)) == zones[i].Distance(x, z), "Naldthal Golden raw circle or inverted circle distance");
                }
                var damage = native.Damage(players).ToArray();
                Check(ai.PredictedDamage.Count == damage.Length && damage.Select(d => (d.Mask, d.Activation, d.Type))
                    .SequenceEqual(ai.PredictedDamage.Select(d => (d.Players.Raw, d.Activation, d.Type.ToString()))),
                    "Naldthal Golden live tank roster mask and Tankbuster type");
                uint color = 0;
                Check((source.CalcPriority(0, sourceViewer, 0, sourceViewer, ref color) == PlayerPriority.Interesting)
                    == ReferenceEquals(viewer, native.Target), "Naldthal Golden original target Interesting priority");
            }
        }
        void Start(ulong target, uint action = 28955)
        {
            var spell = NaldthalSpell(action); spell.TargetID = target;
            source.OnCastStarted(actor, spell);
            native.Start(originalSource, action, players.Select(p => p.Actor).FirstOrDefault(p => p.Actor.Id == target), module.CastFinishAt(spell));
            Compare();
        }
        Start(999);
        Check(native.Active && native.Target == null && native.Damage(players).Single().Mask == 3,
            "Naldthal Golden unknown target retains source and tank damage");
        Start(100);
        foreach (var slot in new[] { 1, 2 })
        {
            var other = players[slot].Actor;
            other.Actor = other.Actor with { Dead = true, Position = players[0].Actor.Actor.Position };
            var sourceOther = f.Session.World.Actors.Find(other.Actor.Id)!;
            sourceOther.IsDead = true;
            sourceOther.PosRot = new(other.Actor.Position, 0);
        }
        Compare();
        Check(native.Damage(players).Single().Mask == 1
            && native.Hints(players[0].Actor, players).Single().Risky,
            "Naldthal Golden dead tank cannot satisfy stack and dead roles do not add damage or avoidance");
        var untargetableTank = players[1].Actor;
        untargetableTank.Actor = untargetableTank.Actor with { Dead = false, Targetable = false };
        f.Session.World.Actors.Find(untargetableTank.Actor.Id)!.IsDead = false;
        f.Session.World.Actors.Find(untargetableTank.Actor.Id)!.IsTargetable = false;
        Compare();
        Check(native.Damage(players).Single().Mask == 3
            && !native.Hints(players[0].Actor, players).Single().Risky,
            "Naldthal Golden living untargetable tank still satisfies shared stack");
        var replacement = new BozjaActor(originalSource.Actor);
        source.OnCastFinished(f.Viewer, NaldthalSpell(28955)); native.Finish(replacement); Compare();
        Check(native.Active, "Naldthal Golden same data different source reference must not consume");
        Start(102); // A non-tank can be the target; source still uses the same role contract.
        Start(101, 999); Check(native.Target!.Actor.Id == 102, "Naldthal Golden unrelated Start preserves target");
        source.OnEventCast(actor, new(new(ActionType.Spell, 28955), 0, 0, 0, default, 0, 0, default)); native.Effect(28955); Compare();
        Check(native.Active && native.NumCasts == 1, "Naldthal Golden actual Effect counts without clearing");
        source.OnCastFinished(actor, NaldthalSpell(999)); native.Finish(originalSource); Compare();
        Check(!native.Active && native.Target == null && native.NumCasts == 1, "Naldthal Golden original source any-action Finish clears without counting");
        native.Clear(); Check(native.NumCasts == 0, "Naldthal Golden reset");
    }

    private static void NaldthalScalesEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)NaldthalComponent(module, "TippedScales");
        var native = new NaldthalScales();
        var actor = f.Session.World.Actors.Find(20)!;
        var original = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var center = module.Arena.Center.ToVec3();
        void Compare()
        {
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            var visible = native.Visible(center);
            var actual = visible?.Aoe;
            Check(expected.Length == (actual == null ? 0 : 1), "Naldthal Scales display count");
            if (actual != null)
            {
                Check(expected[0].Origin.ToVec3() == actual.Origin && expected[0].Rotation.Rad == actual.Rotation
                    && expected[0].Activation == actual.Activation && !actual.Risky && !expected[0].Risky
                    && expected[0].Color == (visible!.Value.SafeColor ? Colors.SafeFromAOE : 0),
                    "Naldthal Scales safe half-arena display independent of navigation");
                var ai = new AIHints(); source.AddAIHints(0, f.Viewer, default, ai);
                Check(ai.ForbiddenZones.Count == 1 && ai.ForbiddenZones[0].Item2 == native.Activation, "Naldthal Scales independent offset navigation clock");
                foreach (var x in new[] { center.X - 31, center.X - 1, MathF.BitDecrement(center.X - 1), MathF.BitIncrement(center.X - 1),
                    center.X, center.X + 1, MathF.BitDecrement(center.X + 1), MathF.BitIncrement(center.X + 1), center.X + 31 })
                    foreach (var z in new[] { center.Z - 30, center.Z, center.Z + 30 })
                        Check(ai.ForbiddenZones[0].Item1.Distance(new(x, z)) == native.NavigationDistance(center, new(x, 0, z)),
                            "Naldthal Scales raw cardinal SDF world boundary ULP");
                for (var x = center.X - 55; x < center.X + 55; x += .713f)
                    for (var z = center.Z - 55; z < center.Z + 55; z += .731f)
                    {
                        var point = new Vector3(x, 0, z);
                        var cast = new BozjaCast(0, new("Scales", [], BozjaRuleKind.Aoe, actual.Shape), original,
                            actual.Origin, actual.Rotation, actual.Activation);
                        Check(expected[0].Check(new(x, z)) == cast.Contains(point), "Naldthal Scales raw display half-arena membership");
                    }
            }
            var hints = new GlobalHints(); source.AddGlobalHints(hints);
            Check(hints.SequenceEqual(native.Hint(center) is { } hint ? new[] { hint } : []), "Naldthal Scales current exact weight hint");
            Check(source.NumCasts == native.NumCasts, "Naldthal Scales watched raidwide counter");
        }
        foreach (var extra in new ushort[] { 0x1BD, 0x1BC, 0x1BB, 0x1BD, 0x999 })
        {
            var status = new ActorStatus(3558, extra, START.AddSeconds(1), 999);
            source.OnStatusGain(actor, ref status); native.Gain(original, status.ID, status.Extra); Compare();
        }
        Check(native.Weights.Count == 4, "Naldthal Scales duplicate weight records retained");
        foreach (var point in new[] { center, center + Vector3.UnitX * -1,
            center + new Vector3(50, 0, 50), center + new Vector3(51, 0, 0) })
        {
            actor.PosRot = new(point, 0); original.Actor = original.Actor with { Position = point }; Compare();
        }
        var gone = new ActorStatus(3558, 0x1BD, START, 999);
        source.OnStatusLose(actor, ref gone); source.OnActorDestroyed(actor);
        original.Destroyed = true; original.Actor = original.Actor with { Dead = true };
        Compare();
        Check(native.Weights.Count == 4, "Naldthal Scales Lose expiry death Destroy do not remove historical original weights");
        var start = NaldthalSpell(29576);
        source.OnCastStarted(f.Viewer, start); native.Start(29576, module.CastFinishAt(start)); Compare();
        source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 29561), 0, 0, 0, default, 0, 0, default)); native.Effect(29561); Compare();
        Check(native.NumCasts == 1 && native.Weights.Count == 4, "Naldthal Scales watched success AOE counts without clearing weights");
        source.OnEventCast(f.Viewer, new(new(ActionType.Spell, 29576), 0, 0, 0, default, 0, 0, default)); native.Effect(29576); Compare();
        Check(native.Weights.Count == 0 && native.NumCasts == 1, "Naldthal Scales visual Effect clears and keeps counter");
        BozjaActor AddWeight(ulong id, ushort extra, bool east)
        {
            var point = center + Vector3.UnitX * (east ? 5 : -5);
            var current = f.Session.World.Actors.Find(id)!;
            current.PosRot = new(point, 0);
            var value = new BozjaActor(f.Actors.Single(a => a.Id == id) with { Position = point });
            var status = new ActorStatus(3558, extra, START.AddSeconds(1), 999);
            source.OnStatusGain(current, ref status); native.Gain(value, status.ID, status.Extra);
            Compare();
            return value;
        }
        AddWeight(100, 0x1BB, false);
        AddWeight(101, 0x1BC, true);
        AddWeight(102, 0x1BD, true);
        AddWeight(103, 0x1BD, true);
        Check(native.Total(center) == (12, 10) && native.Visible(center) == null
            && native.NavigationDistance(center, center) == null
            && native.Hint(center)!.StartsWith("Suggestion: Stay!"),
            "Naldthal Scales difference two has Stay hint without display or navigation");
        var threshold = AddWeight(104, 0x1BD, false);
        Check(native.Total(center) == (13, 10) && native.Visible(center) is { SafeColor: true }
            && native.NavigationDistance(center, center + Vector3.UnitX * 2) > 0,
            "Naldthal Scales difference three publishes safe east half and separate offset navigation");
        threshold.Actor = threshold.Actor with { Position = center + Vector3.UnitX * 5 };
        f.Session.World.Actors.Find(104)!.PosRot = new(threshold.Actor.Position, 0);
        Compare();
        Check(native.Total(center) == (12, 11) && native.Visible(center) == null,
            "Naldthal Scales original weight object movement returns to balanced state");
        native.Clear(); Check(native.NumCasts == 0 && native.Activation == default, "Naldthal Scales reset");
    }
}
