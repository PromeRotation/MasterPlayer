using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using PlayerPriority = BossMod.BossComponent.PlayerPriority;

internal static partial class BozjaRegression
{
    private static void RunThaliak(Action<string, Action> run)
    {
        run("Thaliak source complete timeline metadata overdue real states and death", ThaliakTimelineMetadata);
        run("Thaliak source exact triangle world Check separate SDTri normals boundaries and ULPs", ThaliakTriangle);
        run("Thaliak source all Tetraktys indices quantized append first removal and empty counters", ThaliakTetraktysEvents);
        run("Thaliak source Kosmos tutorial rest absent Counter and empty watched Effect counting", ThaliakKosmosEvents);
        run("Thaliak source Hieroglyphika four rotations duplicate icons fourteen cells Bind59 and empty effects", ThaliakGlyphEvents);
        run("Thaliak source Border warning restore does not clear cold map no replay and shifted center", ThaliakBorderEvents);
        run("Thaliak source Crash four directions future first cached clocks axis tolerance and unmatched count", ThaliakCrashEvents);
        run("Thaliak source Rheognosis locked center rotation raw clock cold immunity and ordinary Finish only", ThaliakKnockbackEvents);
        run("Thaliak source standards cold ordinary Finish counters and Rhyton icon target fallback FIFO", ThaliakStandardEvents);
        run("Thaliak source complete normal event timeline all components no overdue and Effect cannot finish spreads", ThaliakNormalTimeline);
        run("Thaliak source original Rhyton generations Raid64 priority merge and square triangle marker clamp", ThaliakIdentityAndPriority);
    }

    private static CastrumFixture ThaliakFixture(bool combat = true) => new(combat, alliance: ThaliakCatalog.Definition);

    private static BossComponent ActivateThaliakSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateThaliak(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void ThaliakMap(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state), native: () => f.Region.MapEffect(index, state));

