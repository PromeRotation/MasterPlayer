using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;

internal static partial class BozjaRegression
{
    private static void RunAlZahbi(Action<string, Action> run)
    {
        run("AlZahbi source sixteen components rectangle untargetable pull all-enemy completion", AlZahbiManifest);
        foreach (var rule in AlZahbiCatalog.Definition.Rules.Where(r => r.Kind is not (BozjaRuleKind.Adds or BozjaRuleKind.Artillery)))
            foreach (var action in rule.Actions)
                run($"AlZahbi source {rule.Component} {action} shared hot cold duplicate Finish",
                    () => AllianceStandard(AlZahbiCatalog.Definition, rule, action));
        run("AlZahbi source DanceToDust actor direction two three blasts zero line and first match", AlZahbiExaflares);
        run("AlZahbi source DanceToDust overlapping first match without sequence dedup", AlZahbiOverlap);
        run("AlZahbi source target priority all candidates and duplicate foreground lists", AlZahbiTargets);
        run("AlZahbi source TranscendentShot hidden fifth and grouped ShadowSlash Finish", AlZahbiQueues);
        run("AlZahbi source PinningShot high-slot interesting player marker", AlZahbiPinningMarker);
    }

    private static void AlZahbiPinningMarker()
    {
        using var f = new CastrumFixture(alliance: AlZahbiCatalog.Definition);
        f.Party.RemoveAll(p => p.EntityId == 101);
        f.Party.Add(new(63, "", 101));
        f.Change(20, a => a with { Cast = f.Spell(50090, target: 101) }); f.Frame(0);
        var component = f.Source!.Components.OfType<BaitAwayCast>().Single();
        var ai = new AIHints();
        component.AddAIHints(0, f.Viewer, default, ai);
        Check(ai.PredictedDamage.Single().Type == AIHints.PredictedDamageType.Raidwide
            && ai.PredictedDamage.Select(d => (d.Players.Raw, d.Activation, d.Type.ToString()))
                .SequenceEqual(f.Native.Damage(f.NativeViewer).Select(d => (d.Mask, d.Activation, d.Type))),
            "AlZahbi PinningShot tankbuster hint retains independent Raidwide prediction type");
        uint color = 0;
        Check(component.CalcPriority(0, f.Viewer, 63, f.Session.World.Actors.Find(101)!, ref color)
            == BossComponent.PlayerPriority.Interesting
            && f.Native.AlZahbiPriorityPlayers(f.NativeViewer).Select(p => p.Slot).SequenceEqual(new[] { 63 }),
            "AlZahbi PinningShot preserves Interesting marker on original high-slot target");
        f.Change(101, a => a with { Dead = true }); f.Frame(1);
        Check(!f.Native.AlZahbiPriorityPlayers(f.NativeViewer).Any(), "AlZahbi dead player is hidden by source party rendering");
    }

    private static void AlZahbiOverlap()
    {
        using var f = new CastrumFixture(alliance: AlZahbiCatalog.Definition);
        f.Change(20, a => a with { Position = f.Center, Rotation = 0, Cast = f.Spell(50096) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Rotation = 0, Cast = f.Spell(50096) });
        f.Frame(0);
        f.Effect(1, 50097);
        Check(f.Native.AlZahbiExaflares.Select(l => l.Left).SequenceEqual(new[] { 1, 2 }),
            "AlZahbi one effect advances only the first overlapping original line");
        f.Effect(1, 50097);
        Check(f.Native.AlZahbiExaflares.Select(l => l.Left).SequenceEqual(new[] { 1, 1 }),
            "AlZahbi repeated zero-sequence effect reaches the next matching line");
    }

