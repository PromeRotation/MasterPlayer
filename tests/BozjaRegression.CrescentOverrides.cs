using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunCrescentOverrides(Action<string, Action> run)
    {
        run("Crescent CE overrides source three actual arena predicates", CrescentOverrideArenas);
        run("Crescent CE overrides source cold Created status physical59 and no invented Icon", CrescentOverrideCold);
        run("Crescent CE overrides source Lightning fifth sort equal clocks strict prefix", CrescentLightningOrdering);
        run("Crescent CE overrides source Noise reciprocal float quantization boundary", CrescentNoiseQuantization);
        foreach (var definition in CrescentOverrideCatalog.Definitions)
            run($"Crescent CE overrides source {definition.Key} complete custom and standard instance stream",
                () => CrescentOverrideStream(definition));
    }

    private static void CrescentOverrideArenas()
    {
        foreach (var definition in CrescentOverrideCatalog.Definitions)
        {
            using var f = CrescentCEFixture(definition);
            f.Frame(0);
            for (var x = f.Center.X - 31; x < f.Center.X + 31; x += .419f)
                for (var z = f.Center.Z - 31; z < f.Center.Z + 31; z += .431f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        definition.Key + " actual arena predicate");
        }
    }

    private static void CrescentOverrideCold()
    {
        foreach (var definition in CrescentOverrideCatalog.Definitions)
        {
            using var f = CrescentCEFixture(definition, false);
            if (definition.Key == "CE104NoiseComplaint")
                f.Change(20, a => a with { Statuses = [new(2193, 0x350, 1, START.AddSeconds(40)) { SlotIndex = 59 }] });
            if (definition.Key == "CE105CrawlingDeath")
                foreach (var (id, oid) in new[] { (30UL, 0x46C6u), (31UL, 0x46C7u), (32UL, 0x46C8u) })
                    f.Actors.Add(Cll1Fixture.Actor(id, oid, f.Center + Vector3.UnitX * (id - 28)));
            if (definition.Key == "CE107Unbridled")
                f.Actors.Add(Cll1Fixture.Actor(30, 0x1EBD5C, f.Center));
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
            if (definition.Key == "CE104NoiseComplaint")
            {
                Check(f.Native.CrescentNoise.Cardinal == true && f.Native.CrescentNoise.Birds.Count == 0,
                    "Noise cold status slot59 without invented historic Icon");
                f.Change(20, a => a with { Statuses = [] }); f.Frame(1.1);
                Check(f.Native.CrescentNoise.Cardinal == null, "Noise real status Lose");
            }
            if (definition.Key == "CE105CrawlingDeath")
                Check(f.Native.CrescentClaws.Clawmarks.Pending.Count == 3, "Clawmarks cold actor order creates three waves");
            if (definition.Key == "CE107Unbridled")
                Check(f.Native.SampleRadius == 25, "ArenaChange cold actual deathwall changes arena");
        }
    }

    private static void CrescentLightningOrdering()
    {
        using var f = CrescentCEFixture(CrescentOverrideCatalog.Definitions[0]);
        f.Frame(0);
        for (var i = 0; i < 7; ++i)
        {
            var id = (ulong)(30 + i);
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233C, f.Center) with
            {
                Cast = f.Spell(i % 2 == 0 ? 41186u : 41187u, 1, total: i < 4 ? 7 : 2),
            });
        }
        f.Frame(1);
        Check(f.Native.CrescentNoise.Lightning.Pending.Count == 7, "Lightning all instances retained");
        f.Frame(40);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(41);
        Check(f.Native.CrescentNoise.Lightning.Pending.Count == 6,
            "Lightning destroyed casting actor Finish consumes by ID after sorting");
    }

    private static void CrescentNoiseQuantization()
    {
        using var f = CrescentCEFixture(CrescentOverrideCatalog.Definitions[0]);
        var bird = new Vector3(441.0664367675781f, 0, -366.8937683105469f);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x469F, bird));
        f.Change(20, a => a with { Statuses = [new(2193, 0x350, 1, START.AddSeconds(40)) { SlotIndex = 59 }] });
        f.Frame(0);
        f.Frame(.1, packet: new MechanicEventIcon(578, 101, 30),
            native: () => f.Region.Icon(30, 578, 101));
        var delta = bird - new Vector3(461, 0, -363);
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        var sourceDestination = (new WPos(bird.X, bird.Z) - 6f * new WDir(delta.X, delta.Z).Normalized()).Quantized();
        var dividedDestination = MasterPlayer.Mechanics.Dungeons.DungeonEncounter.QuantizedDungeonPosition(bird - 6f * (delta / length));
        Check(sourceDestination.ToVec3() != dividedDestination,
            "C# actual per-axis division counterexample must differ from source reciprocal arithmetic");
        Check(f.Native.CrescentNoise.Rushes[2].Origin == sourceDestination.ToVec3(),
            "Noise exact cone destination follows source reciprocal arithmetic");
        Check(f.Native.CrescentNoise.Rushes[1].Origin == sourceDestination.Quantized().ToVec3(),
            "Noise Circle preserves second source Quantized call");
    }

    private static void CrescentOverrideStream(BozjaDefinition definition)
    {
        using var f = CrescentCEFixture(definition);
        f.Frame(0);
        var time = .1d;
        void Cast(uint action, ulong actor = 20, float total = 7)
        {
            f.Change(actor, a => a with { Cast = f.Spell(action, time, total: total, target: 101) });
            f.Frame(time); time += .1d;
        }
        void Finish(ulong actor = 20)
        {
            f.Change(actor, a => a with { Cast = null }); f.Frame(time); time += .1d;
        }
        void Effect(uint action, ulong target = 0)
        {
            f.Frame(time, packet: new MechanicEventActionEffect(20, 1, action, target, 0, default, 0, 0, 0, []),
                native: () => f.Region.Effect(20, action, target));
            time += .1d;
        }
        void Animation(ulong actor)
        {
            f.Frame(time, packet: new MechanicEventEObjAnimation(actor, 0x10, 0x20),
                native: () => f.Region.EAnim(actor, 0x00100020));
            time += .1d;
        }
        void Icon(ulong actor)
        {
            f.Frame(time, packet: new MechanicEventIcon(578, 101, actor),
                native: () => f.Region.Icon(actor, 578, 101));
            time += .1d;
        }
        foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide
            or BozjaRuleKind.Tankbuster or BozjaRuleKind.DelayedTankbuster))
            foreach (var action in rule.Actions)
            {
                Cast(action);
                Finish();
                if (rule.Kind == BozjaRuleKind.DelayedTankbuster)
                {
                    Check(f.Native.DelayedHits.Count == 1, "Squash Finish cannot consume delayable damage");
                    Effect(action, 101);
                    Check(f.Native.DelayedHits.Count == 0, "Squash MainTarget Effect consumes stored target");
                }
            }
        if (f.Native.IsNoiseComplaint)
        {
            foreach (var action in new[] { 41186u, 41187u, 41184u, 41188u })
            { Cast(action); Finish(); }
            Effect(41190);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x469F, f.Center + new Vector3(17, 0, 9)));
            f.Frame(time); time += .1;
            Icon(30);
            Check(f.Native.CrescentNoise.Rushes.Count == 0, "Bird Icon waits for direction status");
            f.Change(20, a => a with { Statuses = [new(2193, 0x351, 1, START.AddSeconds(80)) { SlotIndex = 59 }] });
            f.Frame(time); time += .1;
            Check(f.Native.CrescentNoise.Rushes.Count == 6, "Noise six locked predictions");
            var bird = f.Native.CrescentNoise.Birds[0];
            f.Change(30, a => a with { Position = a.Position + Vector3.UnitX * 5 }); f.Frame(time); time += .1;
            Effect(41178);
            Icon(30);
            Check(f.Native.CrescentNoise.ShowBait && f.Native.CrescentNoise.WeakGoal is { Weight: 5, Radius: 12 },
                "Noise second Icon exposes weight-five goal intent");
            var weak = f.Native.CrescentNoise.WeakGoal!.Value.Origin;
            f.Actors.RemoveAll(a => a.Id == 30); f.Frame(time); time += .1;
            f.Actors.Add(Cll1Fixture.Actor(30, 0x469F, f.Center - Vector3.UnitX * 19));
            f.Frame(time); time += .1;
            Check(ReferenceEquals(f.Native.CrescentNoise.Birds[0], bird)
                && f.Native.CrescentNoise.WeakGoal!.Value.Origin == weak, "Noise retains original bird generation");
            Cast(41179); Finish();
            for (var i = 0; i < 5; ++i) Effect(42984);
            for (var i = 0; i < 4; ++i) Effect(41178);
            Check(f.Native.CrescentNoise.NumCasts == 1, "Noise exactly fifth Rush wraps count to one");
            f.Change(20, a => a with { Statuses = [] }); f.Frame(time);
        }
        if (f.Native.IsCrawlingDeath)
        {
            Cast(41309); Finish();
            for (var i = 0; i < 4; ++i)
            {
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), (uint)(0x46C6 + i % 3),
                    f.Center + Vector3.UnitX * (i + 1)));
                f.Frame(time); time += .1;
            }
            Check(f.Native.CrescentClaws.Clawmarks.Pending.Count == 3, "Clawmarks ignores fourth OID wave");
            Cast(41324); Finish();
            Check(!f.Native.CrescentClaws.VisibleCrosshatch.Any()
                && f.Native.NavigationForHost(f.NativeViewer).Any(z => z.Key == "crescent/claws/near"),
                "Raw Clawmarks hides Crosshatch but not its independent near-center navigation");
            Cast(41310); Finish();
            Check(f.Native.CrescentClaws.Clawmarks.Pending.Count == 3, "New Clawmarks visual resets waves without clearing AOEs");
            for (var i = 0; i < 3; ++i) { Cast(41315, (ulong)(30 + i)); Finish((ulong)(30 + i)); }
            Check(f.Native.CrescentClaws.VisibleCrosshatch.Count() == 4, "Crosshatch promoted when raw Clawmarks emptied");
            for (var i = 0; i < 4; ++i) Effect(41325);
            foreach (var action in new[] { 41331u, 41323u, 41330u })
            {
                Cast(action); Finish();
                Effect(41325); Effect(41325);
                Check(f.Native.CrescentClaws.Crosshatch.All(a => a.Risky && !a.Danger),
                    "Crosshatch final pair becomes risky without a color rewrite");
                Effect(41325); Effect(41325);
            }
            f.Actors.Add(Cll1Fixture.Actor(40, 0x1EBCF0, f.Center)); f.Frame(time); time += .1;
            for (var i = 0; i < 4; ++i) Animation(40);
            Check(f.Native.CrescentClaws.Shadows.Count == 4, "Shadow retains hidden fourth animation");
            f.Frame(time + 40); time += 40.1d;
            for (var i = 0; i < 4; ++i) Effect(41327);
            Cast(41333); Finish(); Effect(41334);
        }
        if (f.Native.IsUnbridled)
        {
            Cast(30788); Finish();
            Check(f.Native.CrescentArenaWarning != null && f.Native.SampleRadius > 25,
                "Arena preview survives ordinary Finish");
            f.Actors.Add(Cll1Fixture.Actor(30, 0x1EBD5C, f.Center)); f.Frame(time); time += .1;
            Check(f.Native.CrescentArenaWarning == null && f.Native.SampleRadius == 25, "Only Created swaps arena");
            foreach (var action in new[] { 37323u, 30872u, 30873u, 37041u })
            { Cast(action); Finish(); }
            Cast(37804);
            Check(f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "HoppingMad") == 1,
                "Raw Outburst caster hides future hopping AOEs");
            Finish();
            foreach (var action in new[] { 37323u, 37807u, 30872u, 37805u, 30873u, 37806u, 37041u, 37807u })
                Effect(action);
            Check(f.Native.CrescentHops.Pending.Count == 0, "Hopping complete interleaved inserts and FIFO effects");
        }
    }
}
