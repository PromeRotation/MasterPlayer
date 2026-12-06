using System.Collections;
using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.SafeZone;
using NaldthalModule = BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal;
using static BossMod.BossComponent;

internal static partial class BozjaRegression
{
    private static void RunNaldthalPrimitives(Action<string, Action> run)
    {
        run("Naldthal source Heat real fake ordered append any matching Finish clear and Effect only count", NaldthalHeatEvents);
        run("Naldthal source Pit original duplicate targets real flag cross action source first Finish and empty clear", NaldthalPitEvents);
        foreach (var tetherFirst in new[] { false, true })
            run($"Naldthal source Flux pair order={tetherFirst} live original tether snapshot correction tolerance count reset", () => NaldthalFluxEvents(tetherFirst));
        run("Naldthal source Flux retained tether moves before same ID replacement unmatched overwrite and reset", NaldthalFluxInterleaving);
        foreach (var position in new[] { new Vector3(750, 0, -750), new Vector3(750, 0, -732),
            new Vector3(750, 0, -720), new Vector3(768.137f, 0, -743.731f) })
            run($"Naldthal source Exaflares {position} two directions first rest matching cache raw clock and full drain", () => NaldthalExaflareEvents(position));
    }

    private static BossComponent NaldthalComponent(BossModule module, string name)
        => (BossComponent)Activator.CreateInstance(typeof(NaldthalModule).Assembly.GetType(typeof(NaldthalModule).Namespace + "." + name, true)!,
            BYREGOT_FLAGS, null, [module], null)!;

    private static ActorCastInfo NaldthalSpell(uint action, Vector3 location = default, float rotation = 0)
        => new() { Action = new(ActionType.Spell, action), Location = location, Rotation = new(rotation) };

