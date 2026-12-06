using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunAllianceNox(Action<string, Action> run)
    {
        foreach (var definition in AllianceNoxCatalog.Definitions)
        {
            run($"Alliance Nox source {definition.Key} actual manifest client arena default lifecycle", () =>
                AllianceNoxManifest(definition));
            foreach (var rule in definition.Rules.Where(r => r.Kind != BozjaRuleKind.ArtChase))
                run($"Alliance Nox source {definition.Key} {rule.Component} cold hot duplicate Finish", () =>
                    AllianceStandard(definition, rule, rule.Actions.Single()));
            foreach (var rule in definition.Rules.Where(r => r.Kind == BozjaRuleKind.Stack))
                run($"Alliance Nox source {definition.Key} {rule.Component} original target dead generation Finish", () =>
                    AlliancePilotStack(definition, rule));
            foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster))
                run($"Alliance Nox source {definition.Key} {rule.Component} original dynamic raw NPC clock", () =>
                    AlliancePilotDamage(definition, rule));
            foreach (var rule in definition.Rules.Where(r => r.Kind == BozjaRuleKind.Tower))
                run($"Alliance Nox source {definition.Key} {rule.Component} exact towers raw order own empty oversoak Finish", () =>
                    AllianceNoxTowers(definition, rule));
            run($"Alliance Nox source {definition.Key} icon actor target mask duplicate FIFO five actual Effects interval", () =>
                AllianceNoxChase(definition));
            run($"Alliance Nox source {definition.Key} equidistant competition cross caster current MainTarget fallback", () =>
                AllianceNoxCompetition(definition));
            run($"Alliance Nox source {definition.Key} original dead destroyed generation Update and reset only Effect", () =>
                AllianceNoxGenerations(definition));
            run($"Alliance Nox source {definition.Key} cold no history old Party pet and real short NPC clock", () =>
                AllianceNoxCold(definition));
            run($"Alliance Nox source {definition.Key} high slot mask original Interesting target identity", () =>
                AllianceNoxHighSlots(definition));
        }
        run("Alliance Nox source Hollow towers dynamic Party NPC dead replacement high slots viewer permissions", AllianceNoxPartyTowers);
        run("Alliance Nox source Hollow two tower components reverse insertion exact drawing order", AllianceNoxTowerDrawing);
        run("Alliance Nox source Hollow independent gaze queues hints directions cold hot Finish", AllianceNoxGazes);
        run("Alliance Nox source Hollow stack Interesting original priority death replacement Finish", AllianceNoxStackPriority);
    }

    private static void AllianceNoxManifest(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition);
        var nameId = definition == AllianceNoxCatalog.Scathach ? 5515u : 5526u;
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(nameId)?.Singular.ToString() == definition.Name
            && Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(220)?.TerritoryType.RowId == 627,
            "Nox actual client identity");
        foreach (var action in definition.Rules.SelectMany(r => r.Actions))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) != null
                && new ActionID(ActionType.Spell, action).CastTimeExtra() == 0, "Nox actual Action extra " + action);
        AlliancePilotManifest(definition);
        f.Frame(0);
        Check(f.Native.ActiveRules.Count() == (definition == AllianceNoxCatalog.Scathach ? 15 : 11),
            "Nox source actual activation count excludes commented cleave and unactivated protean");
    }

    private static BozjaRule NoxRule(CastrumFixture f)
        => f.Native.Definition.Rules.Single(r => r.Kind == BozjaRuleKind.ArtChase);

    private static void NoxIcon(CastrumFixture f, double at, ulong source, ulong target)
    {
        var icon = NoxRule(f).Chase!.Icon;
        f.Frame(at, packet: new MechanicEventIcon(icon, target, source), native: () => f.Region.Icon(source, icon, target));
    }

    private static void NoxHit(CastrumFixture f, double at, ulong source = 20, ulong target = 0, Vector3 point = default)
    {
        var action = NoxRule(f).Actions[1];
        f.Frame(at, packet: new MechanicEventActionEffect(source, 1, action, target, 0, point, 0, 0, 0, []),
            native: () => f.Region.Effect(source, action, target, point));
    }

    private static void AllianceNoxChase(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        var rule = NoxRule(f);
        NoxIcon(f, 1, 100, 107); NoxIcon(f, 1.1, 100, 107);
        f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], 2, target: 101) }); f.Frame(2);
        Check(f.Native.ArtChasers.Count == 1 && ReferenceEquals(f.Native.ArtChasers[0].Target, f.NativeViewer)
            && f.Native.ArtChaseTargets.Count == 1 && f.Native.ArtChaseTargetsMask == 1UL << 7,
            "Nox original Icon actor list differs from target mask and cast target");
        f.Change(100, a => a with { Position = f.Center + new Vector3(26, 0, 7), Rotation = 1.347f }); f.Frame(3);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        f.Frame(1000);
        Check(f.Native.ArtChasers.Single().Remaining == 5, "Nox neither Finish nor elapsed consumes a hit");
        for (var i = 0; i < 5; ++i)
        {
            NoxHit(f, 1001 + i, point: f.Center + new Vector3(i * 4, 0, 3));
            if (i == 0)
                Check(f.Native.ArtChasers.Single().Activation == START.AddSeconds(1001).AddSeconds(rule.Chase!.Interval)
                    && f.Native.ArtChasers.Single().MoveDistance == 5.5f,
                    "Nox exact double versus promoted float interval and move distance");
        }
        Check(f.Native.ArtChasers.Count == 0 && f.Native.ArtChaseTargets.Count == 0
            && f.Native.ArtChaseCount == 0 && f.Native.ArtChaseTargetsMask == 1UL << 7,
            "Nox fifth Effect resets Targets and count while retaining mask");
    }

    private static void AllianceNoxCompetition(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        var action = NoxRule(f).Actions[0];
        f.Change(100, a => a with { Position = f.Center - Vector3.UnitX * 10 });
        f.Change(101, a => a with { Position = f.Center + Vector3.UnitX * 10 }); f.Frame(.5);
        NoxIcon(f, 1, 100, 100); NoxIcon(f, 1.1, 101, 101);
        f.Change(20, a => a with { Cast = f.Spell(action, 2) }); f.Frame(2);
        Check(f.Native.ArtChasers.Single().Target.Actor.Id == 100, "Nox strict nearest tie selects first Target");
        f.Change(20, a => a with { Cast = f.Spell(action, 2, total: 6) }); f.Frame(2);
        f.Actors.RemoveAll(a => a.Id == 20); f.Frame(3);
        Check(f.Native.ArtChasers.Count == 2, "Nox caster destruction and Finish retain competing chasers");
        NoxHit(f, 4, source: 1, point: f.Center);
        Check(f.Native.ArtChasers[0].Remaining == 4 && f.Native.ArtChasers[1].Remaining == 5,
            "Nox first equal prediction consumes regardless of caster");
        f.Change(101, a => a with { Position = f.Center + Vector3.UnitX * 20 }); f.Frame(4.1);
        NoxHit(f, 5, source: 1, target: 101, point: f.Center - Vector3.UnitX * 20);
        Check(f.Native.ArtChasers[1].Remaining == 4
            && f.Native.ArtChasers[1].Previous == f.Native.Actors[101].Actor.Position with { Y = 0 },
            "Nox current MainTarget position wins over packet location");
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 20 }); f.Frame(5.1);
        NoxHit(f, 5.2, source: 1, target: 100);
        Check(f.Native.ArtChasers[0].Remaining == 4 && f.Native.ArtChasers[1].Remaining == 3,
            "Nox nearest predicted geometry wins over chaser target identity");
        var fallback = f.Center + new Vector3(9, 0, 17);
        NoxHit(f, 6, source: 1, target: 9999, point: fallback);
        Check(f.Native.ArtChasers.Any(c => c.Previous == fallback), "Nox missing MainTarget uses actual TargetPos");
        f.Change(1, a => a with { Position = f.Center + new Vector3(3.123f, 0, 4.456f) }); f.Frame(6.1);
        NoxHit(f, 7, source: 1, target: 1);
        Check(f.Native.ArtChasers.Any(c => c.Previous ==
            MasterPlayer.Mechanics.Dungeons.DungeonEncounter.QuantizedDungeonPosition(f.Native.Actors[1].Actor.Position)),
            "Nox self MainTarget uses quantized current caster");
    }

    private static void AllianceNoxGenerations(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        var action = NoxRule(f).Actions[0];
        NoxIcon(f, 1, 101, 101);
        f.Change(20, a => a with { Cast = f.Spell(action, 2) }); f.Frame(2);
        var original = f.Native.ArtChasers.Single().Target;
        var replacement = f.Actors.Single(a => a.Id == 101) with { Position = f.Center + Vector3.UnitZ * 30 };
        f.Actors.RemoveAll(a => a.Id == 101); f.Frame(3);
        f.Actors.Add(replacement); f.Frame(3.1);
        Check(!ReferenceEquals(original, f.Native.Actors[101]) && original.Destroyed && f.Native.ArtChasers.Count == 1,
            "Nox unhit original generation survives replacement");
        NoxIcon(f, 3.5, 100, 100);
        NoxHit(f, 4, target: 101);
        Check(f.Native.ArtChasers.Count == 0 && f.Native.ArtChaseCount == 1 && f.Native.ArtChaseTargets.Count == 1,
            "Nox Update removes hit destroyed target without resetting leftover Targets or count");
        NoxHit(f, 5);
        Check(f.Native.ArtChaseTargets.Count == 0 && f.Native.ArtChaseCount == 0, "Nox empty Effect resets leftovers");
        NoxIcon(f, 6, 100, 100);
        f.Change(20, a => a with { Cast = null }); f.Frame(6.5);
        f.Change(20, a => a with { Cast = f.Spell(action, 7) }); f.Frame(7);
        f.Change(100, a => a with { Dead = true }); f.Frame(8);
        Check(f.Native.ArtChasers.Count == 1, "Nox initial dead target retains five casts");
        NoxHit(f, 9);
        Check(f.Native.ArtChasers.Count == 0 && f.Native.ArtChaseCount == 1,
            "Nox after first Effect Update removes dead target without Effect reset");
    }

    private static void AllianceNoxCold(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(false, alliance: definition);
        var action = NoxRule(f).Actions[0];
        NoxIcon(f, 0, 100, 100);
        f.Change(20, a => a with { Cast = f.Spell(action) });
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.ArtChasers.Count == 0 && f.Native.ArtChaseTargets.Count == 0, "Nox no cold historical Icon");
        f.Actors.Add(Cll1Fixture.Actor(40, 0, f.Center)); f.Frame(2);
        NoxIcon(f, 3, 40, 9999);
        Check(f.Native.ArtChaseTargets.Count == 1 && f.Native.ArtChaseTargetsMask == 0,
            "Nox unlisted original Actor enters Targets without mask slot");
        NoxIcon(f, 4, 100, 100);
        f.Party[0] = new(0, "", 101); f.Party[1] = new(1, "", 100);
        f.Change(20, a => a with { Cast = f.Spell(action, 5, total: .01f, point: f.Native.Actors[100].Actor.Position) });
        f.Frame(5);
        Check(f.Native.ArtChaseTargetsMask == 0 && f.Native.ArtChasers.Single().Activation ==
            START.AddSeconds(5).AddSeconds(.01f + .3f), "Nox hot Start reads old Party and raw short NPC clock");
        NoxHit(f, 6, source: 100);
        Check(f.Native.ArtChasers.Single().Remaining == 5, "Nox Player Effect is filtered before component");
    }

    private static void AllianceNoxTowers(BozjaDefinition definition, BozjaRule rule)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(rule.Actions.Single(), 1, point: f.Center) }); f.Frame(1);
        var source = (BossMod.Components.CastTowers)f.Source!.Components.Single(c => c.GetType().Name == rule.Component);
        void Raw()
        {
            var native = f.Native.Casts.Where(c => c.Rule == rule).ToArray();
            Check(source.Towers.Count == native.Length, "Nox exact tower queue count");
            for (var i = 0; i < native.Length; ++i)
                Check(source.Towers[i].Position.ToVec3() == native[i].Origin
                    && source.Towers[i].Activation == native[i].Activation && source.Towers[i].ActorID == native[i].Source.Actor.Id
                    && source.Towers[i].MinSoakers == 1 && source.Towers[i].MaxSoakers == 1
                    && source.Towers[i].ForbiddenSoakers.Raw == 0, "Nox tower raw fields and order");
        }
        Raw();
        f.Change(100, a => a with { Position = f.Center }); f.Frame(2); Raw();
        Check(f.Native.Hints(f.NativeViewer).Single().Risky == false, "Nox one own soaker satisfied");
        f.Change(101, a => a with { Position = f.Center }); f.Frame(3); Raw();
        Check(f.Native.Hints(f.NativeViewer).Single().Text == "Too many soakers in the tower!",
            "Nox two inside warn oversoak");
        source.OnCastStarted(f.Session.World.Actors.Find(20)!, f.Session.World.Actors.Find(20)!.CastInfo!);
        typeof(BozjaEncounter).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            [typeof(BozjaActor), typeof(BozjaRule)])!.Invoke(f.Native, [f.Native.Actors[20], rule]);
        f.Compare(); Raw();
        var unrelated = new ActorCastInfo { Action = new(ActionType.Spell, 999) };
        source.OnCastFinished(f.Session.World.Actors.Find(20)!, unrelated);
        f.Native.Finish(f.Native.Actors[20], f.Spell(999)); f.Compare(); Raw();
        var watched = new ActorCastInfo { Action = new(ActionType.Spell, rule.Actions[0]) };
        source.OnCastFinished(f.Session.World.Actors.Find(1)!, watched);
        f.Native.Finish(f.Native.Actors[1], f.Spell(rule.Actions[0])); f.Compare(); Raw();
        Check(source.Towers.Count == 2, "Nox watched Finish from wrong caster retains both towers");
        f.Change(20, a => a with { Cast = null }); f.Frame(4); Raw();
        Check(source.Towers.Count == 1, "Nox ordinary Finish removes first matching caster only");
        f.Frame(1000); Raw();
        Check(source.Towers.Count == 1, "Nox residual tower never times out");
    }

    private static void AllianceNoxHighSlots(BozjaDefinition definition)
    {
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            var id = (ulong)(200 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center + Vector3.UnitX * (slot / 4f)) with { Kind = 1, SubKind = 4 });
            f.Party.Add(new(slot, "", id));
        }
        f.Frame(.1);
        foreach (var slot in new[] { 8, 23, 24, 63 })
            NoxIcon(f, 1, (ulong)(200 + slot), (ulong)(200 + slot));
        const ulong mask = (1UL << 8) | (1UL << 23) | (1UL << 24) | (1UL << 63);
        Check(f.Native.ArtChaseTargetsMask == mask, "Nox full mask including unsigned bit63");
        f.Change(20, a => a with { Cast = f.Spell(NoxRule(f).Actions[0], 2, point: f.Actors.Single(a => a.Id == 263).Position, target: 263) }); f.Frame(2);
        Check(f.Native.ArtChaseTargetsMask == (mask & ~(1UL << 63)), "Nox Start clears actual old Party high target slot");
        var target = f.Native.ArtChasers.Single().Target;
        Check(f.Native.NoxInterestingPlayers(f.NativeViewer).Single().Actor == target, "Nox Interesting original target only");
        f.Change(target.Actor.Id, a => a with { Dead = true }); f.Frame(3);
        Check(!f.Native.NoxInterestingPlayers(f.NativeViewer).Any(), "Nox dead target has no Interesting marker");
        f.Change(target.Actor.Id, a => a with { Dead = false, Targetable = false }); f.Frame(4);
        Check(!f.Native.NoxInterestingPlayers(f.NativeViewer).Any(), "Nox untargetable target has no Interesting marker");
        f.Change(target.Actor.Id, a => a with { Targetable = true }); f.Frame(5);
        var saved = f.Actors.Single(a => a.Id == target.Actor.Id);
        f.Actors.Remove(saved); f.Frame(6);
        f.Actors.Add(saved); f.Frame(7);
        Check(f.Native.ArtChasers.Count == 1 && !f.Native.NoxInterestingPlayers(f.NativeViewer).Any(),
            "Nox replacement same ID never inherits original chaser priority");
    }

    private static void AllianceNoxPartyTowers()
    {
        var definition = AllianceNoxCatalog.DiabolosHollow;
        using var f = new CastrumFixture(alliance: definition); f.Frame(0);
        var rule = definition.Rules.First(r => r.Kind == BozjaRuleKind.Tower);
        f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0], 1) }); f.Frame(1);
        var tower = f.Native.Towers.Single();
        f.Actors.Add(Cll1Fixture.Actor(40, 0, f.Center) with { Kind = 1, SubKind = 4 }); f.Frame(2);
        Check(f.Native.NumInside(tower) == 0, "Nox tower ignores nonParty OID0 in circle");
        f.Party.Add(new(8, "", 40)); f.Frame(3);
        Check(f.Native.NumInside(tower) == 1 && f.Native.DamageForHost(f.NativeViewer).Single().Mask == 1UL << 8,
            "Nox tower dynamically counts new Party and slot8 damage");
        f.Change(40, a => a with { Dead = true }); f.Frame(4);
        Check(f.Native.NumInside(tower) == 0, "Nox tower excludes currently dead member");
        f.Change(40, a => a with { Dead = false, Oid = 0x1234, Kind = 2, SubKind = 5 }); f.Frame(5);
        Check(f.Native.NumInside(tower) == 1, "Nox tower includes alive friendly NPC Party member with nonzero OID");
        f.Party.RemoveAll(p => p.EntityId == 40); f.Frame(6);
        Check(f.Native.NumInside(tower) == 0, "Nox tower immediately excludes leaving member");
        foreach (var slot in new[] { 23, 24, 63 })
        {
            f.Party.Add(new(slot, "", 40)); f.Frame(6 + slot / 100d);
            Check(f.Native.DamageForHost(f.NativeViewer).Single().Mask == 1UL << slot, "Nox tower high damage slot " + slot);
            f.Party.RemoveAll(p => p.EntityId == 40);
        }
        f.Party.Add(new(63, "", 40)); f.Frame(7);
        var original = f.Native.Actors[40]; var saved = f.Actors.Single(a => a.Id == 40);
        f.Actors.Remove(saved); f.Frame(8);
        Check(f.Native.NumInside(tower) == 0, "Nox tower no retained original soaker after despawn");
        f.Actors.Add(saved); f.Frame(9);
        Check(!ReferenceEquals(original, f.Native.Actors[40]) && f.Native.NumInside(tower) == 1,
            "Nox tower resolves replacement current Party actor");
        f.Change(100, a => a with { Position = f.Center, Dead = true }); f.Frame(10);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from tower!"),
            "Nox dead viewer not forbidden by empty mask");
        f.Party.RemoveAll(p => p.EntityId == 100); f.Frame(11);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from tower!"),
            "Nox nonParty viewer retains zero forbidden mask permission");
    }

    private static void AllianceNoxTowerDrawing()
    {
        using var f = new CastrumFixture(alliance: AllianceNoxCatalog.DiabolosHollow); f.Frame(0);
        var rules = f.Native.Definition.Rules.Where(r => r.Kind == BozjaRuleKind.Tower).Reverse().ToArray();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Change(20, a => a with { Cast = f.Spell(rules[0].Actions[0], 1, point: f.Center - Vector3.UnitZ * 10) });
        f.Frame(1);
        f.Change(21, a => a with { Cast = f.Spell(rules[1].Actions[0], 2, point: f.Center + Vector3.UnitZ * 10) });
        f.Frame(2);
        void Drawing()
        {
            var sink = new MechanicDrawSink(new());
            var components = f.Source!.Components.OfType<BossMod.Components.CastTowers>().ToArray();
            using (MechanicDrawSink.Install(sink))
            {
                foreach (var component in components) component.DrawArenaBackground(0, f.Viewer);
                foreach (var component in components) component.DrawArenaForeground(0, f.Viewer);
            }
            var views = f.Native.ActiveRules.SelectMany(r => f.Native.TowerViews(f.NativeViewer).Where(t => t.Cast.Rule == r)).ToArray();
            var actual = views.Where(t => t.Background).Select(t => (t.Cast.Origin, false, Colors.AOE, 1f))
                .Concat(views.Where(t => t.Outline).Select(t => (t.Cast.Origin, true, t.Safe ? Colors.Safe : Colors.Danger, 2f)));
            Check(sink.Commands.OfType<MechanicDrawZoneCircle>().All(c => c.Radius == 5), "Nox source tower radius");
            Check(sink.Commands.OfType<MechanicDrawZoneCircle>().Select(c => (c.Center.ToVec3(), c.Outline, c.Color, c.Thickness))
                .SequenceEqual(actual), "Nox source sink independent tower component draw order empty own other oversoak");
        }
        Drawing();
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 10 }); f.Frame(3); Drawing();
        f.Change(101, a => a with { Position = f.Center + Vector3.UnitZ * 10 }); f.Frame(4); Drawing();
        f.Change(102, a => a with { Position = f.Center - Vector3.UnitZ * 10 }); f.Frame(5); Drawing();
    }

    private static void AllianceNoxStackPriority()
    {
        foreach (var action in new[] { 7208u, 7197u })
        {
            using var f = new CastrumFixture(alliance: AllianceNoxCatalog.DiabolosHollow); f.Frame(0);
            f.Change(20, a => a with { Cast = f.Spell(action, 1, target: 101) }); f.Frame(1);
            void Priority()
            {
                var target = f.Session.World.Actors.Find(101)!;
                var interesting = f.Source!.Components.Any(c =>
                {
                    uint color = 0;
                    return c.CalcPriority(0, f.Viewer, 1, target, ref color) == BossComponent.PlayerPriority.Interesting;
                });
                Check(f.Native.NoxInterestingPlayers(f.NativeViewer).Any(t => t.Slot == 1)
                    == (interesting && !target.IsDead && target.IsTargetable),
                    "Nox stack original source Interesting priority and current draw filter");
            }
            Priority();
            f.Change(101, a => a with { Dead = true }); f.Frame(2); Priority();
            f.Change(101, a => a with { Dead = false, Targetable = false }); f.Frame(3); Priority();
            f.Change(101, a => a with { Targetable = true }); f.Frame(4); Priority();
            var saved = f.Actors.Single(a => a.Id == 101);
            f.Actors.Remove(saved); f.Frame(5); f.Actors.Add(saved); f.Frame(6); Priority();
            Check(!f.Native.NoxInterestingPlayers(f.NativeViewer).Any(), "Nox stack replacement does not inherit priority");
            f.Change(20, a => a with { Cast = null }); f.Frame(7);
            Check(!f.Native.NoxInterestingPlayers(f.NativeViewer).Any(), "Nox stack Finish releases priority");
        }
    }

    private static void AllianceNoxGazes()
    {
        using var f = new CastrumFixture(alliance: AllianceNoxCatalog.DiabolosHollow); f.Frame(0);
        var rules = f.Native.Definition.Rules.Where(r => r.Kind == BozjaRuleKind.CastGaze).ToArray();
        f.Change(100, a => a with { Position = f.Center - Vector3.UnitZ * 10, Rotation = 0 });
        f.Change(20, a => a with { Cast = f.Spell(rules[1].Actions[0], 1, target: 101) }); f.Frame(1);
        Check(f.Native.Hints(f.NativeViewer).Count(h => h.Text == "Turn away from gaze!") == 1, "Nox single eye emits one component hint");
        var caster = f.Session.World.Actors.Find(20)!;
        var secondCast = caster.CastInfo!.Clone();
        secondCast.Action = new(ActionType.Spell, rules[0].Actions[0]);
        foreach (var component in f.Source!.Components)
            component.OnCastStarted(caster, secondCast);
        var nativeCaster = f.Native.Actors[20];
        var oldCast = nativeCaster.Cast!;
        nativeCaster.Cast = oldCast with { ActionId = rules[0].Actions[0] };
        typeof(BozjaEncounter).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            [typeof(BozjaActor), typeof(BozjaRule)])!.Invoke(f.Native, [nativeCaster, rules[0]]);
        nativeCaster.Cast = oldCast;
        // Direct callbacks deliberately use the same current cast clock/location;
        // they exercise two independent component lists sharing one caster.
        f.Compare();
        Check(f.Native.Hints(f.NativeViewer).Count(h => h.Text == "Turn away from gaze!") == 2, "Nox two independent hints");
        foreach (var action in new[] { 999u, rules[0].Actions[0] })
        {
            var spell = new ActorCastInfo { Action = new(ActionType.Spell, action) };
            foreach (var component in f.Source.Components) component.OnCastFinished(caster, spell);
            f.Native.Finish(f.Native.Actors[20], f.Spell(action)); f.Compare();
        }
        Check(f.Native.Eyes.Count == 1 && f.Native.Eyes[0].Rule == rules[1], "Nox matching Finish leaves other gaze from same caster");
        f.Change(20, a => a with { Cast = null }); f.Frame(2);
        Check(f.Native.Eyes.Count == 0, "Nox ordinary watched Finish removes final independent eye");
    }
}