    private static void CompareThaliakTimeline(CastrumFixture f)
    {
        var expected = MechanicTimeline.Capture(f.Source!)!;
        var actual = f.Native.ThaliakTimeline!.Capture()!;
        Check(expected.PhaseIndex == actual.PhaseIndex && expected.PhaseName == actual.PhaseName
            && expected.ElapsedInState == actual.ElapsedInState
            && expected.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))
                .SequenceEqual(actual.Entries.Select(e => (e.StateId, e.Name, e.ExpectedEnd, (int)e.Hints))),
            $"Thaliak first timeline difference at state {f.Native.ThaliakTimeline.StateId:X}");
    }

    private static void ThaliakTimelineMetadata()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        var states = new List<StateMachine.State>();
        for (var s = f.Source!.StateMachine.Phases[0].InitialState; s != null; s = s.NextStates?.SingleOrDefault()) states.Add(s);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.ThaliakTimeline)!).Cast<ITuple>().ToArray();
        Check(states.Count == steps.Length, $"Thaliak source state count {states.Count}/{steps.Length}");
        for (var i = 0; i < states.Count; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(states[i].ID == (uint)steps[i][0]! && states[i].Duration == (float)steps[i][1]!
                && states[i].Name == (string)steps[i][2]! && (int)states[i].EndHint == hints,
                $"Thaliak metadata first difference state {states[i].ID:X}");
        }
        CompareThaliakTimeline(f);
        double at = 0;
        for (var guard = 0; guard < 300 && f.Native.ThaliakTimeline!.StateId != 0xFF0000; ++guard)
        {
            var state = f.Source.StateMachine.ActiveState!;
            at += 200;
            f.Change(1, a => a with { Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                ? f.Spell(999, at) with { IsSpell = false } : null });
            f.Frame(at); CompareThaliakTimeline(f);
        }
        Check(f.Native.ThaliakTimeline!.StateId == 0xFF0000, "Thaliak permanent source TODO tail");
        f.Frame(at + 1000); CompareThaliakTimeline(f);
        f.Change(1, a => a with { Dead = true }); f.Frame(at + 1001);
        Check(f.Native.Completed && !f.Native.Active && f.Native.ThaliakTimeline == null && !f.Native.ActiveRules.Any(), "Thaliak death releases all components");
    }

    private static void ThaliakTriangle()
    {
        var tangent = new ThaliakTriangleNavigationGeometry(new(16),
            new(-945.0064697265625f, 0, 948.4855346679688f), -.003f * (MathF.PI / 180f));
        var tangentPoint = new Vector3(-937.0072021484375f, 0, 962.34234619140625f);
        foreach (var epsilon in new[] { 0f, 1e-5f, .5f })
            Check(tangent.Contains(tangentPoint, epsilon)
                && tangent.IntersectsSegment(tangentPoint - Vector3.UnitX * 24, tangentPoint + Vector3.UnitX * 8, epsilon)
                && tangent.IntersectsSegment(tangentPoint + Vector3.UnitX * 8, tangentPoint - Vector3.UnitX * 24, epsilon),
                "Thaliak source float vertex on tangent segment cannot be missed by double clipping");
        foreach (var length in new[] { 16f, 32f })
        foreach (var rotation in new[] { 0f, -.003f * (MathF.PI / 180f), -MathF.PI, 179.995f * (MathF.PI / 180f), .738f })
        {
            var source = new AOEShapeTriCone(length, 30f.Degrees());
            var native = new ThaliakTriConeTemplate(length);
            var origin = new WPos(-945.013f, 948.5f).Quantized();
            var distance = source.Distance(origin, new(rotation));
            var navigation = new ThaliakTriangleNavigationGeometry(native, origin.ToVec3(), rotation);
            var points = new List<WPos>();
            for (var x = origin.X - 36; x < origin.X + 36; x += .971f)
            for (var z = origin.Z - 36; z < origin.Z + 36; z += 1.137f) points.Add(new(x, z));
            foreach (var vertex in new[] { origin, origin + length * (new Angle(rotation) + 30f.Degrees()).ToDirection(),
                origin + length * (new Angle(rotation) - 30f.Degrees()).ToDirection() })
            foreach (var x in new[] { MathF.BitDecrement(vertex.X), vertex.X, MathF.BitIncrement(vertex.X) })
            foreach (var z in new[] { MathF.BitDecrement(vertex.Z), vertex.Z, MathF.BitIncrement(vertex.Z) }) points.Add(new(x, z));
            foreach (var point in points)
            {
                Check(source.Check(point, origin, new(rotation)) == native.Check(origin.ToVec3(), rotation, point.ToVec3()), "Thaliak triangle raw Check");
                Check(distance.Distance(point) == native.Distance(origin.ToVec3(), rotation, point.X, point.Z),
                    $"Thaliak SDTri exact arithmetic at {point} expected={distance.Distance(point):R} native={native.Distance(origin.ToVec3(), rotation, point.X, point.Z):R}");
                foreach (var margin in new[] { 0f, .5f })
                    Check(navigation.Contains(point.ToVec3(), margin) == (distance.Distance(point) <= margin),
                        "Thaliak navigation preserves source half-planes with zero and default movement margin");
            }
            Check(navigation.IntersectsSegment(new(origin.X - 100, 0, origin.Z + 4), new(origin.X + 100, 0, origin.Z + 4))
                == navigation.IntersectsSegment(new(origin.X + 100, 0, origin.Z + 4), new(origin.X - 100, 0, origin.Z + 4)),
                "Thaliak triangle crossing segment reverse symmetry");
            Check(!navigation.IntersectsSegment(new(origin.X - 100, 0, origin.Z + 100), new(origin.X + 100, 0, origin.Z + 100)),
                "Thaliak triangle exterior segment");
        }
    }

    private static void ThaliakTetraktysEvents()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        var source = (GenericAOEs)ActivateThaliakSource(f, "Tetraktys");
        double at = .1;
        foreach (var index in new byte[] { 5, 8, 6, 7, 0xE, 0xF, 0x10, 0x11, 5 })
        {
            ThaliakMap(f, at, index, 0x00020001); at += .1;
            Check(source.NumCasts == f.Native.ThaliakTetraktys.NumCasts, "Tetraktys event count");
        }
        Check(f.Native.ThaliakTetraktys.Aoes.Count == 15, "Tetraktys known indices only, duplicate appends");
        for (var i = 0; i < 17; ++i) { f.Effect(at, i % 2 == 0 ? 35018u : 35019u); at += .1; }
        Check(f.Native.ThaliakTetraktys.NumCasts == 17 && f.Native.ThaliakTetraktys.Aoes.Count == 0, "Tetraktys empty watched Effect counts");
        f.Frame(100);
    }

    private static void ThaliakKosmosEvents()
    {
        foreach (var mode in new[] { 0, 1, 2 })
        {
            using var f = ThaliakFixture(); f.Frame(0);
            if (mode != 2) ActivateThaliakSource(f, "TetraktuosKosmosCounter");
            if (mode == 1) f.Effect(.01, 35022);
            var source = (GenericAOEs)ActivateThaliakSource(f, "TetraktuosKosmos");
            double at = .1;
            foreach (var index in new byte[] { 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x12 })
            {
                ThaliakMap(f, at, index, 0x00020001); at += .1;
            }
            Check(f.Native.ThaliakKosmos.Aoes.Count == (mode == 0 ? 16 : 24), "Kosmos tutorial or nullable absent-Counter rest routing");
            f.Effect(at, 35021); at += .1;
            Check(f.Native.ThaliakKosmos.NumCasts == 0, "Kosmos rectangular Effect does not clear");
            f.Effect(at, 35022); at += .1;
            f.Effect(at, 35022);
            Check(source.NumCasts == 2 && f.Native.ThaliakKosmos.NumCasts == 2 && !f.Native.ThaliakKosmos.Aoes.Any(),
                "Kosmos triangular empty Effect still counts");
        }
    }

    private static void ThaliakGlyphEvents()
    {
        foreach (var index in new byte[] { 0x17, 0x4A })
        foreach (var icon in new uint[] { 487, 490 })
        {
            using var f = ThaliakFixture(); f.Frame(0);
            var source = (GenericAOEs)ActivateThaliakSource(f, "Hieroglyphika");
            f.Frame(.01, packet: new MechanicEventIcon(IconId: icon, TargetId: 100, SourceId: 20), native: () => f.Region.Icon(20, icon, 100));
            Check(f.Native.ThaliakGlyphs.Aoes.Count == 0, "Icon before direction does not guess");
            ThaliakMap(f, .1, index, 0x00020001);
            f.Frame(.2, packet: new MechanicEventIcon(IconId: icon, TargetId: 100, SourceId: 20), native: () => f.Region.Icon(20, icon, 100));
            Check(f.Native.ThaliakGlyphs.Aoes.Count == 14, "Glyph emits fourteen ordered cells");
            f.Frame(.3, packet: new MechanicEventIcon(IconId: icon, TargetId: 100, SourceId: 20), native: () => f.Region.Icon(20, icon, 100));
            Check(f.Native.ThaliakGlyphs.Aoes.Count == 28, "Repeated icon appends without deduplication");
            f.Change(100, a => a with { Statuses = [new(2518, 0, 100, START.AddSeconds(30)) { SlotIndex = 59 }] }); f.Frame(.4);
            Check(f.Native.ThaliakGlyphs.BindsAssigned, "Bind slot59 Gain observed");
            f.Change(100, a => a with { Statuses = [] }); f.Frame(.5);
            Check(f.Native.ThaliakGlyphs.BindsAssigned, "Bind Lose does not clear latch");
            f.Effect(.6, 35024); f.Effect(.7, 35024);
            Check(source.NumCasts == 1 && f.Native.ThaliakGlyphs.NumCasts == 1, "Glyph empty Effect does not count");
        }
    }

    private static void ThaliakBorderEvents()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        ActivateThaliakSource(f, "TetraktysBorder");
        ThaliakMap(f, .1, 4, 0x00200010);
        ThaliakMap(f, .2, 4, 0x00080004);
        Check(f.Native.ThaliakBorder.Aoes.Length == 1 && !f.Native.ThaliakBorder.Active, "Restoring square preserves warning");
        ThaliakMap(f, .3, 4, 0x00020001);
        Check(f.Native.ThaliakBorder.Active && f.Native.ThaliakBorder.Aoes.Length == 0 && f.Native.Center != f.Center, "Actual triangle confirmation changes center");
        for (var x = -972f; x < -916; x += .371f)
        for (var z = 916f; z < 973; z += .413f)
            Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0), "Thaliak exact exported triangle arena");
        ActivateThaliakSource(f, "TetraktysBorder"); f.Compare();
        Check(!f.Native.ThaliakBorder.Active && f.Native.Center != f.Center, "Cold component does not replay historical map or restore arena");
        ThaliakMap(f, .4, 4, 0x00080004);
    }

    private static void ThaliakCrashEvents()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        var source = (Exaflare)ActivateThaliakSource(f, "RheognosisCrash");
        double at = .1;
        foreach (var index in new byte[] { 0, 1 })
        foreach (var state in new uint[] { 0x01000001, 0x02000001 })
        { ThaliakMap(f, at, index, state); at += .1; }
        Check(f.Native.ThaliakCrash.Lines.Count == 4 && f.Native.ThaliakCrash.Aoes.Count == 20
            && f.Native.ThaliakCrash.Aoes.All(a => !a.Danger), "Crash future-first arrays all source AOE color");
        var cached = f.Native.ThaliakCrash.Aoes.ToArray(); f.Frame(20);
        Check(cached.SequenceEqual(f.Native.ThaliakCrash.Aoes), "No version change preserves past cached clocks");
        f.Effect(20.1, 35016);
        Check(source.NumCasts == f.Native.ThaliakCrash.NumCasts && f.Native.ThaliakCrash.Diagnostics.Count == 1, "Unmatched Effect counts and diagnoses");
        at = 20.2;
        while (f.Native.ThaliakCrash.Lines.Count > 0)
        {
            var point = source.Lines[0].Next.ToVec3() + new Vector3(.75f, 0, .75f);
            f.Change(20, a => a with { Position = point }); f.Frame(at); at += .01;
            f.Effect(at, 35016); at += .01;
        }
        Check(source.Lines.Count == 0 && f.Native.ThaliakCrash.Aoes.Count == 0, "Axis tolerance above Euclidean radius consumes first matching line");
    }

    private static void ThaliakKnockbackEvents()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(35012, .1, 5.137f) }); f.Frame(.1);
        var source = (GenericKnockback)ActivateThaliakSource(f, "RheognosisKnockback"); f.Compare();
        void Compare()
        {
            var expected = source.CalculateMovements(0, f.Viewer);
            var actual = f.Native.ThaliakMovements(f.NativeViewer).ToArray();
            Check(expected.Count == actual.Length && expected.Zip(actual).All(p => p.First.from.ToVec3() == p.Second.From
                && p.First.to.ToVec3() == p.Second.To), "Rheognosis exact locked movements");
        }
        Compare();
        var locked = f.Native.ThaliakKnockback;
        f.Change(20, a => a with { Position = a.Position + Vector3.UnitX * 13, Rotation = -2 }); f.Frame(.2); Compare();
        f.Change(20, a => a with { Cast = null }); f.Frame(.3); Compare();
        f.Effect(.4, 35015); Compare();
        Check(f.Native.ThaliakKnockback == locked && f.Native.ThaliakCount("RheognosisKnockback") == 0, "Only watched ordinary Finish consumes KB");
        f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(100)) { SlotIndex = 59 }] }); f.Frame(.5); Compare();
        f.Change(100, a => a with { Statuses = [] }); f.Frame(.6); Compare();
        source.OnCastFinished(f.Session.World.Actors.Find(20)!, NaldthalSpell(35015));
        f.Native.Finish(f.Native.Actors[20], f.Spell(35015)); f.Compare(); Compare();
        Check(source.NumCasts == 1 && f.Native.ThaliakCount("RheognosisKnockback") == 1 && f.Native.ThaliakKnockback == null, "Watched ordinary Finish clears/counts KB");
    }

    private static void ThaliakStandardEvents()
    {
        foreach (var name in new[] { "Katarraktes", "Thlipsis", "Hydroptosis", "Bank" })
        {
            using var f = ThaliakFixture(); f.Frame(0);
            var rule = ThaliakCatalog.Definition.Rules.Single(r => r.Component == name);
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1, 5.137f) }); f.Frame(.1);
            ActivateThaliakSource(f, name); f.Compare();
            f.Effect(.2, rule.Actions[0]);
            if (name == "Hydroptosis")
                Check(f.Native.ThaliakCount(name) == 0 && f.Native.Casts.Any(c => c.Rule == rule),
                    "Hydroptosis Effect cannot satisfy ordinary Finish exit");
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            Check(!f.Native.Casts.Any(), "Standard ordinary Finish consumed current raw cast");
            ActivateThaliakSource(f, name); f.Compare();
        }
        using var bait = ThaliakFixture(); bait.Frame(0);
        var source = (GenericBaitAway)ActivateThaliakSource(bait, "Rhyton");
        bait.Frame(.1, packet: new MechanicEventIcon(IconId: 471, TargetId: 101, SourceId: 100), native: () => bait.Region.Icon(100, 471, 101));
        bait.Frame(.2, packet: new MechanicEventIcon(IconId: 471, TargetId: 999, SourceId: 102), native: () => bait.Region.Icon(102, 471, 999));
        Check(bait.Native.SeekerBaits.Select(b => b.Target.Actor.Id).SequenceEqual(new ulong[] { 101, 102 }), "Icon target ID resolves, absent target falls back to actor");
        bait.Effect(.3, 35031);
        Check(source.CurrentBaits.Count == 1 && bait.Native.SeekerBaits.Single().Target.Actor.Id == 102, "Rhyton Effect consumes only first bait");
        bait.Change(102, a => a with { Dead = true }); bait.Frame(.4);
        Check(source.CurrentBaits.Count == 0 && !bait.Native.SeekerBaits.Any(), "Rhyton Update drops dead target");
    }

    private static void ThaliakNormalTimeline()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        double time = 0;
        double Next() => time += .1;
        void Compare()
        {
            f.Compare(); CompareThaliakTimeline(f);
            Check(f.Source!.Components.Select(c => c.GetType().Name).SequenceEqual(f.Native.ActiveRules.Select(r => r.Component)),
                $"Thaliak normal component order at {f.Native.ThaliakTimeline!.StateId:X}");
        }
        void Cast(ulong id, uint action)
        {
            var at = Next();
            f.Change(id, a => a with { Cast = action == 0 ? null : f.Spell(action, at) });
            f.Frame(at); Compare();
        }
        void Effect(uint action)
        {
            f.Effect(Next(), action); Compare();
        }
        void Map(byte index, uint state)
        {
            ThaliakMap(f, Next(), index, state); Compare();
        }
        for (var guard = 0; guard < 350 && f.Native.ThaliakTimeline!.StateId != 0xFF0000; ++guard)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            var group = state.ID >> 16;
            var low = state.ID & 0xFFFF;
            if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = group switch
                {
                    0 or 0x11 => 35025u,
                    1 => 35012u,
                    8 or 0xD => 35013u,
                    2 or 0xE => 35032u,
                    3 => 35026u,
                    4 => 35027u,
                    5 or 0x10 => 35028u,
                    6 or 0xC => 35030u,
                    7 or 0xB or 0x12 => low == 0 ? 35017u : 35020u,
                    9 => 35023u,
                    0xA or 0xF => low == 0 ? 35023u : 35884u,
                    _ => throw new InvalidOperationException($"Unhandled Thaliak normal cast start {state.ID:X}"),
                };
                Cast(1, action);
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                if (group is 2 or 0xE) Cast(20, 35033);
                if (group is 5 or 0x10) Cast(20, 35029);
                if (group is 6 or 0xC)
                {
                    var at = Next();
                    f.Frame(at, packet: new MechanicEventIcon(IconId: 471, TargetId: 101, SourceId: 100),
                        native: () => f.Region.Icon(100, 471, 101));
                    Compare();
                }
                Cast(1, 0);
            }
            else if (group is 0 or 0x11) Effect(35034);
            else if (group is 1 or 8 or 0xD)
            {
                if (low == 0x10)
                {
                    Cast(20, 35015);
                    // The source GenericKnockback consumes ordinary Finish.
                    Effect(35015);
                    Check(f.Native.ThaliakTimeline!.StateId == state.ID, "KB Effect cannot advance normal chain");
                    Cast(20, 0);
                }
                else for (var i = 0; i < 5; ++i) Effect(35016);
            }
            else if (group is 2 or 0xE or 5 or 0x10)
            {
                var action = group is 2 or 0xE ? 35033u : 35029u;
                Effect(action);
                Check(f.Native.ThaliakTimeline!.StateId == state.ID, "Stack Spread Effect cannot advance normal Finish condition");
                Cast(20, 0);
            }
            else if (group is 6 or 0xC) Effect(35031);
            else if (group is 7 or 0xB or 0x12)
            {
                switch (low)
                {
                    case 2: Map(4, 0x00020001); break;
                    case 0x10: Map(5, 0x00020001); break;
                    case 0x11:
                    case 0x20:
                    case 0x30:
                        if (low != 0x11) Map(low == 0x20 ? (byte)6 : (byte)7, 0x00020001);
                        for (var i = 0; i < 3; ++i) Effect(35018);
                        break;
                    case 0x40:
                    case 0x50:
                    case 0x60:
                    case 0x61:
                        Map(low == 0x40 ? (byte)0xE : low == 0x50 ? (byte)0xF : (byte)0x10, 0x00020001);
                        Effect(35019); break;
                    case 0x110:
                    case 0x130: Map(0x12, 0x00020001); break;
                    case 0x121: Effect(35022); if (group != 7) Effect(35022); break;
                    case 0x140: Effect(35022); Effect(35022); break;
                    case 0x200: Map(4, 0x00080004); break;
                    default: throw new InvalidOperationException($"Unhandled Thaliak normal triangle state {state.ID:X}");
                }
            }
            else if (group is 9 or 0xA or 0xF)
            {
                if (low == 0x10) Map(0x17, 0x00020001);
                else if (low is 0x11 or 0x12)
                {
                    var at = Next();
                    f.Frame(at, packet: new MechanicEventIcon(IconId: 487, TargetId: 100, SourceId: 20),
                        native: () => f.Region.Icon(20, 487, 100)); Compare();
                }
                else if (low == 0x20)
                {
                    var at = Next();
                    f.Change(100, a => a with { Statuses = [new(2518, 0, 1, START.AddSeconds(at + 20)) { SlotIndex = 59 }] });
                    f.Frame(at); Compare();
                    f.Change(100, a => a with { Statuses = [] }); f.Frame(Next()); Compare();
                }
                else if (low == 0x30) Effect(35024);
                else throw new InvalidOperationException($"Unhandled Thaliak normal glyph state {state.ID:X}");
            }
            else throw new InvalidOperationException($"Unhandled Thaliak normal condition {state.ID:X}");
        }
        Check(f.Native.ThaliakTimeline!.StateId == 0xFF0000 && f.Native.ThaliakTimeline.Diagnostics.Count == 0
            && f.Native.ActiveRules.Select(r => r.Component).SequenceEqual(new[] { "TetraktuosKosmosCounter" }),
            $"Thaliak all nineteen normal groups reach permanent tail with persistent Counter and no overdue: state={f.Native.ThaliakTimeline.StateId:X} diagnostics={string.Join(";", f.Native.ThaliakTimeline.Diagnostics)} components={string.Join(",", f.Native.ActiveRules.Select(r => r.Component))}");
    }

    private static void ThaliakIdentityAndPriority()
    {
        using var f = ThaliakFixture(); f.Frame(0);
        f.Party.Add(new(63, "", 163));
        f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center + new Vector3(40, 0, 17)) with { Kind = 1, SubKind = 4 });
        ActivateThaliakSource(f, "Rhyton");
        ActivateThaliakSource(f, "Hydroptosis");
        ActivateThaliakSource(f, "Thlipsis");
        f.Frame(.1, packet: new MechanicEventIcon(IconId: 471, TargetId: 163, SourceId: 100),
            native: () => f.Region.Icon(100, 471, 163));
        f.Change(20, a => a with { Cast = f.Spell(35029, .2, target: 163) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(35033, .2, target: 101) });
        f.Frame(.2);
        Check(f.Native.Party.Length == 9 && f.Native.ThaliakPriorityPlayers(f.NativeViewer).Select(p => (p.Slot, p.Danger))
            .SequenceEqual(new[] { (1, false), (63, true) }), "Thaliak source Party64 priority order danger overrides Interesting");
        foreach (var entry in f.Native.ThaliakPriorityPlayers(f.NativeViewer))
        {
            uint color = 0;
            var expected = f.Source!.Components.Max(c => c.CalcPriority(0, f.Viewer, entry.Slot,
                f.Session.World.Actors.Find(entry.Actor.Actor.Id)!, ref color));
            Check(expected == (entry.Danger ? PlayerPriority.Danger : PlayerPriority.Interesting),
                "Thaliak priority differs from independent source component");
        }
        void Marker()
        {
            foreach (var point in new[] { f.Center, f.Center + new Vector3(40, 0, 17),
                f.Center + new Vector3(-57, 0, -19), f.Center + new Vector3(0, 0, 80), f.Center + new Vector3(.05f, 0, 80) })
                Check(f.Source!.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3() == f.Native.ThaliakMarkerPoint(point),
                    "Thaliak source marker boundary clamp");
        }
        Marker();
        ActivateThaliakSource(f, "TetraktysBorder");
        ThaliakMap(f, .3, 4, 0x00020001); Marker();
        var original = f.Native.SeekerBaits.Single().Target;
        var replacement = f.Actors.Single(a => a.Id == 163);
        f.Actors.RemoveAll(a => a.Id == 163); f.Frame(.4, compare: false);
        f.Actors.Add(replacement with { Position = f.Center + Vector3.UnitX * 10 }); f.Frame(.5);
        Check(ReferenceEquals(original, f.Native.SeekerBaits.Single().Target) && original.Destroyed
            && !ReferenceEquals(original, f.Native.Actors[163])
            && f.Native.ThaliakPriorityPlayers(f.NativeViewer).Select(p => p.Slot).SequenceEqual(new[] { 1 }),
            "Thaliak destroyed original target remains in bait but new generation inherits no priority");
        f.Effect(.6, 35031); f.Effect(.7, 35031);
        Check(f.Native.SeekerBaits.Count == 0 && f.Native.ThaliakCount("Rhyton") == 2,
            "Rhyton empty Effect counts without inventing target");
    }
}
