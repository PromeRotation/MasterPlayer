using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunArdbert(Action<string, Action> run)
    {
        run("Ardbert source fifteen components ordinary cold hot casts and forward knockback", ArdbertStandard);
        run("Ardbert source two rotation initialization orders unknown icon and exact count", ArdbertInitialization);
        run("Ardbert source rotation first match four previews cached time and ten effects", ArdbertRotations);
        run("Ardbert source odds Effect Finish ordering hidden caster promotion and unrelated Finish", ArdbertOdds);
        run("Ardbert source exaflare overlap actual point correction cached time and no TTL", ArdbertExaflares);
    }

    private static CastrumFixture ArdbertFixture(bool combat = true)
        => new(combat, alliance: ArdbertCatalog.Definition) { ContentFinderOverride = 743 };

    private static void ArdbertIcon(CastrumFixture f, double at, uint icon, ulong source = 1)
        => f.Frame(at, packet: new MechanicEventIcon(icon, source, source), native: () => f.Region.Icon(source, icon, source));

    private static void ArdbertEffect(CastrumFixture f, double at, uint action, ulong source = 20, float rotation = 0)
    {
        while (rotation < -MathF.PI) rotation += 2 * MathF.PI;
        while (rotation > MathF.PI) rotation -= 2 * MathF.PI;
        var raw = (ushort)((rotation + MathF.PI) / (2 * MathF.PI) * 65535);
        f.Frame(at, packet: new MechanicEventActionEffect(source, 1, action, 0, 0, default, 1, 0, raw, []),
            native: () => f.Region.Effect(source, action, globalSequence: 1, rotationInt: raw));
    }

    private static GenericRotatingAOE ArdbertRotationSource(CastrumFixture f)
        => f.Source!.Components.OfType<GenericRotatingAOE>().Single();

    private static void ArdbertRotationState(CastrumFixture f)
    {
        var source = ArdbertRotationSource(f);
        Check(source.NumCasts == f.Native.ArdbertRotationCasts
            && source.Sequences.Count == f.Native.ArdbertSequences.Count, "Ardbert raw rotation count/counter");
        for (var i = 0; i < source.Sequences.Count; ++i)
        {
            var e = source.Sequences[i]; var a = f.Native.ArdbertSequences[i];
            Check(e.Origin.ToVec3() == a.Cast.Origin && e.Rotation.Rad == a.Cast.Rotation
                && e.Increment.Rad == a.Increment && e.NumRemainingCasts == a.Remaining
                && e.NextActivation == a.Cast.Activation && e.SecondsBetweenActivations == (double).6f
                && e.MaxShownAOEs == 4, "Ardbert raw original sequence " + i);
        }
        var pending = (List<Angle>)source.GetType().GetField("_rotation", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
        Check(pending.Select(a => a.Rad).SequenceEqual(f.Native.ArdbertPendingRotations), "Ardbert pending rotations including hidden excess");
    }

    private static void ArdbertStandard()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = ArdbertFixture(!cold);
            f.Change(20, a => a with { Cast = f.Spell(21126) }); f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            Check(f.Source!.Components.Count() == 15, "Ardbert fifteen actual activated components");
            f.Change(20, a => a with { Cast = null }); f.Frame(.2);
            var at = 1d;
            foreach (var rule in ArdbertCatalog.Definition.Rules.Where(r => r.Kind != BozjaRuleKind.Artillery))
            {
                f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], at,
                    point: f.Center + new Vector3(2.137f, 0, 3.271f)) }); f.Frame(at);
                f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 4, Rotation = 1.3f }); f.Frame(at + .1);
                f.Change(20, a => a with { Cast = null }); f.Frame(at + .2);
                at += 1;
            }
        }
    }

    private static void ArdbertRotationStarts(CastrumFixture f, double at, bool iconFirst)
    {
        f.Frame(0);
        if (iconFirst) ArdbertIcon(f, at, 168);
        f.Change(20, a => a with { Position = f.Center + new Vector3(2.137f, 0, 3.271f),
            Cast = f.Spell(21140, at + .1) with { Rotation = 0 } }); f.Frame(at + .1);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + new Vector3(4.137f, 0, 5.271f))
            with { Cast = f.Spell(21140, at + .2) with { Rotation = 1 } }); f.Frame(at + .2);
        if (!iconFirst) ArdbertIcon(f, at + .3, 167);
        ArdbertRotationState(f);
    }

    private static void ArdbertInitialization()
    {
        foreach (var iconFirst in new[] { false, true })
        {
            using var f = ArdbertFixture();
            ArdbertRotationStarts(f, 1, iconFirst);
            Check(f.Native.ArdbertSequences.Count == 2, "Ardbert initialized two rotations");
            var source = iconFirst ? f.Native.Actors[21] : f.Native.Actors[1];
            Check(f.Native.ArdbertSequences.All(s => s.Cast.Origin ==
                MasterPlayer.Mechanics.Dungeons.DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position)),
                "Ardbert both rotations use actor that completes readiness");
        }
        using (var f = ArdbertFixture())
        {
            f.Frame(0); ArdbertIcon(f, .1, 168); ArdbertIcon(f, .2, 999);
            for (var i = 0; i < 3; ++i)
            {
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                    with { Cast = f.Spell(21140, 1 + i) }); f.Frame(1 + i);
            }
            ArdbertIcon(f, 4, 168); ArdbertRotationState(f);
            Check(f.Native.ArdbertSequences.Count == 0 && f.Native.ArdbertPendingRotations.Count == 3,
                "Ardbert exact count2 never initializes excess3");
        }
    }

    private static void ArdbertRotations()
    {
        using var f = ArdbertFixture();
        ArdbertRotationStarts(f, 1, true);
        var origin = f.Native.ArdbertSequences[0].Cast.Origin;
        f.Change(20, a => a with { Position = origin, Cast = null });
        f.Frame(2); ArdbertRotationState(f);
        var first = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "SkyHighDrive").ToArray();
        f.Frame(20);
        Check(first.Select(a => a.Cast.Activation).SequenceEqual(f.Native.Visible(f.NativeViewer)
            .Where(a => a.Cast.Rule.Component == "SkyHighDrive").Select(a => a.Cast.Activation)), "Ardbert pure time keeps published clocks");
        ArdbertEffect(f, 21, 21141, rotation: 2.4f); ArdbertRotationState(f);
        for (var i = 0; i < 10; ++i)
        {
            var rotation = f.Native.ArdbertSequences[0].Cast.Rotation;
            ArdbertEffect(f, 22 + i, i == 0 ? 21140u : 21141u, rotation: rotation); ArdbertRotationState(f);
        }
        Check(f.Native.ArdbertSequences.Count == 1, "Ardbert ten matching effects remove only first sequence");
    }

    private static void ArdbertOdds()
    {
        foreach (var effectFirst in new[] { false, true })
        {
            using var f = ArdbertFixture();
            f.Frame(0);
            for (var i = 0; i < 3; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center + Vector3.UnitZ * i)
                    with { Cast = f.Spell(21130, 1) });
            f.Frame(1);
            Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "OvercomeAllOdds") == 1, "Ardbert initial hidden odds");
            if (effectFirst) ArdbertEffect(f, 1.5, 21130, 30);
            f.Change(30, a => a with { Cast = null }); f.Frame(2);
            if (effectFirst)
            {
                Check(f.Native.ArdbertOddsMaxCasts == 2
                    && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "OvercomeAllOdds") == 2,
                    "Ardbert Effect then matching Finish promotes remaining hidden casters");
                continue;
            }
            ArdbertEffect(f, 3, 21130, 30);
            Check(f.Native.ArdbertOddsMaxCasts == 1, "Ardbert Finish then Effect does not promote immediately");
            f.Change(20, a => a with { Cast = f.Spell(21127, 4) }); f.Frame(4);
            f.Change(20, a => a with { Cast = null }); f.Frame(5);
            Check(f.Native.ArdbertOddsMaxCasts == 2
                && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "OvercomeAllOdds") == 2,
                "Ardbert unrelated Finish promotes already counted odds without deleting their casters");
        }
    }

    private static void ArdbertExaflares()
    {
        using var f = ArdbertFixture();
        f.Change(20, a => a with { Position = f.Center + new Vector3(.137f, 0, .271f),
            Cast = f.Spell(21563) with { Rotation = 0 } });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + new Vector3(.137f, 0, .271f))
            with { Cast = f.Spell(21563) with { Rotation = 0 } });
        f.Frame(0);
        f.Change(20, a => a with { Cast = null }); f.Change(21, a => a with { Cast = null }); f.Frame(1);
        f.Frame(30);
        Check(f.Native.ArdbertExaflares.Count == 2, "Ardbert exaflares have no TTL or Finish consumption");
        var point = f.Native.ArdbertExaflares[0].Cast.Origin + new Vector3(.5f, 0, .7f);
        f.Change(20, a => a with { Position = point }); ArdbertEffect(f, 31, 21563);
        Check(f.Native.ArdbertExaflares[0].Left == 7 && f.Native.ArdbertExaflares[1].Left == 8
            && f.Native.ArdbertExaflares[0].Cast.Origin == point + Vector3.UnitZ * 6,
            "Ardbert first overlapping line consumes and corrects by actual position");
        for (var i = 0; i < 7; ++i)
        {
            var next = f.Native.ArdbertExaflares[0].Cast.Origin;
            f.Change(20, a => a with { Position = next }); ArdbertEffect(f, 32 + i, 21151);
        }
        Check(f.Native.ArdbertExaflares.Count == 1 && f.Native.ArdbertExaflares[0].Left == 8,
            "Ardbert eight effects consume only matching original line");
    }
}
