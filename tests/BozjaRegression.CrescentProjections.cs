using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunCrescentProjections(Action<string, Action> run)
    {
        run("Crescent CE projections source four actual arenas and projection predicates", CrescentProjectionGeometry);
        run("Crescent CE projections source cold immunity and strict activation expiry", CrescentProjectionColdImmunity);
        run("Crescent CE projections source spheres cold callbacks duplicate status and zero cone origin", CrescentProjectionSpheresEdges);
        run("Crescent CE projections source Molt unmatched mapping null shape diagnostic recovery", CrescentProjectionMoltNull);
        run("Crescent CE projections source Company cross action finish and over expected caster sorting", CrescentProjectionCompanyQueue);
        foreach (var definition in CrescentProjectionCatalog.Definitions)
            run($"Crescent CE projections source {definition.Key} ordinary instances and full custom stream",
                () => CrescentProjectionStream(definition));
    }

    private static void CrescentProjectionGeometry()
    {
        foreach (var definition in CrescentProjectionCatalog.Definitions)
        {
            using var f = CrescentCEFixture(definition);
            f.Frame(0);
            for (var x = f.Center.X - 33; x <= f.Center.X + 33; x += .491f)
                for (var z = f.Center.Z - 33; z <= f.Center.Z + 33; z += .527f)
                    Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0, z), 0),
                        definition.Key + " exact source arena");
        }
        foreach (var withRects in new[] { false, true })
        {
            var center = new Vector3(680, 0, -280);
            var origin = center + new Vector3(-7.13f, 0, 2.17f);
            (Vector3 Origin, float Rotation)[] rects = withRects ? [(center + Vector3.UnitZ * 8, .71f)] : [];
            var template = new CrescentKnockbackTemplate(center, origin, withRects ? 15 : 20, withRects ? 20 : 18, rects);
            ShapeDistance source = withRects
                ? new SDKnockbackInCircleAwayFromOriginPlusAOERects(new(center.X, center.Z), new(origin.X, origin.Z), 15, 20,
                    [(new(rects[0].Origin.X, rects[0].Origin.Z), new Angle(.71f).ToDirection())], 60, 4, 1)
                : new SDKnockbackInCircleAwayFromOrigin(new(center.X, center.Z), new(origin.X, origin.Z), 20, 18);
            var geometry = template.Resolve(center, 0, null);
            for (var x = center.X - 30; x < center.X + 30; x += .271f)
                for (var z = center.Z - 30; z < center.Z + 30; z += .293f)
                {
                    var expected = source.Distance(new(x, z));
                    Check(expected == template.SourceDistance(x, z), "CE projected boolean source predicate");
                    if (Vector3.DistanceSquared(center, new(x, 0, z)) < 31 * 31)
                        Check((expected == 0) == geometry.Contains(new(x, 0, z), 0), "CE production predicate classification");
                }
            Check(template.Project(origin) == origin, "CE origin zero Normalized preserves zero vector");
            Check(geometry.GetContours().Count > 0, "CE projection finite contours");
            var random = new Random(withRects ? 2231 : 2230);
            for (var i = 0; i < 200; ++i)
            {
                Vector3 Point() => center + new Vector3((float)(random.NextDouble() * 50 - 25), 0,
                    (float)(random.NextDouble() * 50 - 25));
                var start = Point();
                var end = Point();
                var hit = false;
                for (var j = 0; j <= 2048 && !hit; ++j)
                {
                    var p = Vector3.Lerp(start, end, j / 2048f);
                    hit = source.Distance(new(p.X, p.Z)) == 0;
                }
                if (hit) Check(geometry.IntersectsSegment(start, end, 0), "CE segment cannot cross sampled source danger");
                if (!geometry.IntersectsSegment(start, end, 0))
                    Check(!hit, "CE safe segment source classification");
            }
        }
    }

    private static void CrescentProjectionColdImmunity()
    {
        foreach (var definition in CrescentProjectionCatalog.Definitions.Take(2))
        {
            using var f = CrescentCEFixture(definition, false);
            f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
            var company = f.Native.IsCompanyOfStone;
            if (!company) f.Actors.Add(Cll1Fixture.Actor(30, 0x46D2, f.Center + Vector3.UnitZ * 10));
            f.Change(20, a => a with { Cast = f.Spell(company ? 41826u : 41379u, .2) }); f.Frame(.2);
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            if (!company)
                f.Frame(.4, packet: new MechanicEventActionEffect(20, 1, 41371, 30, 0, default, 0, 0, 0, []),
                    native: () => f.Region.Effect(20, 41371, 30));
            var component = company ? "BlastKnuckles" : "MoltKB";
            Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == component), "CE cold slot59 immunity suppresses KB");
            var activation = company ? f.Native.CrescentKnights.Knockback!.Value.Activation
                : f.Native.CrescentMolt.Knockback!.Value.Activation;
            f.Change(100, a => a with { Statuses = [] }); f.Frame(.5);
            f.Change(100, a => a with { Statuses = [new(1209, 0, 100, activation) { SlotIndex = 59, ZeroRemainingTime = true }] });
            f.Frame((activation - START).TotalSeconds);
            Check(f.Native.Navigation(f.NativeViewer).Any(z => z.Component == component), "CE immunity expiry equals hit is not immune");
        }
    }

    private static void CrescentProjectionSpheresEdges()
    {
        var definition = CrescentProjectionCatalog.Definitions.Single(d => d.Key == "CE112EternalWatch");
        using (var f = CrescentCEFixture(definition, false))
        {
            var caster = f.Actors.Single(a => a.Id == 20);
            f.Actors.Remove(caster);
            for (var i = 0; i < 4; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x46CD, f.Center + new Vector3(i, 0, 10)));
            f.Actors.Add(Cll1Fixture.Actor(40, 0x46CD, f.Center) with { Kind = 1, SubKind = 4 });
            f.Actors.Add(caster with { Cast = f.Spell(41284), Statuses =
                [new(2536, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(.1);
            Check(f.Native.CrescentSpheres.Pending.Count == 4 && f.Native.CrescentSpheres.Neutral.Count == 0,
                "CE cold non NPC filtered and Created Start Status order");
            Check(f.Native.CrescentSpheres.Pending[0].Aoe.Activation
                == f.Source!.CastFinishAt(f.Session.World.Actors.Find(20)!.CastInfo!, 2.4d),
                "CE cold Holy uses Start delay before Status fallback");
        }
        using (var f = CrescentCEFixture(definition))
        {
            f.Frame(0);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x46CD, f.Center) with
                { Statuses = [new(2536, 0x224, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Frame(.1);
            f.Change(20, a => a with { Cast = f.Spell(41287, .2, point: f.Center) with { Rotation = 0 } }); f.Frame(.2);
            Check(f.Native.CrescentSpheres.Wind.Count == 1 && f.Native.CrescentSpheres.Pending.Count == 0,
                "CE zero normalized cone cannot consume sphere at cast origin");
            f.Change(20, a => a with { Cast = null }); f.Frame(.3);
            f.Change(30, a => a with { Statuses = [] }); f.Frame(.4);
            f.Change(30, a => a with { Position = f.Center + Vector3.UnitZ * 10,
                Statuses = [new(2536, 0x224, 1, START.AddSeconds(100)) { SlotIndex = 59 }] }); f.Frame(.5);
            Check(f.Native.CrescentSpheres.Wind.Count == 2, "CE repeated gain appends original reference twice");
            var original = f.Native.CrescentSpheres.Wind[0];
            f.Actors.RemoveAll(a => a.Id == 30); f.Frame(.6);
            f.Actors.Add(Cll1Fixture.Actor(30, 0x46CD, f.Center - Vector3.UnitZ * 10)); f.Frame(.7);
            Check(original.Destroyed && !ReferenceEquals(original, f.Native.Actors[30]), "CE old sphere generation retained");
            f.Change(20, a => a with { Cast = f.Spell(41287, .8, point: f.Center) with { Rotation = 0 } }); f.Frame(.8);
            Check(f.Native.CrescentSpheres.Pending.Count == 2
                && f.Native.CrescentSpheres.Pending.All(p => p.Aoe.Origin
                    == MasterPlayer.Mechanics.Dungeons.DungeonEncounter.QuantizedDungeonPosition(original.Actor.Position)),
                "CE cone consumes duplicate retained original positions");
        }
        using (var f = CrescentCEFixture(definition))
        {
            f.Frame(0);
            for (var i = 0; i < 3; ++i)
                f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x46CD, f.Center + new Vector3(i, 0, 10)));
            f.Change(20, a => a with { Cast = f.Spell(41284, .1) }); f.Frame(.1);
            f.Actors.Add(Cll1Fixture.Actor(33, 0x46CD, f.Center + Vector3.UnitZ * 12) with
                { Statuses = [new(2536, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
            f.Frame(.2);
            Check(f.Native.CrescentSpheres.Pending.Count == 4 && f.Native.CrescentSpheres.Pending[0].Aoe.Activation
                == f.Native.Casts.First(c => c.Rule.Component == "AncientHoly").Activation.AddSeconds(2.6d),
                "CE hot Status exact four fallback uses independent 2.6d clock");
            f.Change(20, a => a with { Cast = f.Spell(41287, .3, total: 20) }); f.Frame(.3);
            Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "AncientStoneAncientAeroIIIFast"),
                "CE Fast negative surge minus cast clock remains hidden");
        }
    }

    private static void CrescentProjectionMoltNull()
    {
        var definition = CrescentProjectionCatalog.Definitions.Single(d => d.Key == "CE110FlameOfDusk");
        using var f = CrescentCEFixture(definition);
        f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x46D2, f.Center + Vector3.UnitZ * 10));
        f.Change(20, a => a with { Cast = f.Spell(41374, .1) }); f.Frame(.1);
        f.Change(20, a => a with { Cast = null, Position = f.Center + Vector3.UnitX * 10 }); f.Frame(.2);
        f.Frame(.3, compare: false, packet: new MechanicEventActionEffect(20, 1, 41371, 30, 0, default, 0, 0, 0, []),
            native: () => f.Region.Effect(20, 41371, 30));
        var source = f.Source!.Components.OfType<BossMod.Components.GenericAOEs>().Single(c => c.GetType().Name == "MoltAOEs");
        Check(source.ActiveAOEs(0, f.Viewer)[0].Shape == null && f.Native.CrescentMolt.Aoes[0].Shape == null,
            "CE unmatched source mapping retains null shape on both sides");
        var failed = false;
        try { source.AddAIHints(0, f.Viewer, default, new()); }
        catch (NullReferenceException) { failed = true; }
        Check(failed && f.Native.CrescentMolt.InputError != null
            && !f.Native.Visible().Any(a => a.Cast.Rule.Component == "MoltAOEs"),
            "CE source invalid shape throws; MP emits diagnostic and no invented geometry");
        f.Change(20, a => a with { Cast = f.Spell(42033, .4) }); f.Frame(.4, compare: false);
        f.Change(20, a => a with { Cast = null }); f.Frame(.5);
        Check(f.Native.CrescentMolt.InputError == null, "CE FIFO Finish recovers from null shape");
    }

    private static void CrescentProjectionCompanyQueue()
    {
        using var f = CrescentCEFixture(CrescentProjectionCatalog.Definitions.Single(d => d.Key == "CE109CompanyOfStone"));
        f.Frame(0);
        // Feed two Start callbacks before Finish: the second supersedes CastInfo
        // while the source grouped component retains both queued entries.
        var source = f.Source!.Components.Single(c => c.GetType().Name == "LineOfFireSpiritSlingCageOfFire");
        var caster = f.Session.World.Actors.Find(20)!;
        var rule = f.Native.Definition.Rules.Single(r => r.Component == source.GetType().Name);
        long serial = 0;
        for (var i = 0; i < 100; ++i)
        {
            var info = new ActorCastInfo { Action = new(ActionType.Spell, 41817), Location = f.Center,
                Rotation = default, TotalTime = i == 99 ? 1 : 200 - i };
            source.OnCastStarted(caster, info);
            var actor = f.Native.Actors[20];
            actor.Cast = f.Spell(41817);
            f.Native.CrescentKnights.Start(actor, rule, f.Center, START, info.NPCRemainingTime, ref serial);
        }
        var expected = ((BossMod.Components.GenericAOEs)source).ActiveAOEs(0, f.Viewer).ToArray();
        Check(expected.Select(a => a.Activation).SequenceEqual(f.Native.CrescentKnights.Rects.Visible.Select(a => a.Activation)),
            "CE grouped queue resorts every count at or above 99");
        var unrelated = f.Spell(41824);
        source.OnCastFinished(caster, new() { Action = new(ActionType.Spell, unrelated.ActionId) });
        f.Native.Finish(f.Native.Actors[20], unrelated);
        Check(f.Native.CrescentKnights.Rects.Pending.Count == 99, "CE unrelated ordinary Finish consumes grouped caster first");
    }

    private static void CrescentProjectionStream(BozjaDefinition definition)
    {
        using var f = CrescentCEFixture(definition);
        f.Frame(0);
        var time = .1d;
        void Step() { f.Frame(time); time += .1d; }
        void Cast(uint action, ulong actor = 20, Vector3? point = null, float total = 7, float rotation = .47f)
        {
            f.Change(actor, a => a with { Cast = f.Spell(action, time, total, point, 101) with { Rotation = rotation } });
            Step();
        }
        void Finish(ulong actor = 20) { f.Change(actor, a => a with { Cast = null }); Step(); }
        void Effect(uint action, ulong source = 20, ulong target = 0, Vector3? position = null)
        {
            f.Frame(time, packet: new MechanicEventActionEffect(source, 1, action, target, 0, position ?? default, 0, 0, 0, []),
                native: () => f.Region.Effect(source, action, target, position));
            time += .1d;
        }
        void Add(ulong id, uint oid, Vector3 point)
        {
            f.Actors.Add(Cll1Fixture.Actor(id, oid, point)); Step();
        }
        foreach (var rule in definition.Rules.Where(r => r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.DelayedTankbuster or BozjaRuleKind.TimedCastHint))
            foreach (var action in rule.Actions)
            {
                Cast(action); Finish();
                if (rule.Kind == BozjaRuleKind.DelayedTankbuster) Effect(action, target: 101);
            }
        foreach (var rule in definition.Rules.Where(r => r.Component is "KnuckleDown" or "Lamplight" or "MarineMayhem" or "RadiantWave"))
        {
            Cast(rule.Actions[0]); Finish();
            Effect(rule.Actions[1]);
        }
        if (f.Native.IsCompanyOfStone)
        {
            Add(50, 0x4720, f.Center);
            for (var i = 0; i < 6; ++i)
            {
                Add((ulong)(30 + i), 0x233C, f.Center + new Vector3(i - 12, 0, -18));
                Cast(i % 2 == 0 ? 41817u : 41825u, (ulong)(30 + i), f.Center + new Vector3(i - 12, 0, -18), 4 + i);
            }
            Cast(41826); Finish(); // only real Effect clears this displacement
            Check(f.Native.CrescentKnights.Knockback != null, "BlastKnuckles Finish cannot clear displacement");
            f.Change(100, a => a with { Statuses = [new(1209, 0, 100, START.AddSeconds(100)) { SlotIndex = 59 }] }); Step();
            Check(!f.Native.Navigation(f.NativeViewer).Any(z => z.Component == "BlastKnuckles"), "BlastKnuckles slot59 immunity");
            f.Change(100, a => a with { Statuses = [] }); Step();
            Effect(41891);
            for (var i = 0; i < 6; ++i) Finish((ulong)(30 + i));
            for (var i = 0; i < 3; ++i)
                Cast(41819, (ulong)(30 + i), f.Center + new Vector3(i == 1 ? 12 : 0, 0, i == 2 ? 12 : 0));
            Check(f.Native.CrescentKnights.CrusherMidpoint != default, "KnuckleCrusher third cast sets actual dodge spot");
            for (var i = 0; i < 3; ++i)
            {
                Finish((ulong)(30 + i)); Effect(41819, (ulong)(30 + i));
            }
            Vector3[] offsets = [new(-10, 0, -10), new(10, 0, -10), new(10, 0, 10), new(-10, 0, 10)];
            for (var i = 0; i < 4; ++i)
                Cast(i % 2 == 0 ? 41822u : 41823u, (ulong)(30 + i), f.Center + offsets[i]);
            var midpoint = f.Native.CrescentKnights.SiegeMidpoint;
            Cast(41824); Finish();
            Check(f.Native.CrescentKnights.SiegeMidpoint != midpoint && f.Native.CrescentKnights.SiegeCasts == 0,
                "SpinningSiege unmatched Finish still moves midpoint at zero multiple of four");
            for (var round = 0; round < 6; ++round)
                for (var i = 0; i < 4; ++i)
                {
                    if (round != 0)
                    {
                        var sequence = f.Native.CrescentKnights.Sequences.Single(s => s.Origin == f.Center + offsets[i]);
                        Cast(41824, (ulong)(30 + i), sequence.Origin, .5f, sequence.Rotation);
                    }
                    Finish((ulong)(30 + i));
                }
            Check(f.Native.CrescentKnights.Sequences.Count == 0, "SpinningSiege all 24 finishes consumed");
            Cast(41828, point: f.Center + new Vector3(.173f, 0, -.391f)); Finish();
            for (var i = 0; i < 6; ++i)
            {
                var position = f.Native.CrescentKnights.Lines.Single().Cast.Origin;
                f.Change(20, a => a with { Position = position }); Step();
                Effect(i == 0 ? 41828u : 43152u, position: position);
            }
            f.Actors.RemoveAll(a => a.Id == 1); Step();
            Check(f.Native.Active, "Company requires destroyed knights and dead cached Megaloknight");
            f.Change(50, a => a with { Dead = true }); Step();
            Check(f.Native.Completed, "Company custom completion");
        }
        if (f.Native.IsFlameOfDusk)
        {
            for (var i = 0; i < 4; ++i)
                Add((ulong)(30 + i), 0x46D2, f.Center + new Vector3(i * 4 - 6, 0, 10));
            for (var i = 0; i < 4; ++i)
            {
                f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * i * 3 }); Step();
                Cast(i == 0 ? 41379u : i % 2 == 0 ? 41374u : 41377u); Finish();
            }
            for (var i = 0; i < 4; ++i)
            {
                f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * i * 3 }); Step();
                Effect(41371, target: (ulong)(30 + i));
                Cast(i == 0 ? 41397u : i % 2 == 0 ? 42033u : 42035u); Finish();
            }
            Check(f.Native.CrescentMolt.Pending.Count == 0 && f.Native.CrescentMolt.Aoes.Count == 0,
                "Molt all first-wave original position mappings consumed");
            Cast(41374); Finish();
            Check(f.Native.CrescentMolt.Pending.Count == 1, "Molt second-wave delay retained");
            Effect(41371, target: 30);
            Cast(42032); Finish(); Cast(42033); Finish();
        }
        if (f.Native.IsSharkAttack)
        {
            Cast(41723); Finish();
            Effect(41682, position: f.Center + Vector3.UnitX * 8);
            Effect(41682, position: f.Center - Vector3.UnitX * 8);
            Cast(41722); Finish(); Cast(41722); Finish();
            Cast(41686); Finish();
            Add(30, 0x233C, new(-107, 0, -850));
            Add(31, 0x233C, new(-99, 0, -850));
            Cast(41687, 30); Finish(30); Cast(41687, 31); Finish(31);
            Check(f.Native.CrescentShark.Inner.Count == 35 && f.Native.CrescentShark.Outer.Count == 59,
                "OpenWater both independent complete queues");
            for (var i = 0; i < 59; ++i)
            {
                if (i < 35) Effect(43151, 30);
                Effect(43151, 31);
            }
            Check(f.Native.CrescentShark.Inner.Count == 0 && f.Native.CrescentShark.Outer.Count == 0,
                "OpenWater exact independent terminal reset");
            Effect(43151, 31); Cast(41686); Finish();
            Check(f.Native.CrescentShark.OuterCasts == 0, "OpenWater visual clears empty Effect cursor");
        }
        if (f.Native.IsEternalWatch)
        {
            for (var i = 0; i < 6; ++i)
                Add((ulong)(30 + i), 0x46CD, f.Center + new Vector3(i - 3, 0, 8 + i));
            for (var i = 0; i < 2; ++i)
            {
                var actor = (ulong)(30 + i);
                f.Change(actor, a => a with { Statuses = [new(2536, i == 0 ? (ushort)0x224 : (ushort)0x225, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
                Step();
            }
            Cast(41284); Finish();
            Check(f.Native.CrescentSpheres.Neutral.Count == 0 && f.Native.CrescentSpheres.Pending.Count == 4,
                "EternalWatch holy four neutral spheres original IDs");
            Cast(41287, point: f.Center, rotation: 0); Finish();
            Cast(41289, point: f.Center, rotation: 0); Finish();
            for (var i = 0; i < 6; ++i) { Cast(41295, (ulong)(30 + i)); Finish((ulong)(30 + i)); }
            Check(f.Native.CrescentSpheres.Pending.Count == 0, "EternalWatch per-caster surge Finish clears only first matching sphere");
        }
    }
}