    private static void AlZahbiManifest()
    {
        using var f = new CastrumFixture(false, alliance: AlZahbiCatalog.Definition);
        f.Change(1, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DA4, f.Center));
        f.Frame(0);
        Check(f.Source != null && !f.Native.Active, "AlZahbi loaded while primary untargetable");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1117)?.TerritoryType.RowId == 1368,
            "AlZahbi client CFC territory");
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.Active && f.Source!.Components.Select(c => c.GetType().Name)
            .SequenceEqual(AlZahbiCatalog.Definition.Rules.Select(r => r.Component)), "AlZahbi exact sixteen components");
        foreach (var action in AlZahbiCatalog.Definition.Rules.SelectMany(r => r.Actions))
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) != null
                && new ActionID(ActionType.Spell, action).CastTimeExtra() == 0, "AlZahbi actual action extra " + action);
        for (var x = -40f; x < 40; x += .713f)
            for (var z = -40f; z < 40; z += .719f)
                Check(f.Source!.Arena.InBounds(new(f.Center.X + x, f.Center.Z + z))
                    == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0), "AlZahbi exact rectangle");
        f.Change(1, a => a with { Hp = 0, Dead = true }); f.Frame(2);
        Check(f.Native.Active, "AlZahbi primary death alone cannot finish");
        f.Change(30, a => a with { Hp = 0 }); f.Frame(3);
        Check(f.Native.Active, "AlZahbi non-primary HP0 is not Dead");
        f.Change(30, a => a with { Dead = true }); f.Frame(4);
        Check(f.Native.Completed, "AlZahbi all current listed enemy actors dead completes");
    }

    private static void AlZahbiExaflares()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = new CastrumFixture(!cold, alliance: AlZahbiCatalog.Definition);
            f.Change(20, a => a with { Rotation = 0, Cast = f.Spell(50096) with { Rotation = 1.23f } });
            f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + Vector3.UnitX * 20) with
            { Rotation = MathF.PI / 2, Cast = f.Spell(50096, point: f.Center) with { Rotation = 0 } });
            f.Frame(0);
            if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(.1); }
            var source = f.Source!.Components.OfType<Exaflare>().Single();
            void State()
            {
                Check(source.Lines.Count == f.Native.AlZahbiExaflares.Count, "AlZahbi keeps original line count");
                for (var i = 0; i < source.Lines.Count; ++i)
                {
                    var s = source.Lines[i]; var n = f.Native.AlZahbiExaflares[i];
                    Check(s.Next.ToVec3() == n.Cast.Origin && s.Advance.ToVec3() == n.Advance
                        && s.ExplosionsLeft == n.Left && s.NextExplosion == n.Cast.Activation,
                        "AlZahbi raw line " + i);
                }
            }
            State();
            Check(source.Lines[0].ExplosionsLeft == 2 && source.Lines[1].ExplosionsLeft == 3,
                "AlZahbi actor orientation chooses two versus three regardless of spell rotation");
            var views = f.Native.Visible(f.NativeViewer).ToArray();
            f.Frame(50); State();
            Check(f.Native.Visible(f.NativeViewer).SequenceEqual(views), "AlZahbi pure time does not refresh cached predictions");
            f.Change(20, a => a with { Cast = null }); f.Frame(51); State();
            f.Effect(52, 50096); State();
            f.Change(20, a => a with { Position = f.Native.AlZahbiExaflares[0].Cast.Origin }); f.Frame(53);
            f.Effect(54, 50097); State();
            Check(f.Native.AlZahbiExaflares[0].Left == 0
                && f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Origin == default && a.Cast.Activation == default),
                "AlZahbi zero line survives and source imminent tuple stays default");
            f.Change(20, a => a with { Position = f.Native.AlZahbiExaflares[0].Cast.Origin }); f.Frame(55);
            f.Effect(56, 50097); State();
            Check(f.Native.AlZahbiExaflares[0].Left == -1, "AlZahbi exhausted line still participates in later first match");
        }
    }

    private static void AlZahbiTargets()
    {
        using var f = new CastrumFixture(false, alliance: AlZahbiCatalog.Definition);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4DA4, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x7777, f.Center));
        f.Frame(0);
        Check(f.Native.AlZahbiDrawEnemies().Count() == 2, "AlZahbi pre-pull single module pass");
        f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        Check(f.Native.AlZahbiDrawEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 30, 1, 30, 1 }),
            "AlZahbi two passes preserve exact source OID order and exclude unknown");
        var ai = new AIHints();
        foreach (var actor in f.Session.World.Actors.Where(a => a.OID != 0))
            ai.PotentialTargets.Add(new(actor, -3, false));
        typeof(BossMod.Dawntrail.Alliance.A31AlZahbi.A31AlZahbi)
            .GetMethod("CalculateModuleAIHints", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(f.Source, [0, f.Viewer, default(PartyRolesConfig.Assignment), ai]);
        Check(ai.PotentialTargets.All(t => t.Priority == f.Native.TargetPriority(f.Native.Actors[t.Actor.InstanceID].Actor)),
            "AlZahbi module assigns every potential target zero including unlisted OIDs");
    }

    private static void AlZahbiQueues()
    {
        using var f = new CastrumFixture(alliance: AlZahbiCatalog.Definition);
        for (var i = 0; i < 5; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, f.Center)
                with { Cast = f.Spell(50086, total: 9 - i) });
        f.Frame(0);
        Check(f.Native.Casts.Count(c => c.Rule.Component == "TranscendentShot") == 5
            && f.Native.Visible(f.NativeViewer).Count(a => a.Cast.Rule.Component == "TranscendentShot") == 4,
            "AlZahbi TranscendentShot unsorted first four retain hidden fifth");
        f.Change(30, a => a with { Cast = null }); f.Frame(1);
        Check(f.Native.Visible(f.NativeViewer).Last().Cast.Source.Actor.Id == 34, "AlZahbi hidden fifth promoted on ordinary Finish");
        f.Change(20, a => a with { Cast = f.Spell(50098, 2) }); f.Frame(2);
        f.Change(20, a => a with { Cast = f.Spell(50099, 3) }); f.Frame(3);
        Check(f.Native.Casts.Count(c => c.Rule.Component == "ShadowSlash") == 1,
            "AlZahbi grouped actions share original component and consume prior watched Finish");
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        Check(!f.Native.Casts.Any(c => c.Rule.Component == "ShadowSlash"), "AlZahbi grouped second action Finish clears same caster");
    }
}
