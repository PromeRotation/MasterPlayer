using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunRidorana(Action<string, Action> run)
    {
        foreach (var definition in RidoranaCatalog.Definitions)
        {
            run($"Ridorana source {definition.Key} manifest client exact arena activation lifecycle", () => AlliancePilotManifest(definition));
            foreach (var rule in definition.Rules.Where(r => r.Component != "TimeEruption"))
                run($"Ridorana source {definition.Key} {rule.Component} hot cold duplicate watched Finish", () =>
                    AllianceStandard(definition, rule, rule.Actions.Single()));
            foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster))
                run($"Ridorana source {definition.Key} {rule.Component} original raw dynamic NPC clocks", () =>
                    AlliancePilotDamage(definition, rule));
            run($"Ridorana source {definition.Key} precombat enemies lazy OID groups filters generations exact clamp", () => RidoranaEnemies(definition));
        }
        var famfrit = RidoranaCatalog.Definitions[0];
        var kb = famfrit.Rules[0];
        run("Ridorana source Famfrit sequential wall radial endpoints no fabricated AI", () => AllianceKnockbackEndpoints(famfrit, kb));
        run("Ridorana source Famfrit immunity sixty real slots exact expiry cold Lose", () => AllianceKnockbackImmunity(famfrit, kb));
        run("Ridorana source Famfrit old Party slot callback same class overwrite", () => AllianceKnockbackSlots(famfrit, kb));
        run("Ridorana source Famfrit foreign same ID watched Finish only", () => AllianceKnockbackFinishIdentity(famfrit, kb));
        run("Ridorana source Belias unsorted strict prefix equality nine ten sort hidden unrelated Finish", RidoranaTimeWindow);
        run("Ridorana source Belias cold ten caster timewindow current casts no historical queue", RidoranaColdTimeWindow);
        run("Ridorana source Yiazmat Spread original high slot priority and no cast Effect no AOE", RidoranaSpread);
    }

    private static void RidoranaTimeWindow() => RidoranaTimeWindow(RidoranaCatalog.Definitions[1]);

    private static void RidoranaTimeWindow(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        var rule = definition.Rules.Single(r => r.Component == "TimeEruption");
        // Deliberately unsorted: an excluded second item hides a later early item
        // until the threshold sort, rather than independently filtering each item.
        var totals = new[] { 5f, 6f, 4f, 5.5f, 9f, 4f, 8f, 6f, 4f, 4f };
        for (var i = 0; i < totals.Length; ++i)
        {
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x18D6, f.Center + Vector3.UnitX * i)
                with { Cast = f.Spell(i % 2 == 0 ? rule.Actions[0] : rule.Actions[1], 1, totals[i]) });
            f.Frame(1);
            var source = (SimpleAOEGroupsByTimewindow)f.Source!.Components.Single(c => c.GetType().Name == "TimeEruption");
            var native = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule == rule).ToArray();
            var active = source.ActiveAOEs(0, f.Viewer).ToArray();
            Check(native.Select(a => a.Cast.Source.Actor.Id).SequenceEqual(active.Select(a => a.ActorID)),
                "Belias exact prefix identities including equal-clock RefSort");
            if (i == 2)
                Check(native.Length == 1 && f.Native.Casts.Count == 3, "Belias equality cutoff hides later earlier item before threshold");
            if (i == 7)
                Check(native.Length == 1, "Belias eight casters remain unsorted");
            if (i >= 8)
                Check(native.Length == (i == 8 ? 3 : 4), "Belias nine and ten casters sort at every subsequent insertion");
        }
        var hidden = f.Native.Casts.First(c => !f.Native.Visible().Any(a => a.Cast == c));
        var actor = f.Session.World.Actors.Find(hidden.Source.Actor.Id)!;
        foreach (var component in f.Source!.Components)
            component.OnCastFinished(actor, new ActorCastInfo { Action = new(ActionType.Spell, 999) });
        f.Native.Finish(hidden.Source, f.Spell(999)); f.Compare();
        Check(!f.Native.Casts.Contains(hidden), "Belias unrelated AID Finish consumes hidden caster ID first");
        f.Effect(2, rule.Actions[0]);
        Check(f.Native.Casts.Count == 9, "Belias Effect counts without clearing queue");
        f.Frame(1000);
        Check(f.Native.Casts.Count == 9, "Belias prediction timeout does not consume");
    }

    private static void RidoranaColdTimeWindow() => RidoranaColdTimeWindow(RidoranaCatalog.Definitions[1]);

    private static void RidoranaColdTimeWindow(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition);
        var rule = definition.Rules.Single(r => r.Component == "TimeEruption");
        for (var i = 0; i < 10; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x18D6, f.Center)
                with { Cast = f.Spell(i % 2 == 0 ? rule.Actions[0] : rule.Actions[1], total: i < 5 ? 8 : 5) });
        f.Frame(0);
        Check(!f.Native.Visible().Any(), "Belias inactive current casts do not publish");
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.Casts.Count == 10 && f.Native.Visible().Count() == 5,
            "Belias cold component replays current casts then threshold sort shows first five");
    }

    private static void RidoranaEnemies(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition); f.Frame(0);
        uint[] oids = definition.Key switch
        {
            "A22Belias" => [0x22A5],
            "A24Yiazmat" => [0x2254, 0x2257, 0x2255],
            "A23Construct7" => [0x22A3, 0x22A2, 0x2260],
            _ => [],
        };
        var id = 300UL;
        foreach (var oid in oids.Reverse())
            for (var i = 0; i < 2; ++i)
                f.Actors.Add(Cll1Fixture.Actor(id++, oid, f.Center + Vector3.UnitX * 40));
        f.Frame(1);
        if (oids.Length > 0)
        {
            // Churn before the first enemy query exercises dictionary cold
            // enumeration, which differs from globally sorting by birth.
            var removed = f.Actors.Single(a => a.Id == 300);
            f.Actors.Remove(removed); f.Frame(1.1);
            f.Actors.Add(removed); f.Frame(1.2);
        }
        void CompareEnemies()
        {
            var source = new[] { f.Source!.PrimaryActor }.Concat(oids.SelectMany(oid => f.Source.Enemies(oid)))
                .Where(a => !a.IsDestroyed && !a.IsDead && a.IsTargetable).Select(a => a.InstanceID);
            Check(f.Native.RidoranaDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(source),
                "Ridorana enemy override Primary then exact OID group and original birth order");
        }
        CompareEnemies();
        Check(!f.Native.Active && f.Native.HasRidoranaDrawing, "Ridorana loaded enemies draw before activation");
        if (oids.Length > 0)
        {
            var original = f.Actors.Single(a => a.Id == 300);
            f.Actors.Remove(original); f.Frame(1.21); f.Actors.Add(original); f.Frame(1.22);
            CompareEnemies();
        }
        f.Change(1, a => a with { InCombat = true }); f.Frame(1.3);
        CompareEnemies();
        for (var i = 0; i < 2048; ++i)
        {
            var angle = i * MathF.Tau / 2048;
            foreach (var radius in new[] { MathF.BitDecrement(30), 30f, MathF.BitIncrement(30), 40f })
            {
                var point = f.Center + new Vector3(MathF.Sin(angle) * radius, 0, MathF.Cos(angle) * radius);
                Check(f.Native.RidoranaMarkerPoint(point) == f.Source!.Arena.ClampToBounds(new(point.X, point.Z)).ToVec3(),
                    "Ridorana marker clamp exact source diagonal and adjacent boundary floats");
            }
        }
        if (oids.Length == 0) return;
        f.Change(300, a => a with { Dead = true }); f.Change(301, a => a with { Targetable = false }); f.Frame(2);
        CompareEnemies();
        var old = f.Actors.Single(a => a.Id == 300);
        f.Actors.Remove(old); f.Frame(3); f.Actors.Add(old with { Dead = false }); f.Frame(4);
        CompareEnemies();
        var clamped = f.Native.RidoranaMarkerPoint(f.Center + Vector3.UnitX * 40);
        Check(clamped == f.Center + Vector3.UnitX * 30, "Ridorana enemy MP point marker source wall clamp");
    }

    private static void RidoranaSpread()
    {
        using var f = new CastrumFixture(alliance: RidoranaCatalog.Definitions[2]); f.Frame(0);
        f.Party.Add(new(63, "", 300));
        f.Actors.Add(Cll1Fixture.Actor(300, 0, f.Center + Vector3.UnitX * 40) with { Kind = 1, SubKind = 4 });
        f.Frame(.1);
        f.Change(20, a => a with { Cast = f.Spell(11598, 1, target: 300) }); f.Frame(1);
        Check(f.Native.RidoranaDangerPlayers(f.NativeViewer).Single().Slot == 63, "Yiazmat spread original slot63 Danger");
        var old = f.Actors.Single(a => a.Id == 300); f.Actors.Remove(old); f.Frame(2); f.Actors.Add(old); f.Frame(3);
        Check(!f.Native.RidoranaDangerPlayers(f.NativeViewer).Any(), "Yiazmat same ID replacement cannot inherit old spread priority");
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        f.Effect(5, 11599);
        Check(!f.Native.Visible().Any(), "Yiazmat no-cast RakeLoc2 Effect does not fabricate source absent AOE");
    }
}
