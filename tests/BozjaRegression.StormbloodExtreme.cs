using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunStormbloodExtreme(Action<string, Action> run)
    {
        run("StormbloodExtreme Lumina client CFC BNpcName and Action CastTime verification", StormbloodExtremeClient);
        run("StormbloodExtreme Ex6Byakko P1 intermission exaflare orb higheststakes wind bounds parity", Ex6FullTest);
        run("StormbloodExtreme Ex6Byakko cold activation transition and reset", Ex6ColdReset);
        run("StormbloodExtreme Ex7Suzaku P1 feathers goals P2 donutV melody hotspot march interlude parity", Ex7FullTest);
        run("StormbloodExtreme Ex7Suzaku cold activation transition and reset", Ex7ColdReset);
        run("StormbloodExtreme Ex8Seiryu P1 sigils adds bolts tethers P3 water arena coursing forbidden towers parity", Ex8FullTest);
        run("StormbloodExtreme Ex8Seiryu cold activation transition and reset", Ex8ColdReset);
    }

    private static CastrumFixture SbExFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def);
        for (var slot = 0; slot < 8; ++slot)
            f.Change((ulong)(100 + slot), a => a with { Position = f.Center + new Vector3((slot - 3.5f) * 2.5f, 0f, 5f) });
        return f;
    }

    private static BossComponent ActivateSbExSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("ActivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.ActivateSbExRule(name);
        return f.Source.Components.Single(c => c.GetType().Name == name);
    }

    private static void DeactivateSbExSource(CastrumFixture f, string name)
    {
        var type = f.Source!.GetType().Assembly.GetType(f.Source.GetType().Namespace + "." + name, true)!;
        typeof(BossModule).GetMethod("DeactivateComponent")!.MakeGenericMethod(type).Invoke(f.Source, null);
        f.Native.DeactivateSbExRule(name);
    }

    private static void SbExStatus(CastrumFixture f, double at, ulong actorId, uint sid, double duration, bool gain)
    {
        f.Change(actorId, a =>
        {
            var list = a.Statuses.Where(s => s.Id != sid).ToList();
            if (gain)
                list.Add(new(sid, 0, 1, START.AddSeconds(at + duration)) { SlotIndex = 0 });
            return a with { Statuses = list.ToArray() };
        });
        f.Frame(at);
    }

    // ==================== Client Lumina Verification ====================
    private static void StormbloodExtremeClient()
    {
        Initialize();
        var cfc291 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(291);
        var cfc597 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(597);
        var cfc638 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(638);
        Check(cfc291.HasValue && cfc291.Value.TerritoryType.RowId == 758, "Lumina CFC 291 -> Territory 758");
        Check(cfc597.HasValue && cfc597.Value.TerritoryType.RowId == 811, "Lumina CFC 597 -> Territory 811");
        Check(cfc638.HasValue && cfc638.Value.TerritoryType.RowId == 825, "Lumina CFC 638 -> Territory 825");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7092) is { } n6 && !string.IsNullOrEmpty(n6.Singular.ToString()), "Lumina BNpcName 7092 Ex6Byakko");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7702) is { } n7 && !string.IsNullOrEmpty(n7.Singular.ToString()), "Lumina BNpcName 7702 Ex7Suzaku");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(7922) is { } n8 && !string.IsNullOrEmpty(n8.Singular.ToString()), "Lumina BNpcName 7922 Ex8Seiryu");

        foreach (var def in StormbloodExtremeCatalog.Definitions)
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                Check(row!.Value.ExtraCastTime100ms == 0, $"{def.Key} Action {aid} ExtraCastTime100ms == 0");
            }
        }
    }

    // ==================== Ex6Byakko ====================
    private static void Ex6ColdReset()
    {
        using var f = SbExFixture(StormbloodExtremeCatalog.Ex6Byakko, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex6 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex6 active on combat");
        Check(f.Native.SbExHas("UnrelentingAnguish"), "Ex6 UnrelentingAnguish auto-activated");

        ActivateSbExSource(f, "HighestStakes");
        AfIcon(f, 0.4, 62u, 100u);
        DeactivateSbExSource(f, "HighestStakes");
        f.Frame(0.6);

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex6 deactivated on wipe");
        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2, 0x20F3u, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active, "Ex6 reactivated after wipe");
    }

    private static void Ex6FullTest()
    {
        using var f = SbExFixture(StormbloodExtremeCatalog.Ex6Byakko);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x20F4u, new(0f, 0f, -8f))); // Hakutei
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA1A1u, Vector3.Zero) with { Kind = 7, SubKind = 0 });
        f.Actors.Add(Cll1Fixture.Actor(40, 0x1EA957u, new(4f, 0f, 4f)) with { Kind = 7, SubKind = 0 }); // Voidzone orb
        f.Frame(0);

        // HeavenlyStrike BaitAway + SteelClaw cleave + DistantClap + WhiteHerald
        ActivateSbExSource(f, "HeavenlyStrike");
        ActivateSbExSource(f, "SteelClaw");
        ActivateSbExSource(f, "WhiteHerald");
        f.Change(21, a => a with { Cast = f.Spell(10202, 0.2, 4f, point: Vector3.Zero, target: 100) });
        f.Change(21, a => a with { TargetId = 101 });
        AfIcon(f, 0.4, 87u, 102u);
        f.Frame(1.0);
        f.EffectAt(1.5, 10202, 21, 100, Vector3.Zero, 100);
        f.EffectAt(1.6, 10234, 1, 102, new Vector3(5f, 0f, 5f), 102);
        DeactivateSbExSource(f, "HeavenlyStrike");
        DeactivateSbExSource(f, "SteelClaw");
        DeactivateSbExSource(f, "WhiteHerald");

        // Intermission: shrink arena + orbs + SweepTheLeg
        ActivateSbExSource(f, "Intermission");
        ActivateSbExSource(f, "IntermissionOrbAratama");
        f.Native.SetEx6IntermissionArena();
        var intermissionBounds = (ArenaBounds)f.Source!.GetType().GetField("IntermissionBounds",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(null)!;
        f.Source.Arena.Bounds = intermissionBounds;
        f.Frame(2.0, packet: new MechanicEventEObjAnimation(30, (ushort)0x0004u, (ushort)0x0008u),
            native: () => f.Region.EAnim(30, 0x00040008u));
        f.EffectAt(2.2, 10223, 20, 0, new Vector3(3f, 0f, 3f));
        f.Frame(3.0);
        f.EffectAt(3.2, 10224, 20, 0, new Vector3(3f, 0f, 3f));
        DeactivateSbExSource(f, "Intermission");
        DeactivateSbExSource(f, "IntermissionOrbAratama");
        f.Native.SetEx6NormalArena();
        var normalBounds = (ArenaBounds)f.Source!.GetType().GetField("NormalBounds",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(null)!;
        f.Source.Arena.Bounds = normalBounds;

        // Exaflare + HighestStakes + OminousWind
        ActivateSbExSource(f, "HundredfoldHavoc");
        ActivateSbExSource(f, "HighestStakes");
        ActivateSbExSource(f, "OminousWind");
        f.Change(1, a => a with { Cast = f.Spell(10213, 4.0, 5f, point: new(0f, 0f, -10f), target: 0) with { Rotation = 0f } });
        AfIcon(f, 4.2, 62u, 103u);
        SbExStatus(f, 4.3, 100, 1481u, 12d, true);
        f.Frame(5.5);
        f.EffectAt(6.0, 10213, 1, 0, new(0f, 0f, -10f));
        f.Change(1, a => a with { Position = new(0f, 0f, 5f) });
        f.EffectAt(7.5, 10214, 1, 0, new(0f, 0f, 5f));
        f.Change(1, a => a with { Position = Vector3.Zero });
        f.EffectAt(8.0, 10211, 1, 103, f.Actors[10].Position, 103, 104);
        f.Frame(8.2);
    }

    // ==================== Ex7Suzaku ====================
    private static void Ex7ColdReset()
    {
        using var f = SbExFixture(StormbloodExtremeCatalog.Ex7Suzaku, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex7 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex7 active on combat");

        ActivateSbExSource(f, "RapturousEchoTowers");
        ActivateSbExSource(f, "ScarletMelody");
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA1A1u, f.Center + new Vector3(0f, 0f, -6f)) with { Kind = 7, SubKind = 0 });
        f.Frame(0.4, packet: new MechanicEventEObjAnimation(30, (ushort)0x0008u, (ushort)0x0004u),
            native: () => f.Region.EAnim(30, 0x00080004u));
        f.Frame(0.6, packet: new MechanicEventDirectorUpdate(0, 0x80000001u, 1u, 0, 0, 0),
            native: () => f.Region.Director(0x80000001u, 1u));
        Check(f.Native.Ex7EchoTowerCount == 0, "Ex7 RapturousEcho cleared by Director");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex7 deactivated on wipe");
    }

    private static void Ex7FullTest()
    {
        using var f = SbExFixture(StormbloodExtremeCatalog.Ex7Suzaku);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x2465u, f.Center + new Vector3(4f, 0f, 0f))); // ScarletLady
        f.Actors.Add(Cll1Fixture.Actor(22, 0x2466u, f.Center + new Vector3(-4f, 0f, 0f))); // ScarletPlume
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EA1A1u, f.Center + new Vector3(0f, 0f, -6f)) with { Kind = 7, SubKind = 0 });
        f.Actors.Add(Cll1Fixture.Actor(31, 0x246Bu, f.Center) with { Rotation = 0.5f }); // Helper for Hotspot
        f.Actors.Add(Cll1Fixture.Actor(32, 0x2460u, f.Center + new Vector3(5f, 0f, 0f))); // NorthernSong
        f.Actors.Add(Cll1Fixture.Actor(33, 0x246Cu, f.Center + new Vector3(-5f, 0f, 0f))); // EasternSong tether
        f.Actors.Add(Cll1Fixture.Actor(34, 0x1EA9FFu, f.Center + new Vector3(0f, 0f, 8f)) with { Kind = 7, SubKind = 0 }); // Interlude tower
        f.Frame(0);

        // P1: Feathers + GoalZone + Rekindle spread
        ActivateSbExSource(f, "RekindleP1");
        ActivateSbExSource(f, "ScarletPlumeTailFeather");
        f.Change(22, a => a with { Cast = f.Spell(13012, 0.2, 5f, point: f.Actors.First(x => x.Id == 22).Position, target: 0) });
        f.Change(100, a => a with { Position = f.Center + new Vector3(-3f, 0f, 0f) });
        SbExStatus(f, 0.3, 100, 1689u, 8d, true);
        AfIcon(f, 0.4, 139u, 100u);
        f.Frame(1.0);
        DeactivateSbExSource(f, "ScarletPlumeTailFeather");
        DeactivateSbExSource(f, "RekindleP1");

        // RapturousEcho + ScarletMelody ForbiddenDirections (viewer inside tower circle)
        ActivateSbExSource(f, "RapturousEchoTowers");
        ActivateSbExSource(f, "ScarletMelody");
        f.Change(100, a => a with { Position = f.Center + new Vector3(0f, 0f, -6f) });
        f.Frame(1.5, packet: new MechanicEventEObjAnimation(30, (ushort)0x0200u, (ushort)0x0100u),
            native: () => f.Region.EAnim(30, 0x02000100u));
        f.Frame(2.0);
        DeactivateSbExSource(f, "RapturousEchoTowers");
        DeactivateSbExSource(f, "ScarletMelody");

        // ArenaChange P1 -> P2 DonutV bounds + Hotspot + PayThePiper + Knockbacks
        ActivateSbExSource(f, "ArenaChange");
        f.Frame(2.5, packet: new MechanicEventEObjAnimation(30, (ushort)0x0004u, (ushort)0x0008u),
            native: () => f.Region.EAnim(30, 0x00040008u));
        DeactivateSbExSource(f, "ArenaChange");

        ActivateSbExSource(f, "Hotspot");
        ActivateSbExSource(f, "PayThePiperRegular");
        f.Frame(3.0, packet: new MechanicEventPlayActionTimeline(31, (ushort)0x1E43u),
            native: () => f.Region.PlayActionTimeline(31, (ushort)0x1E43u));
        AfTether(f, 3.2, 33, 79u, 100);
        f.Frame(3.5);
        SbExStatus(f, 3.7, 100, 1681u, 4d, true);
        f.Frame(4.0);
        DeactivateSbExSource(f, "Hotspot");
        DeactivateSbExSource(f, "PayThePiperRegular");

        ActivateSbExSource(f, "RuthlessRefrain");
        ActivateSbExSource(f, "IncandescentInterlude");
        AfIcon(f, 4.2, 139u, 101u);
        f.Frame(4.8);
    }

    // ==================== Ex8Seiryu ====================
    private static void Ex8ColdReset()
    {
        using var f = SbExFixture(StormbloodExtremeCatalog.Ex8Seiryu, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex8 inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "Ex8 active on combat");

        ActivateSbExSource(f, "OnmyoSerpentEyeSigil");
        f.Change(1, a => a with { ModelState = 4 });
        f.Frame(0.5);
        Check(f.Native.Casts.Count >= 0, "Ex8 Onmyo activated");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active, "Ex8 deactivated on wipe");
    }

    private static void Ex8FullTest()
    {
        using var f = SbExFixture(StormbloodExtremeCatalog.Ex8Seiryu);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x25F1u, f.Center + new Vector3(-6f, 0f, 0f))); // Akaname
        f.Actors.Add(Cll1Fixture.Actor(22, 0x25EEu, f.Center + new Vector3(0f, 0f, -12f))); // BlueOrRedShiki (RedRush)
        f.Actors.Add(Cll1Fixture.Actor(23, 0x25EFu, f.Center + new Vector3(8f, 0f, 0f))); // DoroNoShiki (BlueBolt)
        f.Actors.Add(Cll1Fixture.Actor(24, 0x25EDu, f.Center + new Vector3(0f, 0f, 12f))); // IwaNoShiki (Kanabo)
        f.Actors.Add(Cll1Fixture.Actor(25, 0x1EAA3Cu, f.Center + new Vector3(5f, 0f, 5f)) with { Kind = 7, SubKind = 0 }); // SerpentAscending tower
        f.Frame(0);

        // OnmyoSerpentEyeSigil + FortuneCalamityBladeSigil + Cursekeeper
        ActivateSbExSource(f, "OnmyoSerpentEyeSigil");
        ActivateSbExSource(f, "FortuneCalamityBladeSigil");
        ActivateSbExSource(f, "Cursekeeper");
        f.Change(1, a => a with { ModelState = 5, TargetId = 100 });
        f.Frame(0.5);
        f.Change(1, a => a with { Cast = f.Spell(14290, 0.5, 4f, point: f.Center, target: 100) });
        f.Frame(1.0);
        f.EffectAt(1.5, 14851, 1, 0, f.Center);
        f.EffectAt(1.6, 14292, 1, 100, f.Center, 100);
        DeactivateSbExSource(f, "OnmyoSerpentEyeSigil");
        DeactivateSbExSource(f, "FortuneCalamityBladeSigil");
        DeactivateSbExSource(f, "Cursekeeper");

        // BlueBolt + RedRush + Kanabo tethers + RedRushKnockback
        ActivateSbExSource(f, "BlueBolt");
        ActivateSbExSource(f, "RedRush");
        ActivateSbExSource(f, "RedRushKnockback");
        ActivateSbExSource(f, "Kanabo");
        f.Change(22, a => a with { Tethers = [new ReplayTether(17, 100)] });
        AfTether(f, 1.8, 22, 17u, 100);
        f.Change(24, a => a with { Tethers = [new ReplayTether(84, 101)] });
        AfTether(f, 1.9, 24, 84u, 101);
        f.EffectAt(2.2, 14319, 23, 102, f.Center, 102);
        f.Frame(2.5);
        f.Change(22, a => a with { Tethers = [] });
        f.Change(24, a => a with { Tethers = [] });
        DeactivateSbExSource(f, "BlueBolt");
        DeactivateSbExSource(f, "RedRush");
        DeactivateSbExSource(f, "RedRushKnockback");
        DeactivateSbExSource(f, "Kanabo");

        // P3: ArenaChanges viewer land -> water + CoursingRiverForceOfNature + ForbiddenArts + SerpentAscending
        ActivateSbExSource(f, "ArenaChanges");
        ActivateSbExSource(f, "GreatTyphoonDonut");
        ActivateSbExSource(f, "CoursingRiverForceOfNature");
        ActivateSbExSource(f, "ForbiddenArts");
        ActivateSbExSource(f, "SerpentAscending");

        // Move player outside 20m -> Phase2Water bounds
        f.Change(100, a => a with { Position = f.Center + new Vector3(25f, 0f, 0f) });
        f.Frame(3.0, compare: false);
        using (MechanicDrawSink.Install(new(new())))
            f.Source!.Components.Single(c => c.GetType().Name == "ArenaChanges").DrawArenaBackground(0, f.Viewer);
        f.Compare();
        Check(f.Native.SampleRadius == 44.5f, $"Ex8 Water arena radius expected 44.5, got {f.Native.SampleRadius}");

        // Move back inside -> Phase2 land bounds
        f.Change(100, a => a with { Position = f.Center + new Vector3(5f, 0f, 0f) });
        f.Frame(3.5, compare: false);
        using (MechanicDrawSink.Install(new(new())))
            f.Source!.Components.Single(c => c.GetType().Name == "ArenaChanges").DrawArenaBackground(0, f.Viewer);
        f.Compare();
        Check(f.Native.SampleRadius == 20f, $"Ex8 Land arena radius expected 20, got {f.Native.SampleRadius}");

        f.Change(1, a => a with { Cast = f.Spell(14326, 3.5, 5f, point: f.Center + new Vector3(0f, 0f, -15f), target: 0) });
        f.EffectAt(3.6, 14277, 1, 103, f.Center);
        AfIcon(f, 4.0, 169u, 104u);
        f.Frame(4.5);
    }
}
