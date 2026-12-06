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
    private static void RunMenphina(Action<string, Action> run)
    {
        run("Menphina source complete timeline metadata overdue exact component windows permanent tail and death", MenphinaTimelineMetadata);
        run("Menphina source LunarKiss actor icon duplicates no clock original generations dead target and Effect clears all", MenphinaLunarEvents);
        run("Menphina source all simple AOEs cold replay Effect counters ordinary Finish and component reconstruction", MenphinaSimpleEvents);
        run("Menphina source Midnight Halo cold actor order dead NPC overwrite foreign Finish no Effect consumption", MenphinaColdCustomEvents);
        run("Menphina source Pillar module original lazy list component recreation priority zero and remove generation", MenphinaPillarEvents);
        run("Menphina source complete normal event timeline early conditions component order and cold windows", MenphinaNormalTimeline);
        run("Menphina source Stack Spread cold high slots dead raw targets cross-caster Finish and no Effect consumption", MenphinaStackSpreadEvents);
        run("Menphina source priority merge original references slot order danger overrides interesting and source death", MenphinaPriorities);
    }

    private static CastrumFixture MenphinaFixture(bool combat = true)
        => new(combat, alliance: MenphinaCatalog.Definition) { ContentFinderOverride = 911 };

    private static void MenphinaPriorities()
    {
        using var f = MenphinaFixture(); f.Frame(0);
        ActivateMenphinaSource(f, "LunarKiss");
        ActivateMenphinaSource(f, "MoonsetRays");
        ActivateMenphinaSource(f, "KeenMoonbeam");
        f.Frame(.1, packet: new MechanicEventIcon(412, 107, 101), native: () => f.Region.Icon(101, 412, 107));
        f.Change(20, a => a with { Cast = f.Spell(33018, .2, target: 102) }); f.Frame(.2);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(31732, .3, target: 101) });
        f.Frame(.3);
        var list = f.Native.MenphinaPriorityPlayers(f.NativeViewer).ToArray();
        Check(list.Select(p => (p.Slot, p.Actor.Actor.Id, p.Danger)).SequenceEqual(
            new[] { (1, 101UL, true), (2, 102UL, false) }), "Menphina merge keeps source slot order and highest priority.");
        foreach (var member in list)
        {
            var expected = PlayerPriority.Irrelevant;
            uint color = 0;
            foreach (var component in f.Source!.Components)
            {
                var priority = component.CalcPriority(0, f.Viewer, member.Slot, f.Session.World.Actors.Find(member.Actor.Actor.Id)!, ref color);
                if (priority > expected) expected = priority;
            }
            Check(expected == (member.Danger ? PlayerPriority.Danger : PlayerPriority.Interesting),
                "Menphina native merged priority differs from independent source components.");
        }
        var replacement = f.Actors.Single(a => a.Id == 101);
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(.4, compare: false);
        f.Actors.Add(replacement); f.Frame(.5);
        Check(f.Native.MenphinaPriorityPlayers(f.NativeViewer).Select(p => p.Actor.Actor.Id).SequenceEqual(new ulong[] { 102 }),
            "Same ID new generation must not inherit original target priority.");
        f.Change(102, a => a with { Targetable = false }); f.Frame(.6);
        Check(!f.Native.MenphinaPriorityPlayers(f.NativeViewer).Any(), "Untargetable member cannot publish a player marker.");
    }

    private static BossComponent ActivateMenphinaSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateMenphina(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void CompareMenphinaTimeline(CastrumFixture f)
    {
        var source = MechanicTimeline.Capture(f.Source!)!;
        var native = f.Native.MenphinaTimeline!.Capture()!;
        Check(source.PhaseIndex == native.PhaseIndex && source.PhaseName == native.PhaseName
            && source.ElapsedInState == native.ElapsedInState
            && source.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))
                .SequenceEqual(native.Entries.Select(s => (s.StateId, s.Name, s.ExpectedEnd, (int)s.Hints))),
            $"Menphina first timeline difference state {f.Native.MenphinaTimeline.StateId:X}");
    }

    private static void MenphinaTimelineMetadata()
    {
        using var f = MenphinaFixture(); f.Frame(0);
        var states = new List<StateMachine.State>();
        for (var state = f.Source!.StateMachine.Phases[0].InitialState; state != null; state = state.NextStates?.SingleOrDefault()) states.Add(state);
        var steps = ((IEnumerable)typeof(BozjaDelubrumTimeline).GetField("steps", BYREGOT_FLAGS)!
            .GetValue(f.Native.MenphinaTimeline)!).Cast<ITuple>().ToArray();
        Check(states.Count == steps.Length && !f.Native.ActiveRules.Any(), "Menphina full chain starts with no active components");
        for (var i = 0; i < steps.Length; ++i)
        {
            var hints = (int)(MasterPlayer.Scripting.ScriptTimelineHint)steps[i][8]!;
            if (i + 1 < steps.Length && (uint)steps[i][0]! >> 16 == (uint)steps[i + 1][0]! >> 16) hints |= 1;
            Check(states[i].ID == (uint)steps[i][0]! && states[i].Duration == (float)steps[i][1]!
                && states[i].Name == (string)steps[i][2]! && (int)states[i].EndHint == hints,
                $"Menphina source state metadata {i}/{states[i].ID:X}: hints={(int)states[i].EndHint}/{hints}");
        }
        CompareMenphinaTimeline(f);
        for (var i = 0; i < 300 && f.Native.MenphinaTimeline!.StateId != 0xFF0000; ++i)
        {
            var state = f.Source.StateMachine.ActiveState!;
            var at = (f.Native.Now - START).TotalSeconds + 200;
            f.Change(1, a => a with
            {
                Targetable = state.ID == 0x60120 || a.Targetable,
                Cast = state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart)
                    ? f.Spell(999, at) with { IsSpell = false } : null,
            });
            f.Frame(at); CompareMenphinaTimeline(f);
        }
        Check(f.Native.MenphinaTimeline!.StateId == 0xFF0000, "Menphina overdue traversal reaches source TODO tail");
        f.Frame(100000); CompareMenphinaTimeline(f);
        f.Change(1, a => a with { Hp = 0 }); f.Frame(100001, compare: false);
        Check(!f.Native.Active && f.Native.MenphinaTimeline == null && !f.Native.ActiveRules.Any(),
            "Menphina death releases dynamic components");
    }

    private static void MenphinaLunarEvents()
    {
        using var f = MenphinaFixture(); f.Frame(0);
        // Icon before activation is not historical input for a cold component.
        f.Frame(.1, packet: new MechanicEventIcon(412, 101, 100), native: () => f.Region.Icon(100, 412, 101));
        var source = (GenericBaitAway)ActivateMenphinaSource(f, "LunarKiss");
        Check(source.CurrentBaits.Count == 0 && f.Native.SeekerBaits.Count == 0, "Menphina no cold synthetic Lunar target");
        void Compare()
        {
            f.Compare();
            Check(source.NumCasts == f.Native.MenphinaCount("LunarKiss")
                && source.CurrentBaits.Count == f.Native.SeekerBaits.Count, "Menphina Lunar raw count and counter");
            for (var i = 0; i < source.CurrentBaits.Count; ++i)
            {
                var e = source.CurrentBaits[i]; var a = f.Native.SeekerBaits[i];
                var cast = BozjaEncounter.HornView(a);
                Check(e.Source.InstanceID == a.Source.Actor.Id && e.Target.InstanceID == a.Target.Actor.Id
                    && e.Source.IsDestroyed == a.Source.Destroyed && e.Target.IsDestroyed == a.Target.Destroyed
                    && e.Source.IsDead == a.Source.Actor.Dead && e.Target.IsDead == a.Target.Actor.Dead
                    && e.Source.Position.ToVec3() == cast.Origin && e.Rotation.Rad == cast.Rotation
                    && e.Activation == default && a.Activation == default,
                    $"Menphina Lunar first original bait difference {i}");
            }
            foreach (var member in f.Party)
            {
                var actor = f.Session.World.Actors.Find(member.EntityId)!;
                var viewer = f.Native.Actors[member.EntityId];
                var hints = new BossComponent.TextHints(); source.AddHints(member.Slot, actor, hints);
                Check(hints.SequenceEqual(f.Native.Hints(viewer).Select(h => (h.Text, h.Risky))),
                    "Menphina Lunar own and clipped hint order");
                var ai = new AIHints(); source.AddAIHints(member.Slot, actor, default, ai);
                var zones = f.Native.Navigation(viewer).ToArray();
                Check(ai.ForbiddenZones.Count == zones.Length && f.Native.DamageForHost(viewer).Length == 0,
                    "Menphina Lunar exact zones no invented damage");
                for (var i = 0; i < zones.Length; ++i)
                    for (var x = 775f; x < 825; x += 3.137f)
                        for (var z = 725f; z < 775; z += 3.731f)
                        {
                            var expected = ai.ForbiddenZones[i].Item1.Distance(new(x, z));
                            var actual = zones[i].Distance(x, z);
                            Check(expected == actual || float.IsNaN(expected) && float.IsNaN(actual),
                                $"Menphina Lunar rect-derived fan first SDF difference {i}/{x}/{z}");
                        }
            }
        }
        void Icon(double at, ulong actor, ulong target = 107)
        {
            f.Frame(at, packet: new MechanicEventIcon(412, target, actor), native: () => f.Region.Icon(actor, 412, target));
            Compare();
        }
        Icon(.2, 100); Icon(.3, 100); Icon(.4, 101);
        Check(f.Native.SeekerBaits.Select(b => b.Target.Actor.Id).SequenceEqual(new ulong[] { 100, 100, 101 }),
            "Menphina Icon callback actor wins over targetID and duplicates append");
        var original = f.Native.SeekerBaits[0].Target;
        f.Change(100, a => a with { Dead = true }); f.Frame(.5); Compare();
        f.Change(1, a => a with { Dead = true }); // Compare the component directly before module death cleanup.
        f.Native.Primary!.Actor = f.Native.Primary.Actor with { Dead = true };
        f.Source!.PrimaryActor.IsDead = true;
        Check(!source.ActiveBaits.Any() && !f.Native.Navigation(f.NativeViewer).Any(),
            "Menphina dead source hides original baits");
        f.Change(1, a => a with { Dead = false });
        f.Native.Primary.Actor = f.Native.Primary.Actor with { Dead = false };
        f.Source.PrimaryActor.IsDead = false;
        var replacement = f.Actors.Single(a => a.Id == 100) with { Dead = false };
        // Actor removal is the source feed's generation boundary; changing OID
        // inside an existing snapshot does not emit its Destroy/Create pair.
        f.Actors.RemoveAll(a => a.Id == 100); f.Frame(.55, compare: false);
        f.Actors.Add(replacement); f.Frame(.6); Compare();
        Check(!ReferenceEquals(original, f.NativeViewer) && f.Native.SeekerBaits[0].Target == original,
            "Menphina same ID replacement keeps original icon target");
        f.Effect(.7, 31737); Compare();
        Check(f.Native.SeekerBaits.Count == 0 && f.Native.MenphinaCount("LunarKiss") == 1, "Menphina one Effect clears every bait");
        f.Effect(.8, 31737); Compare();
        Check(f.Native.MenphinaCount("LunarKiss") == 2, "Menphina empty Effect still counts");
        Icon(.9, 1);
        Check(!f.Native.Navigation(f.Native.Primary!).Any(), "Menphina source equals target has no target-specific zones");
        f.Actors.Add(Cll1Fixture.Actor(80, 0x233C, f.Center + Vector3.UnitX) with { SubKind = 2 }); f.Frame(.91);
        Icon(.92, 80);
        Check(f.Native.Actors[80].IsPet && f.Native.SeekerBaits.Any(b => b.Target.Actor.Id == 80),
            "LunarKiss forwards Pet Icon to the component just as the source module does.");
        f.Native.ActivateMenphina("LunarKiss");
        Check(f.Native.SeekerBaits.Count == 0 && f.Native.MenphinaCount("LunarKiss") == 0, "Menphina component recreation resets count and history");
    }

    private static void MenphinaSimpleEvents()
    {
        foreach (var name in new[] { "FirstBlush", "SilverMirror", "Moonset", "LoversBridgeShort", "LoversBridgeLong", "AncientBlizzard", "CrateringChill" })
        {
            using var f = MenphinaFixture(); f.Frame(0);
            var rule = MenphinaCatalog.Definition.Rules.Single(r => r.Component == name);
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1, 5.137f) });
            f.Frame(.1);
            var source = (GenericAOEs)ActivateMenphinaSource(f, name); f.Compare();
            Check(source.ActiveAOEs(0, f.Viewer).Length == 1 && source.NumCasts == 0, "Menphina simple cold Start has no inferred Effect");
            f.Frame(200); // overdue cast is not a synthetic Finish
            Check(f.Native.Casts.Count == 1, "Menphina ordinary AOEs have no timeout deletion");
            f.Change(20, a => a with { Cast = null }); f.Frame(201);
            Check(source.NumCasts == 0 && f.Native.MenphinaCount(name) == 0 && !f.Native.Casts.Any(),
                "Menphina ordinary Finish deletes only AOE, not Effect count");
            f.Effect(202, rule.Actions[0]);
            Check(source.NumCasts == 1 && f.Native.MenphinaCount(name) == 1, "Menphina real Effect drives state condition");
            ActivateMenphinaSource(f, name); f.Compare();
            Check(f.Native.MenphinaCount(name) == 0, "Menphina simple reconstruction resets counter");
        }
    }

    private static void MenphinaColdCustomEvents()
    {
        using var f = MenphinaFixture(); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(31687), Dead = true });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(31711, point: f.Center + Vector3.UnitX) });
        f.Frame(.1);
        ActivateMenphinaSource(f, "WinterHalo"); f.Compare();
        Check(f.Native.MenphinaHalo.Aoes.Single().Origin == f.Center + Vector3.UnitX,
            "Menphina Halo cold actor iteration last Start wins");
        ActivateMenphinaSource(f, "MidnightFrostWaxingClaw");
        f.Change(20, a => a with { Cast = f.Spell(31693, .2), Dead = true });
        f.Change(21, a => a with { Cast = f.Spell(31713, .2) }); f.Frame(.2);
        Check(f.Native.MenphinaFrost.Aoes.Count == 2, "Menphina dead NPC cast remains valid input");
        f.Effect(.3, 31713);
        Check(f.Native.MenphinaFrost.Aoes.Count == 2 && f.Native.MenphinaFrost.NumCasts == 0,
            "Menphina Frost Effect cannot replace ordinary Finish");
        f.Change(20, a => a with { Cast = null }); f.Frame(.4);
        Check(f.Native.MenphinaFrost.Aoes.Count == 0 && f.Native.MenphinaFrost.NumCasts == 1,
            "Menphina first ordinary Finish clears cross-caster Frost list");
    }

    private static void MenphinaPillarEvents()
    {
        using var f = MenphinaFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(70, 0x3E79, f.Center)); f.Frame(.1);
        ActivateMenphinaSource(f, "CeremonialPillar");
        var first = f.Native.MenphinaPillars.Single();
        f.Actors.Add(Cll1Fixture.Actor(71, 0x3E79, f.Center)); f.Frame(.2);
        ActivateMenphinaSource(f, "CeremonialPillar"); f.Compare();
        Check(f.Native.MenphinaPillars.Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 70, 71 })
            && ReferenceEquals(first, f.Native.MenphinaPillars[0]), "Menphina Pillar original lazy list survives component recreation");
        Check(f.Native.TargetPriority(first.Actor) == 0, "Menphina Adds zero priority");
        f.Change(70, a => a with { Dead = true }); f.Change(71, a => a with { Targetable = false }); f.Frame(.3);
        Check(!f.Native.MenphinaActivePillars.Any(), "Menphina active Pillars use targetable and alive");
        f.Actors.RemoveAll(a => a.Id == 70); f.Frame(.4);
        f.Actors.Add(Cll1Fixture.Actor(70, 0x3E79, f.Center)); f.Frame(.5);
        Check(f.Native.MenphinaPillars.Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 71, 70 })
            && !ReferenceEquals(first, f.Native.MenphinaPillars[1]), "Menphina removed and recreated Pillar appends new generation");
    }

    private static void MenphinaStackSpreadEvents()
    {
        foreach (var name in new[] { "KeenMoonbeam", "MoonsetRays" })
        {
            using var f = MenphinaFixture(); f.Frame(0);
            var rule = MenphinaCatalog.Definition.Rules.Single(r => r.Component == name);
            f.Party.Add(new(63, "", 163));
            f.Actors.Add(Cll1Fixture.Actor(163, 0, f.Center) with { Kind = 1, SubKind = 4 });
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], .1, target: 163) });
            f.Frame(.1);
            var source = (CastStackSpread)ActivateMenphinaSource(f, name); f.Compare();
            Check(f.Native.Casts.Single().Target!.Actor.Id == 163 && f.Native.Party.Length == 9,
                "Menphina actual high-slot cold target resolved");
            f.Effect(.2, rule.Actions[0]);
            Check(f.Native.Casts.Count == 1, "Menphina Stack Spread Effect never consumes ordinary Finish list");
            f.Change(163, a => a with { Dead = true }); f.Frame(.3);
            Check(source.Active && f.Native.Casts.Count == 1, "Menphina dead target preserves raw active list");
            var finish = NaldthalSpell(rule.Actions[0]); finish.TargetID = 999;
            source.OnCastFinished(f.Session.World.Actors.Find(20)!, finish);
            f.Native.Finish(f.Native.Actors[20], f.Spell(rule.Actions[0], target: 999)); f.Compare();
            Check(f.Native.Casts.Count == 1, "Menphina unmatched Finish keeps Stack Spread raw entry");
            finish.TargetID = 163;
            source.OnCastFinished(f.Source!.PrimaryActor, finish);
            f.Native.Finish(f.Native.Primary!, f.Spell(rule.Actions[0], target: 163)); f.Compare();
            Check(!source.Active && f.Native.Casts.Count == 0
                && (name == "MoonsetRays" ? source.NumFinishedStacks : source.NumFinishedSpreads) == 1,
                "Menphina cross-caster matching target ordinary Finish consumes exactly once");
        }
    }

    private static void MenphinaNormalTimeline()
    {
        using var f = MenphinaFixture(); f.Frame(0);
        foreach (var id in new ulong[] { 21, 22 }) f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center));
        double time = 0;
        double Next() => time += .1;
        void Compare() { f.Compare(); CompareMenphinaTimeline(f); }
        void Cast(ulong id, uint action, ulong target = 100)
        {
            var at = Next();
            f.Change(id, a => a with { Cast = action == 0 ? null : f.Spell(action, at, target: target) });
            f.Frame(at); Compare();
        }
        void Effect(uint action)
        {
            var at = Next();
            f.Frame(at, packet: new MechanicEventActionEffect(20, 1, action, 100, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action, 100));
            Compare();
        }
        for (var guard = 0; guard < 350 && f.Native.MenphinaTimeline!.StateId != 0xFF0000; ++guard)
        {
            var state = f.Source!.StateMachine.ActiveState!;
            var group = state.ID >> 16; var low = state.ID & 0xFFFF;
            if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                var action = group switch
                {
                    0 or 0x12 or 0x1C => group == 0 ? 31738u : 31739u,
                    1 => low == 0 ? 31672u : 31675u,
                    2 => 31691u,
                    3 or 0x1A or 0x1D => group == 3 ? 31735u : 31736u,
                    4 => low == 0 ? 31733u : low == 0x10 ? 31688u : 31686u,
                    5 => low == 0 ? 31673u : low == 0x10 ? 31675u : 31691u,
                    6 => 31420u,
                    0x10 => 31703u,
                    0x11 => low == 0 ? 31714u : 31716u,
                    0x13 or 0x1E => low == 0 ? 31731u : 31703u,
                    0x14 => low == 0 ? 31726u : low == 0x10 ? 31725u : low == 0x30 ? 31714u : 31720u,
                    0x15 or 0x19 => 33017u,
                    0x16 or 0x1B => low == 0 ? 31683u : low == 0x10 ? 31685u : 31695u,
                    0x17 => low == 0 ? 31402u : 31707u,
                    0x18 => low == 0 ? 31682u : low == 0x10 ? 31685u : low == 0x30 ? 31715u : 32522u,
                    _ => throw new InvalidOperationException($"Unhandled Menphina CastStart {state.ID:X}"),
                };
                Cast(1, action);
            }
            else if (state.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                var bossAction = f.Actors.Single(a => a.Id == 1).Cast?.ActionId;
                if (f.Native.MenphinaHas(MENPHINA_TEST_FROST) && f.Native.MenphinaFrost.Aoes.Count == 0)
                    Cast(21, 31713);
                if (f.Native.MenphinaHas("WinterHalo") && f.Native.MenphinaHalo.Aoes.Length == 0)
                    Cast(22, 31711);
                if (bossAction is 31733 or 31402) Cast(22, 31734);
                if (bossAction == 31688) Cast(20, 31690);
                if (bossAction == 33017) Cast(20, 33018);
                if (f.Native.MenphinaHas("LunarKiss"))
                {
                    var at = Next();
                    f.Frame(at, packet: new MechanicEventIcon(412, 107, 100), native: () => f.Region.Icon(100, 412, 107));
                    Compare();
                }
                Cast(1, 0);
            }
            else if (group is 0 or 0x12 or 0x1C) Effect(31740);
            else if (group is 3 or 0x1A or 0x1D) Effect(31737);
            else if (group == 6)
            {
                if (low == 0x10)
                {
                    f.Actors.Add(Cll1Fixture.Actor(70, 0x3E79, f.Center));
                    f.Frame(Next()); Compare();
                    Cast(20, 32870);
                    Cast(21, 31732);
                }
                else if (low == 0x100)
                {
                    Cast(20, 0); Cast(21, 0);
                    f.Change(70, a => a with { Dead = true }); f.Frame(Next()); Compare();
                }
                else if (low == 0x110) Effect(32868);
                else { f.Change(1, a => a with { Targetable = true }); f.Frame(Next()); Compare(); }
            }
            else if (group is 1 or 0x18 && low is 0x20 or 0x21 or 0x50)
            {
                if (low == 0x20) Cast(20, 31676);
                else { Cast(20, 0); Effect(31676); }
            }
            else if (group is 5 or 0x16 or 0x1B && low is 0x20 or 0x21 or 0x22 or 0x31 or 0x40 or 0x60)
            {
                if (low == 0x20) Cast(20, 31677);
                else if (low is 0x21 or 0x40) { Cast(20, 0); Effect(31677); }
                else { Cast(20, 31678); Cast(20, 0); Effect(31678); }
            }
            else if (group == 4 && low is 0x20 or 0x21 or 0x22) Effect(31690);
            else if (group is 0x13 or 0x1E && low is 2 or 0x11)
            {
                if (low == 2) Cast(20, 31732);
                else { Cast(21, 31713); Cast(20, 0); }
            }
            else if (group == 0x14 && low is 2 or 0x20)
            {
                if (low == 2) Cast(20, 31727);
                else { Cast(20, 0); Effect(31727); }
            }
            else if (f.Native.MenphinaHas("WinterHalo") && (group == 4 || group == 0x14))
            {
                Cast(22, 0);
            }
            else if (f.Native.MenphinaHas(MENPHINA_TEST_FROST))
            {
                // Ordinary Finish, not Effect, clears the shared cleave list.
                if (f.Actors.Single(a => a.Id == 21).Cast == null) Cast(21, 31713);
                Cast(21, 0);
                if (f.Actors.Single(a => a.Id == 22).Cast != null) Cast(22, 0);
            }
            else throw new InvalidOperationException($"Unhandled Menphina condition {state.ID:X}");
        }
        Check(f.Native.MenphinaTimeline!.StateId == 0xFF0000 && f.Native.MenphinaTimeline.Diagnostics.Count == 0
            && !f.Native.ActiveRules.Any(), "Menphina complete normal path reaches permanent source tail without overdue");
    }

    private const string MENPHINA_TEST_FROST = "MidnightFrostWaxingClaw";
}
