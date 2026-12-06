using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunFalseIdolFull(Action<string, Action> run)
    {
        foreach (var component in new[] { "MadeMagic", "ScreamingScoreEminence", "ScatteredMagic", "DarkerNote", "HeavyArms1", "HeavyArms2" })
            run("FalseIdol source full standard cold raw Finish " + component, () => FalseIdolFullStandard(component));
        run("FalseIdol source full two phases Keep originals ordering no cold model history", FalseIdolFullPhases);
        run("FalseIdol source full null cached second boss completes same frame before discovery", FalseIdolFullNullBoss);
        run("FalseIdol source full hot interference lighter motion icon target and actual Effect", FalseIdolFullLighter);
        run("FalseIdol source full phase two map arena holes Crash Uneven Towerfall Finish queues", FalseIdolFullArena);
        run("FalseIdol source full Distortion first eye ninety degree facing directions", FalseIdolFullGaze);
        run("FalseIdol source full Shockwave exact walls movements immunity and independent Finish Effect", FalseIdolFullKnockback);
        run("FalseIdol source full Energy original timeline duplicates actual Effect union and cold no history", FalseIdolFullEnergy);
        run("FalseIdol source full Party64 Icon mask old submission status59 phase cold immunity", FalseIdolFullParty);
        run("FalseIdol source full distinct Created Model EAnim Icon Timeline and Effect actor filters", FalseIdolFullFilters);
        run("FalseIdol source full inactive P1 Energy Timeline not cold replayed and Pet physical status cold replay", FalseIdolFullColdEvents);
        run("FalseIdol source full overlapping KB no wall hit exact local Bounds ray fallback", FalseIdolFullWallFallback);
    }

    private static CastrumFixture FalseIdolFixture(bool combat = true) => new(combat, alliance: FalseIdolCatalog.Definition);

    private static MechanicEventActionEffect FalseIdolEffect(ulong source, uint action, Vector3? point = null)
        => new(source, 1, action, 0, 0, point ?? FalseIdolArena.OriginalCenter, 0, 0, 0, []);

    private static void FalseIdolP2(CastrumFixture f)
    {
        f.Actors.Add(Cll1Fixture.Actor(2, 0x3190, f.Center));
        f.Frame(0);
        f.Change(1, a => a with { Dead = true });
        f.Frame(1);
        Check(f.Native.Active && f.Native.AlliancePhase == 1 && f.Native.ActiveRules.Count() == 14, "FalseIdol actual second phase");
    }

    private static void FalseIdolFullStandard(string component)
    {
        using var f = FalseIdolFixture(false);
        var rule = FalseIdolCatalog.Definition.Rules.Single(r => r.Component == component);
        if (component.StartsWith("HeavyArms"))
        {
            f.Change(1, a => a with { InCombat = true });
            FalseIdolP2(f);
        }
        else
        {
            f.Change(20, a => a with { Cast = f.Spell(rule.Actions[0]) });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true }); f.Frame(1);
        }
        foreach (var action in rule.Actions)
        {
            var at = (f.Native.Now - START).TotalSeconds + 1;
            f.Change(20, a => a with { Cast = null }); f.Frame(at);
            f.Change(20, a => a with { Cast = f.Spell(action, at + 1, point: f.Center + new Vector3(8, 0, 9)) }); f.Frame(at + 1);
            f.Change(20, a => a with { Position = f.Center + new Vector3(-13, 0, 2), Rotation = 1.4f }); f.Frame(at + 2);
            f.Frame(at + 30);
            f.Change(20, a => a with { Cast = null }); f.Frame(at + 31);
            Check(!f.Native.Casts.Any(c => c.Rule == rule), "FalseIdol actual watched Finish");
        }
    }

    private static void FalseIdolFullPhases()
    {
        using var f = FalseIdolFixture();
        f.Actors.Add(Cll1Fixture.Actor(2, 0x3190, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(30, 0x318E, f.Center) with { AnimationState1 = 1 });
        f.Frame(0);
        Check(f.Native.FalseLighter.ExaflareCasters.Count == 0 && f.Native.FalseLighter.Lines.Count == 0, "FalseIdol no cold model history");
        f.Change(20, a => a with { Cast = f.Spell(23517, 1) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center) with { Cast = f.Spell(23516, 1, target: 101) });
        f.Frame(1);
        var kept = f.Native.Casts.ToArray();
        f.Change(1, a => a with { Hp = 0 });
        f.Frame(2);
        Check(f.Native.ActiveRules.Select(r => r.Component).SequenceEqual(new[] { "ScreamingScoreEminence", "DarkerNote", "MagicalInterference",
            "LighterNoteBait", "LighterNoteExaflare", "ArenaChanges", "Distortion", "UnevenFooting", "Crash", "HeavyArms1", "HeavyArms2", "ShockwaveKB", "Towerfall", "Energy" }),
            "FalseIdol retained component order");
        Check(kept.All(c => f.Native.Casts.Any(a => ReferenceEquals(c, a))), "FalseIdol retained casts not cold duplicated");
        f.Change(2, a => a with { Hp = 0 }); f.Frame(3);
        Check(f.Native.Active, "FalseIdol second phase ignores HP0");
        f.Actors.RemoveAll(a => a.Id == 2); f.Frame(4);
        Check(!f.Native.Active, "FalseIdol original second boss destroyed completes");
    }

    private static void FalseIdolFullNullBoss()
    {
        using var f = FalseIdolFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(2, 0x3190, f.Center));
        f.Change(1, a => a with { Dead = true }); f.Frame(1);
        Check(!f.Native.Active && f.Native.Completed, "FalseIdol same update does not discover late P2 before completion");
    }

    private static void FalseIdolFullLighter()
    {
        using var f = FalseIdolFixture(); f.Frame(0);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x318E, f.Center + Vector3.UnitX));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB169, f.Center));
        f.Frame(1, packet: new MechanicEventEObjAnimation(31, 1, 2), native: () => f.Region.EAnim(31, 0x00010002));
        f.Frame(2, packet: new MechanicEventIcon(1, 101, 100), native: () => f.Region.Icon(100, 1, 101));
        Check(f.Native.FalseLighter.Targets == 2, "FalseIdol icon uses target current slot");
        f.Change(30, a => a with { AnimationState1 = 1, Position = a.Position + Vector3.UnitY });
        f.Frame(3);
        Check(f.Native.FalseLighter.Lines.Count == 0, "FalseIdol Y motion gates exaflare");
        f.Frame(3);
        Check(f.Native.FalseLighter.Lines.Count == 2, "FalseIdol same timestamp real frame stops original");
        f.Frame(4, packet: FalseIdolEffect(20, 23513, point: f.Center + Vector3.UnitX),
            native: () => f.Region.Effect(20, 23513, position: f.Center + Vector3.UnitX));
        f.Frame(5, packet: FalseIdolEffect(20, 23509), native: () => f.Region.Effect(20, 23509));
    }

    private static void FalseIdolFullArena()
    {
        using var f = FalseIdolFixture(); FalseIdolP2(f);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB16C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EB16D, f.Center + new Vector3(8, 0, 9)));
        f.Frame(2, packet: new MechanicEventEObjAnimation(31, 4, 8), native: () => f.Region.EAnim(31, 0x00040008));
        void Map(double t, byte index, uint state) => f.Frame(t, packet: new MechanicEventMapEffect(index, state),
            native: () => f.Region.MapEffect(index, state));
        Map(3, 8, 0x00200010); Map(4, 1, 0x02000100); Map(5, 1, 0x00800001);
        Map(6, 1, 0x80004000); Map(7, 1, 0x20001000); Map(8, 1, 0x02000100); Map(9, 1, 0x08000001);
        foreach (var action in new uint[] { 23522, 23565, 23537, 23538, 23538, 23539, 23540 })
        {
            var t = (f.Native.Now - START).TotalSeconds + 1;
            f.Change(20, a => a with { Cast = f.Spell(action, t) }); f.Frame(t);
            f.Change(20, a => a with { Cast = null, Position = a.Position + Vector3.UnitX }); f.Frame(t + .5);
        }
        Map(30, 8, 0x00200010);
        f.Frame(31, packet: FalseIdolEffect(20, 23525), native: () => f.Region.Effect(20, 23525));
        Map(32, 9, 0x00200010);
    }

    private static void FalseIdolFullGaze()
    {
        using var f = FalseIdolFixture(); FalseIdolP2(f);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB16A, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(32, 0x1EB16B, f.Center + Vector3.UnitZ * 5));
        f.Frame(2, packet: new MechanicEventEObjAnimation(31, 1, 2), native: () => f.Region.EAnim(31, 0x00010002));
        f.Frame(3, packet: new MechanicEventEObjAnimation(32, 1, 2), native: () => f.Region.EAnim(32, 0x00010002));
        f.Change(100, a => a with { Rotation = -MathF.PI / 2 }); f.Frame(4);
        f.Frame(5, packet: FalseIdolEffect(20, 23532), native: () => f.Region.Effect(20, 23532));
        f.Frame(6, packet: FalseIdolEffect(20, 23531), native: () => f.Region.Effect(20, 23531));
    }

    private static void FalseIdolFullKnockback()
    {
        using var f = FalseIdolFixture(); FalseIdolP2(f);
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 3, HitboxRadius = .5f });
        f.Change(20, a => a with { Cast = f.Spell(23538, 2) }); f.Frame(2);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center + Vector3.UnitZ * 4) with { Cast = f.Spell(23538, 3) }); f.Frame(3);
        var expiry = f.Native.FalseShockwave.Casts[0].Activation;
        f.Change(100, a => a with { Statuses = [new(1209, 0, 100, expiry.AddSeconds(1)) { SlotIndex = 59 }] }); f.Frame(4);
        Check(!f.Native.FalseIdolMovements(f.NativeViewer).Any(), "FalseIdol real slot59 immunity");
        f.Change(100, a => a with { Statuses = [] }); f.Frame(5);
        f.Change(21, a => a with { Cast = null }); f.Frame(6);
        Check(f.Native.FalseShockwave.Casts.Count == 1, "FalseIdol Finish FIFO ignores matching caster");
        f.Frame(7, packet: FalseIdolEffect(20, 23538), native: () => f.Region.Effect(20, 23538));
        f.Change(20, a => a with { Cast = null }); f.Frame(8);
    }

    private static void FalseIdolFullEnergy()
    {
        using var f = FalseIdolFixture(); FalseIdolP2(f);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3192, f.Center + Vector3.UnitZ));
        f.Frame(2);
        void Timeline(double at, ushort id) => f.Frame(at, packet: new MechanicEventPlayActionTimeline(31, id),
            native: () => f.Region.PlayActionTimeline(31, id));
        Timeline(3, 0x11D2); Timeline(4, 0x11D2);
        Check(f.Native.HeavyEnergy.Count == 2, "FalseIdol repeated real timeline retains duplicate original");
        f.Change(31, a => a with { Position = a.Position + new Vector3(2, 0, 3), Rotation = .83f }); f.Frame(5);
        Timeline(6, 0x11E7);
        Check(f.Native.HeavyEnergy.Count == 1, "FalseIdol stop timeline consumes first original");
        f.Frame(7, packet: FalseIdolEffect(31, 23528), native: () => f.Region.Effect(31, 23528));
        Check(f.Native.HeavyEnergy.Count == 0, "FalseIdol actual Effect consumes first original");
        Timeline(8, 0x11D2);
        f.Actors.RemoveAll(a => a.Id == 31); f.Frame(9);
        Check(f.Native.HeavyEnergy.Count == 1 && f.Native.HeavyEnergy[0].Destroyed, "FalseIdol Destroy does not invent Energy stop");
    }

    private static void FalseIdolFullParty()
    {
        using var f = FalseIdolFixture();
        f.Actors.Add(Cll1Fixture.Actor(2, 0x3190, f.Center));
        foreach (var slot in new[] { 8, 23, 24, 63 })
        {
            var id = (ulong)(100 + slot);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center + Vector3.UnitX * 2) with { Kind = 1, SubKind = 4,
                Statuses = [new(1209, 0, id, START.AddSeconds(40)) { SlotIndex = 59 }] });
            f.Party.Add(new(slot, "", id));
        }
        f.Frame(0);
        f.Frame(1, packet: new MechanicEventIcon(1, 163, 100), native: () => f.Region.Icon(100, 1, 163));
        Check(f.Native.FalseLighter.Targets == 1UL << 63, "FalseIdol high slot icon target mask");
        f.Change(20, a => a with { Cast = f.Spell(23516, 2, target: 163) }); f.Frame(2);
        Check(f.Native.DamageForHost(f.NativeViewer).Single().Mask == 1UL << 63, "FalseIdol high slot tankbuster mask");
        f.Change(1, a => a with { Dead = true }); f.Frame(3);
        Check(f.Native.FalseLighter.Targets == 0 && f.Native.ImmuneAt(63, START.AddSeconds(30)),
            "FalseIdol new bait mask and real physical slot59 cold replay");
        f.Change(163, a => a with { Statuses = [] }); f.Frame(4);
        Check(!f.Native.ImmuneAt(63, START.AddSeconds(30)), "FalseIdol Lose clears immunity class");
    }

    private static void FalseIdolFullFilters()
    {
        using var f = FalseIdolFixture(); FalseIdolP2(f);
        f.Actors.Add(Cll1Fixture.Actor(31, 0x1EB169, f.Center) with { Kind = 2, SubKind = 2 });
        f.Actors.Add(Cll1Fixture.Actor(32, 0x318E, f.Center) with { Kind = 2, SubKind = 2 });
        f.Actors.Add(Cll1Fixture.Actor(33, 0x318F, f.Center) with { Kind = 1, SubKind = 4 });
        f.Actors.Add(Cll1Fixture.Actor(34, 0x3192, f.Center) with { Kind = 2, SubKind = 2 });
        f.Frame(2);
        Check(f.Native.FalseLighter.BaitCasters.Count == 0, "FalseIdol Created excludes Player and Pet");
        f.Frame(3, packet: new MechanicEventEObjAnimation(31, 1, 2), native: () => f.Region.EAnim(31, 0x00010002));
        Check(f.Native.FalseInterference.Aoes.Count == 1, "FalseIdol EAnim includes Pet");
        f.Frame(4, packet: new MechanicEventIcon(1, 101, 32), native: () => f.Region.Icon(32, 1, 101));
        Check(f.Native.FalseLighter.Targets == 2, "FalseIdol Icon includes Pet");
        f.Change(32, a => a with { AnimationState1 = 1 }); f.Frame(5);
        Check(f.Native.FalseLighter.Targets == 2 && f.Native.FalseLighter.Lines.Count == 0, "FalseIdol Model excludes Pet");
        f.Change(33, a => a with { AnimationState1 = 1 }); f.Frame(6);
        Check(f.Native.FalseLighter.Targets == 0 && f.Native.FalseLighter.Lines.Count == 2, "FalseIdol Model includes Player");
        f.Frame(7, packet: new MechanicEventPlayActionTimeline(34, 0x11D2), native: () => f.Region.PlayActionTimeline(34, 0x11D2));
        Check(f.Native.HeavyEnergy.Count == 1, "FalseIdol Timeline includes Pet");
        f.Frame(8, packet: FalseIdolEffect(34, 23528), native: () => f.Region.Effect(34, 23528));
        Check(f.Native.HeavyEnergy.Count == 1, "FalseIdol Effect excludes Pet");
    }

    private static void FalseIdolFullColdEvents()
    {
        using var f = FalseIdolFixture();
        f.Actors.Add(Cll1Fixture.Actor(2, 0x3190, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(34, 0x3192, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(163, 0x318E, f.Center) with { Kind = 2, SubKind = 2,
            Statuses = [new(1209, 0, 163, START.AddSeconds(40)) { SlotIndex = 59 }] });
        f.Party.Add(new(63, "", 163));
        f.Frame(0);
        f.Frame(1, packet: new MechanicEventPlayActionTimeline(34, 0x11D2), native: () => f.Region.PlayActionTimeline(34, 0x11D2));
        Check(f.Native.HeavyEnergy.Count == 0, "FalseIdol P1 has no Energy consumer");
        f.Change(1, a => a with { Dead = true }); f.Frame(2);
        Check(f.Native.HeavyEnergy.Count == 0 && f.Native.ImmuneAt(63, START.AddSeconds(30)),
            "FalseIdol new P2 Energy empty and cold Pet status physically replayed");
    }

    private static void FalseIdolFullWallFallback()
    {
        using var f = FalseIdolFixture(); FalseIdolP2(f);
        var origin = new Vector3(-713.123f, 0, -710.789f);
        f.Change(100, a => a with { Position = new(-690.8773803710938f, 0, -683.1439208984375f), HitboxRadius = .5f });
        f.Change(20, a => a with { Cast = f.Spell(23538, 2, point: origin), Position = origin }); f.Frame(2);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, origin) with { Cast = f.Spell(23538, 3, point: origin) }); f.Frame(3);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        Check(f.Native.FalseIdolMovements(f.NativeViewer).Single().To == new Vector3(-684.323486328125f, 0, -674.9992065429688f),
            "FalseIdol square Bounds ray retains exact source float endpoint");
    }
}