    private static void NaldthalHeatEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)NaldthalComponent(module, "HeatAboveFlamesBelow");
        var native = new NaldthalHeat();
        var caster = f.Session.World.Actors.Find(20)!;
        foreach (var action in new uint[] { 29606, 29609, 29607, 29608, 29609 })
        {
            var cast = NaldthalSpell(action, new(750.137f, 50, -749.731f), .731f);
            source.OnCastStarted(caster, cast); native.Start(action, cast.LocXZ.ToVec3(), cast.Rotation.Rad, module.CastFinishAt(cast));
            CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        }
        Check(native.Aoes.Count == 3, "Naldthal Heat only real actions append; no fake hazard");
        source.OnEventCast(caster, new(new(ActionType.Spell, 29607), 0, 0, 0, default, 0, 0, default)); native.Effect(29607);
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        Check(source.NumCasts == native.NumCasts && native.NumCasts == 1, "Naldthal Heat actual Effect only increments");
        f.Frame(100, compare: false);
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        source.OnCastFinished(f.Viewer, NaldthalSpell(29606)); native.Finish(29606);
        Check(native.Aoes.Count == 3, "Naldthal Heat fake Finish preserves both shapes");
        source.OnCastFinished(f.Viewer, NaldthalSpell(29609)); native.Finish(29609);
        CompareFalseIdolVisible(source, native.Aoes, f.Viewer);
        Check(native.Aoes.Count == 0 && native.NumCasts == 1, "Naldthal Heat other caster real Finish clears entire shared list without count");
        source.OnEventCast(caster, new(new(ActionType.Spell, 29609), 0, 0, 0, default, 0, 0, default)); native.Effect(29609);
        Check(source.NumCasts == native.NumCasts && native.NumCasts == 2, "Naldthal Heat empty Effect counts");
        native.Clear(); Check(native.Aoes.Count == 0 && native.NumCasts == 0, "Naldthal Heat reset");
    }

    private static void NaldthalPitEvents()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (GenericAOEs)NaldthalComponent(module, "DeepestPit");
        var native = new NaldthalDeepestPit();
        var caster = f.Session.World.Actors.Find(20)!;
        var target = new BozjaActor(f.Actors.Single(a => a.Id == f.Viewer.InstanceID));
        void Compare()
        {
            CompareFalseIdolVisible(source, native.Entries.Select(e => e.Aoe).ToArray(), f.Viewer);
            var expectedTargets = ((IEnumerable)source.GetType().GetField("_targets", BYREGOT_FLAGS)!.GetValue(source)!).Cast<Actor>().ToArray();
            Check(expectedTargets.Length == native.Targets.Count && expectedTargets.All(a => a.InstanceID == target.Actor.Id),
                "Naldthal Pit ordered duplicate targets retained");
            uint color = 0;
            Check((source.CalcPriority(0, f.Viewer, 0, f.Viewer, ref color) == PlayerPriority.Danger) == native.IsDanger(target),
                "Naldthal Pit real-only original target priority");
        }
        foreach (var icon in new uint[] { 340, 340, 999 })
        {
            source.OnEventIcon(f.Viewer, icon, 999); native.Icon(target, icon); Compare();
        }
        Check(native.Targets.Count == 2 && !native.IsDanger(target), "Naldthal Pit duplicate pre-real Icons use actor not targetID");
        var replacement = new BozjaActor(target.Actor);
        Check(!native.IsDanger(replacement), "Naldthal Pit same ID distinct original reference");
        foreach (var action in new uint[] { 29611, 29610, 29639, 29640, 29639 })
        {
            var cast = NaldthalSpell(action, new(750.137f, 0, -749.731f));
            source.OnCastStarted(caster, cast); native.Start(caster.InstanceID, action, cast.LocXZ.ToVec3(), module.CastFinishAt(cast)); Compare();
        }
        Check(native.Real && native.Active && native.Entries.Count == 3 && !native.IsDanger(replacement), "Naldthal Pit real flag and no ID rebind");
        source.OnCastFinished(f.Viewer, NaldthalSpell(29640)); native.Finish(f.Viewer.InstanceID, 29640); Compare();
        Check(native.Entries.Count == 3, "Naldthal Pit foreign caster Finish cannot consume");
        for (var i = 0; i < 3; ++i)
        {
            source.OnCastFinished(caster, NaldthalSpell(29640)); native.Finish(caster.InstanceID, 29640); Compare();
        }
        Check(!native.Active && native.Real && native.Targets.Count == 0, "Naldthal Pit clears targets only when queue empty and keeps real flag");
        source.OnEventIcon(f.Viewer, 340, 0); native.Icon(target, 340); Compare();
        source.OnCastFinished(f.Viewer, NaldthalSpell(29639)); native.Finish(f.Viewer.InstanceID, 29639); Compare();
        Check(native.Targets.Count == 0, "Naldthal Pit unmatched Finish on empty queue still clears Icon targets");
        native.Clear(); Check(!native.Real && !native.Active, "Naldthal Pit reset");
    }

    private static void NaldthalFluxEvents(bool tetherFirst)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = NaldthalComponent(module, "FortuneFluxOrder");
        var native = new NaldthalFortuneFlux();
        var actor = f.Session.World.Actors.Find(20)!;
        var original = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        void Compare()
        {
            var values = ((IEnumerable)source.GetType().GetField("Mechanics")!.GetValue(source)!).Cast<object>().ToArray();
            Check(values.Length == native.Mechanics.Count, "Naldthal Flux list length");
            for (var i = 0; i < values.Length; ++i)
            {
                var value = values[i]; var type = value.GetType(); var actual = native.Mechanics[i];
                Check(((WPos)type.GetField("Item1")!.GetValue(value)!).ToVec3() == actual.Origin
                    && type.GetField("Item2")!.GetValue(value)!.ToString() == actual.Mechanic.ToString()
                    && (DateTime)type.GetField("Item3")!.GetValue(value)! == actual.Activation
                    && ((Angle)type.GetField("Item4")!.GetValue(value)!).Rad == actual.Rotation,
                    "Naldthal Flux original snapshot and raw corrected fields " + i);
            }
            Check((int)source.GetType().GetField("NumComplete")!.GetValue(source)! == native.NumComplete, "Naldthal Flux ordinary Finish count");
            var hints = new GlobalHints(); source.AddGlobalHints(hints);
            Check(hints.SequenceEqual(native.Order() is { } order ? new[] { order } : []), "Naldthal Flux ordered global hint");
        }
        void Start(uint action, Vector3 location)
        {
            var cast = NaldthalSpell(action, location);
            source.OnCastStarted(actor, cast); native.Start(action, location, module.CastFinishAt(cast), f.Session.World.CurrentTime); Compare();
        }
        void Tether(uint id = 12)
        {
            source.OnTethered(actor, new(id, 999)); native.Tether(original, id, f.Session.World.CurrentTime); Compare();
        }
        Start(29749, default); Check(native.Mechanics.Count == 0 && native.Diagnostics.Count == 1, "Naldthal Flux unknown third order diagnoses without materializing");
        Tether(999);
        for (var i = 0; i < 3; ++i)
        {
            f.Frame(i + 1, compare: false);
            actor.PosRot = new(new Vector3(749.137f + i, 0, -748.731f), .731f + i);
            original.Actor = original.Actor with { Position = actor.Position.ToVec3(), Rotation = actor.Rotation.Rad };
            if (tetherFirst) Tether();
            Start(i == 1 ? 29577u : 28946u, default);
            if (!tetherFirst) Tether();
            Compare();
        }
        Check(native.Mechanics.Count == 3 && native.Mechanics.All(m => m.Activation == START.AddSeconds(101d)),
            "Naldthal Flux all provisional clocks use first successful pair plus100d");
        var before = native.Mechanics[0];
        Start(29744, before.Origin + new Vector3(.5f, 0, -.5f));
        Check(native.Mechanics[0].Origin == before.Origin && native.Mechanics[0].Rotation == before.Rotation,
            "Naldthal Flux inclusive .5 tolerance keeps original point and angle while correcting mechanic");
        var moved = before.Origin + new Vector3(.51f, 0, 0);
        Start(29746, moved);
        Check(native.Mechanics[0].Origin == moved && native.Diagnostics.Count == 5,
            "Naldthal Flux out-of-tolerance source corrected and duplicate Start diagnosed");
        foreach (var action in new uint[] { 999, 29749, 29749, 29744, 29745 })
        {
            source.OnCastFinished(f.Viewer, NaldthalSpell(action)); native.Finish(action); Compare();
        }
        Check(native.NumComplete == 4 && native.Order() == null && native.Mechanics.Count == 3,
            "Naldthal Flux Finish can overrun list without removing entries");
        native.Clear(); Check(native.Mechanics.Count == 0 && native.NumComplete == 0 && native.Diagnostics.Count == 0, "Naldthal Flux reset releases retained actors");
    }

    private static void NaldthalExaflareEvents(Vector3 position)
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = (Exaflare)NaldthalComponent(module, "OnceAboveEverBelow");
        var native = new NaldthalExaflares();
        var actor = f.Session.World.Actors.Find(20)!;
        var original = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        var rule = new BozjaRule("OnceAboveEverBelow", [29634, 29637, 29635, 29638], BozjaRuleKind.Exaflare, new CircleTemplate(6));
        long serial = 0;
        void Compare()
        {
            source.Update(); native.Update(f.Session.World.CurrentTime, ref serial);
            Check(source.Lines.Count == native.Lines.Count && source.NumCasts == native.NumCasts, "Naldthal exaflare line count and actual Effect count");
            for (var i = 0; i < source.Lines.Count; ++i)
            {
                var e = source.Lines[i]; var a = native.Lines[i];
                Check(e.Next.ToVec3() == a.Cast.Origin && e.Advance.ToVec3() == a.Advance
                    && e.NextExplosion == a.Cast.Activation && e.TimeToMove == a.Interval
                    && e.ExplosionsLeft == a.Left && e.MaxShownExplosions == a.MaxShown,
                    "Naldthal exaflare raw line state " + i);
            }
            var expected = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(expected.Length == native.Aoes.Count, "Naldthal exaflare ordered visible length");
            Check(native.Aoes.Select(a => a.Cast.Generation).Distinct().Count() == native.Aoes.Count,
                "Naldthal exaflare distinct forward backward and future publication identities");
            for (var i = 0; i < expected.Length; ++i)
            {
                var e = expected[i]; var a = native.Aoes[i];
                Check(e.Origin.ToVec3() == a.Cast.Origin && e.Rotation.Rad == a.Cast.Rotation
                    && e.Activation == a.Cast.Activation && e.Risky == a.Risky
                    && e.Color == (a.Danger ? Colors.Danger : Colors.AOE),
                    $"Naldthal exaflare visible {i}: expected {e.Origin}/{e.Activation:O}/{e.Color:X} actual {a.Cast.Origin}/{a.Cast.Activation:O}/{a.Danger}");
                for (var x = e.Origin.X - 7; x < e.Origin.X + 7; x += .713f)
                    for (var z = e.Origin.Z - 7; z < e.Origin.Z + 7; z += .731f)
                        Check(e.Check(new(x, z)) == a.Cast.Contains(new(x, 0, z)), "Naldthal exaflare raw circle check");
            }
        }
        actor.PosRot = new(position, .731f);
        foreach (var action in new uint[] { 29636, 29634, 29637 })
        {
            var spell = NaldthalSpell(action, position + Vector3.UnitX * 2, .731f);
            source.OnCastStarted(actor, spell);
            native.Start(new(++serial, rule, original, spell.LocXZ.ToVec3(), spell.Rotation.Rad, module.CastFinishAt(spell)) { Action = action },
                actor.Position.ToVec3(), module.Arena.Center.ToVec3(), ref serial);
            Compare();
        }
        Check(native.Lines.Count == 4, "Naldthal exaflare both real Start actions append two lines, fake ignored");
        // Clock-only queries must not advance the cached future clock.
        f.Frame(100, compare: false); Compare();
        void Effect(uint action, Vector3 point, float rotation)
        {
            actor.PosRot = new(point, rotation);
            source.OnEventCast(actor, new(new(ActionType.Spell, action), 0, 0, 0, default, 0, 0, default));
            native.Effect(action, point, rotation, f.Session.World.CurrentTime); Compare();
        }
        Effect(29634, position, .731f);
        Effect(29637, position, .731f);
        var guard = 0;
        while (source.Lines.Count != 0 && ++guard < 30)
        {
            var line = source.Lines[0];
            var direction = Angle.FromDirection(line.Advance);
            Effect(29635, line.Next.ToVec3(), direction.Rad);
        }
        Check(guard < 30 && native.Lines.Count == 0, "Naldthal exaflare full first and rest drain");
        Effect(29638, position, .731f);
        Check(native.Diagnostics.Count == 1 && source.NumCasts == native.NumCasts, "Naldthal unmatched rest still counts and diagnoses");
        native.Clear(); Check(native.Aoes.Count == 0 && native.NumCasts == 0 && native.Diagnostics.Count == 0, "Naldthal exaflare reset");
    }

    private static void NaldthalFluxInterleaving()
    {
        using var f = AegisOracleFixture(); f.Frame(0);
        using var module = new NaldthalModule(f.Session.World, f.Session.World.Actors.Find(1)!);
        var source = NaldthalComponent(module, "FortuneFluxOrder");
        var native = new NaldthalFortuneFlux();
        var actor = f.Session.World.Actors.Find(20)!;
        var original = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        void Tether(Actor sourceActor, BozjaActor nativeActor)
        {
            source.OnTethered(sourceActor, new(12, 999));
            native.Tether(nativeActor, 12, f.Session.World.CurrentTime);
        }
        void Start(uint action)
        {
            var cast = NaldthalSpell(action);
            source.OnCastStarted(f.Viewer, cast);
            native.Start(action, default, module.CastFinishAt(cast), f.Session.World.CurrentTime);
        }
        void Compare()
        {
            var entries = ((IEnumerable)source.GetType().GetField("Mechanics")!.GetValue(source)!).Cast<object>().ToArray();
            Check(entries.Length == native.Mechanics.Count, "Naldthal Flux interleaved count");
            for (var i = 0; i < entries.Length; ++i)
            {
                var entry = entries[i]; var type = entry.GetType(); var actual = native.Mechanics[i];
                Check(((WPos)type.GetField("Item1")!.GetValue(entry)!).ToVec3() == actual.Origin
                    && type.GetField("Item2")!.GetValue(entry)!.ToString() == actual.Mechanic.ToString()
                    && (DateTime)type.GetField("Item3")!.GetValue(entry)! == actual.Activation
                    && ((Angle)type.GetField("Item4")!.GetValue(entry)!).Rad == actual.Rotation,
                    "Naldthal Flux interleaved original fields");
            }
        }
        Tether(actor, original);
        var oldPosition = new Vector3(751.137f, 0, -749.731f);
        f.Change(20, a => a with { Position = oldPosition, Rotation = -.731f }); f.Frame(1, compare: false);
        original.Actor = original.Actor with { Position = oldPosition, Rotation = -.731f };
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(2, compare: false);
        f.Actors.Add(Cll1Fixture.Actor(20, 0x233C, oldPosition + Vector3.UnitX * 20)); f.Frame(3, compare: false);
        Check(!ReferenceEquals(actor, f.Session.World.Actors.Find(20)), "Naldthal Flux actual Feed replaced original source generation");
        Start(28946); Compare();
        Check(native.Mechanics.Single().Origin == oldPosition && native.Mechanics.Single().Rotation == -.731f,
            "Naldthal Flux uses retained old Actor last pose rather than new lookup");
        var replacement = new BozjaActor(f.Actors.Single(a => a.Id == 20));
        Tether(actor, original); Tether(f.Session.World.Actors.Find(20)!, replacement); Start(28945); Compare();
        Check(native.Mechanics[1].Origin == replacement.Actor.Position, "Naldthal Flux unpaired later Tether replaces earlier source");
        Start(28946); Start(28945); Tether(f.Viewer, new BozjaActor(f.Actors.Single(a => a.Id == 100))); Compare();
        Check(native.Mechanics[2].Mechanic == NaldthalFluxMechanic.Knockback, "Naldthal Flux unpaired later Start replaces earlier mechanic");
        foreach (var tetherOnly in new[] { true, false })
        {
            source = NaldthalComponent(module, "FortuneFluxOrder"); native = new();
            if (tetherOnly) Tether(actor, original); else Start(28946);
            // Source ResetComp constructs a new instance; Clear must discard
            // either retained half before the next component instance starts.
            source = NaldthalComponent(module, "FortuneFluxOrder"); native.Clear();
            if (tetherOnly) Start(28946); else Tether(actor, original);
            Compare();
            Check(native.Mechanics.Count == 0, "Naldthal Flux Reset releases unpaired original references and mechanic");
        }
    }
}
