using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using NaldthalModule = BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunNaldthalTrialCones(Action<string, Action> run)
    {
        run("Naldthal source Trial cones original duplicate baits live rotation target death source death no damage and shared clear", NaldthalTrialConesEvents);
    }

    private static void NaldthalTrialConesEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericBaitAway)NaldthalComponent(module, "HeavensTrialCone");
        var native = new NaldthalTrialCones();
        var caster = f.Session.World.Actors.Find(20)!;
        var actor = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var members = f.Party.Select(p => (p.Slot, Actor: new BozjaActor(f.Actors.Single(a => a.Id == p.EntityId)))).ToArray();
        caster.PosRot = new(new Vector3(750.137f, 0, -750.731f), .731f);
        actor.Actor = actor.Actor with { Position = caster.Position.ToVec3(), Rotation = caster.Rotation.Rad };
        foreach (var (slot, member) in members)
        {
            member.Actor = member.Actor with { Position = new(750f + slot, 0, -730) };
            f.Session.World.Actors.Find(member.Actor.Id)!.PosRot = new(member.Actor.Position, 0);
        }
        long serial = 0;
        void Compare()
        {
            Check(source.CurrentBaits.Count == native.Baits.Count && source.NumCasts == native.NumCasts,
                "Naldthal Trial raw duplicate list and actual resolution count");
            for (var i = 0; i < native.Baits.Count; ++i)
            {
                var bait = source.CurrentBaits[i];
                var cast = BozjaEncounter.HornView(native.Baits[i]);
                Check(bait.Source.InstanceID == native.Baits[i].Source.Actor.Id && bait.Target.InstanceID == native.Baits[i].Target.Actor.Id
                    && cast.Origin == bait.Source.Position.ToVec3() && cast.Rotation == bait.Rotation.Rad && cast.Activation == default,
                    "Naldthal Trial original identity live origin rotation and no invented clock");
            }
            foreach (var (_, viewer) in members.Append((0, actor)))
            {
                var original = f.Session.World.Actors.Find(viewer.Actor.Id)!;
                var hints = new TextHints(); source.AddHints(0, original, hints);
                Check(hints.SequenceEqual(native.Hints(viewer, members).Select(h => (h.Text, h.Risky))),
                    "Naldthal Trial raw hint order and clipping");
                uint color = 0;
                Check((source.CalcPriority(0, original, 0, original, ref color) == PlayerPriority.Interesting)
                    == native.Interesting(viewer), "Naldthal Trial original target priority");
                var visible = native.Visible(viewer).ToArray();
                Check(visible.Length == source.ActiveBaits.Count
                    && visible.Count(v => v.Outline) == source.CurrentBaits.Count(b => !b.Source.IsDead && b.Target.InstanceID == original.InstanceID),
                    "Naldthal Trial own outline versus other filled background");
                var ai = new AIHints(); source.AddAIHints(0, original, default, ai);
                Check(ai.PredictedDamage.Count == 0, "Naldthal Trial no predicted damage");
                var zones = native.Navigation(viewer, members).ToArray();
                Check(ai.ForbiddenZones.Count == zones.Length, "Naldthal Trial per-bait per-player navigation count");
                for (var i = 0; i < zones.Length; ++i)
                {
                    Check(ai.ForbiddenZones[i].Item2 == zones[i].Activation, "Naldthal Trial raw default clock");
                    for (var x = 735f; x < 785; x += 2.137f)
                        for (var z = -765f; z < -705; z += 2.731f)
                            Check(ai.ForbiddenZones[i].Item1.Distance(new(x, z)) == zones[i].Distance(x, z),
                                "Naldthal Trial exact raw fan navigation");
                }
            }
        }
        void Effect(uint action, ulong id)
        {
            source.OnEventCast(caster, new(new(ActionType.Spell, action), id, 0, 0, default, 0, 0, default));
            native.Effect(actor, action, id == actor.Actor.Id ? actor
                : members.Select(p => p.Actor).FirstOrDefault(p => p.Actor.Id == id), ref serial);
            Compare();
        }
        Effect(29645, 999);
        Effect(29645, 100); Effect(29645, 100); Effect(29645, 101);
        Check(native.Baits.Count == 3, "Naldthal Trial duplicate target Effects append independently");
        members[0].Actor.Actor = members[0].Actor.Actor with { Dead = true };
        f.Viewer.IsDead = true; Compare();
        Check(native.Interesting(members[0].Actor), "Naldthal Trial dead target remains active and Interesting");
        caster.IsDead = true; actor.Actor = actor.Actor with { Dead = true }; Compare();
        Check(!native.Visible(members[0].Actor).Any() && native.Baits.Count == 3,
            "Naldthal Trial source death hides without deleting historical bait");
        caster.IsDead = false; actor.Actor = actor.Actor with { Dead = false, Position = new(751, 0, -751) };
        caster.PosRot = new(actor.Actor.Position, .731f); Compare();
        var replacement = new BozjaActor(members[0].Actor.Actor);
        Check(!native.Interesting(replacement), "Naldthal Trial same ID generation does not inherit priority");
        Effect(999, 0); Effect(28960, 0);
        Check(native.NumCasts == 1 && native.Baits.Count == 0, "Naldthal Trial resolution Effect clears all targets");
        Effect(29645, 20);
        Check(native.Baits.Count == 1 && !native.Navigation(actor, members).Any(),
            "Naldthal Trial same original source and target has no target-specific navigation");
        actor.Actor = actor.Actor with { Rotation = -1.137f };
        caster.PosRot = new(actor.Actor.Position, actor.Actor.Rotation); Compare();
        Check(BozjaEncounter.HornView(native.Baits.Single()).Rotation == -1.137f,
            "Naldthal Trial self-target direction follows source rotation");
        Effect(28960, 0);
        native.Clear(); Check(native.NumCasts == 0, "Naldthal Trial Reset counter and list");
    }
}
