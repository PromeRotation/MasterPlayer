using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDawntrailExtremeP2(Action<string, Action> run)
    {
        run("DawntrailExtremeP2 Lumina client CFC BNpcName and Action CastTime verification", DawntrailExtremeP2Client);
        run("DawntrailExtremeP2 Ex3QueenEternal arenas aethertithe wind earth ice p2 parity", Ex3QueenEternalFullTest);
        run("DawntrailExtremeP2 Ex3QueenEternal cold activation p2 survival and wipe reset", Ex3QueenEternalColdReset);
        run("DawntrailExtremeP2 Ex4Zelenia p1 barricade p2 tiles thunder towers banish parity", Ex4ZeleniaFullTest);
        run("DawntrailExtremeP2 Ex4Zelenia cold activation phase transitions and wipe reset", Ex4ZeleniaColdReset);
    }

    private static void DawntrailExtremeP2Client()
    {
        Initialize();
        var cfc1017 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1017);
        var cfc1031 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(1031);
        Check(cfc1017.HasValue && cfc1017.Value.TerritoryType.RowId == 1243, "Lumina CFC 1017 -> Territory 1243");
        Check(cfc1031.HasValue && cfc1031.Value.TerritoryType.RowId == 1271, "Lumina CFC 1031 -> Territory 1271");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13029) is { } n3 && !string.IsNullOrEmpty(n3.Singular.ToString()), "Lumina BNpcName 13029 Ex3QueenEternal");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(13861) is { } n4 && !string.IsNullOrEmpty(n4.Singular.ToString()), "Lumina BNpcName 13861 Ex4Zelenia");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [41013u] = 10, [41042u] = 10,
            [43187u] = 7, [43188u] = 7, [43191u] = 62, [43192u] = 62,
            [43193u] = 4, [43540u] = 4, [43541u] = 4, [43542u] = 4, [43543u] = 4, [43544u] = 4,
            [43448u] = 7, [43449u] = 7, [43231u] = 7, [43233u] = 7, [43545u] = 4,
        };
        foreach (var (aid, extra) in expectedExtra)
            Check(Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid) is { } r && r.ExtraCastTime100ms == extra,
                $"Lumina Action {aid} ExtraCastTime100ms == {extra}");

        foreach (var def in new[] { DawntrailExtremeCatalog.Ex3QueenEternal, DawntrailExtremeCatalog.Ex4Zelenia })
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        }
    }

    // ==================== Ex3QueenEternal ====================
    private static void Ex3Director(CastrumFixture f, double at, uint param1)
        => f.Frame(at, packet: new MechanicEventDirectorUpdate(0, 0x8000000Du, param1, 0, 0, 0),
            native: () => f.Region.Director(0x8000000Du, param1));

    private static void Ex4Pate(CastrumFixture f, double at, ulong sourceId, ushort id)
        => f.Frame(at, packet: new MechanicEventPlayActionTimeline(sourceId, id),
            native: () => f.Region.PlayActionTimeline(sourceId, id));

    private static void DtExIcon(CastrumFixture f, double at, uint icon, ulong sourceId, ulong targetId)
        => f.Frame(at, packet: new MechanicEventIcon(icon, targetId, sourceId),
            native: () => f.Region.Icon(sourceId, icon, targetId));

    private static void Ex3QueenEternalColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex3QueenEternal, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex3QueenEternal inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.EndwalkerExtremePhase == 0, "Ex3QueenEternal active in P0");

        AfMap(f, 0.3, 0x08, 0x01000080u);
        f.Frame(0.4);
        Check(f.Native.Center == new Vector3(100f, 0f, 110f), "Ex3QueenEternal HalfBounds center applied");

        // Trigger P0 -> P1 transition via Hp==1 && Cast 41034
        f.Change(1, a => a with { Hp = 1, Cast = f.Spell(41034u, 0.5, 10f, f.Center, 1) });
        f.Frame(0.6);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Native.Center == new Vector3(100f, 0f, 110f),
            "Ex3QueenEternal transitioned to P2 keeping ArenaChanges state");

        // BossP1 disappears/dies while BossP2 is alive -> encounter must stay Active!
        f.Actors.Add(Cll1Fixture.Actor(200u, 0x4678u, f.Center) with { InCombat = true, Targetable = true });
        f.Frame(0.7);
        f.Change(1, a => a with { Dead = true, Targetable = false, Cast = null });
        f.Frame(0.8);
        Check(f.Native.Active, "Ex3QueenEternal stays Active while BossP2 alive");

        // Wipe reset restores NormalBounds & phase 0
        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && f.Native.EndwalkerExtremePhase == 0 && f.Native.Center == f.Center && f.Native.SampleRadius == 20f,
            "Ex3QueenEternal wipe resets phase and arena");

        f.Actors.RemoveAll(a => a.Id is 1 or 200u);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x4677u, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0, "Ex3QueenEternal reactivated cleanly after wipe");
    }

    private static void Ex3QueenEternalFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex3QueenEternal);
        f.Frame(0.1);

        // 1. ArenaChanges (Director + HalfBounds)
        Ex3Director(f, 0.2, 0x02u); // Wind
        Ex3Director(f, 0.3, 0x04u); // First Earth skipped
        Ex3Director(f, 0.4, 0x04u); // Second Earth applied
        Ex3Director(f, 0.5, 0x08u); // Ice
        AfMap(f, 0.6, 0x08, 0x01000080u); // Half
        AfMap(f, 0.7, 0x08, 0x02000001u); // Normal
        Ex3Director(f, 0.8, 0x01u);

        // 2. Aethertithe + Retribute
        ActivateEwExSource(f, "Aethertithe");
        ActivateEwExSource(f, "Retribute");
        AfMap(f, 0.9, 0x00, 0x04000100u);
        f.Frame(1.0);
        f.EffectAt(1.1, 40974u, 1u, 0u, f.Center);
        f.EffectAt(1.2, 40978u, 20u, 102u, f.Center);
        DeactivateEwExSource(f, "Aethertithe");
        DeactivateEwExSource(f, "Retribute");

        // 3. ProsecutionOfWar (TankSwap)
        ActivateEwExSource(f, "ProsecutionOfWar");
        f.Change(1, a => a with { TargetId = 100u, Cast = f.Spell(40970u, 1.3, 5f, f.Center, 100u) });
        f.Frame(1.4);
        f.EffectAt(1.5, 40970u, 1u, 100u, f.Center);
        f.Change(1, a => a with { TargetId = 101u, Cast = null });
        f.Frame(1.6);
        f.EffectAt(1.7, 40971u, 1u, 101u, f.Center);
        DeactivateEwExSource(f, "ProsecutionOfWar");

        // 4. DivideAndConquerBait + AOE + LegitimateForce
        ActivateEwExSource(f, "DivideAndConquerBait");
        ActivateEwExSource(f, "DivideAndConquerAOE");
        DtExIcon(f, 1.8, 521u, 1u, 100u);
        f.Frame(1.9);
        f.EffectAt(2.0, 40984u, 20u, 100u, f.Center);
        f.Change(20u, a => a with { Cast = f.Spell(30505u, 2.1, 3f, f.Center, 20u) });
        f.Frame(2.2);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "DivideAndConquerBait");
        DeactivateEwExSource(f, "DivideAndConquerAOE");

        ActivateEwExSource(f, "LegitimateForce");
        f.Change(1, a => a with { Cast = f.Spell(40990u, 2.3, 8f, f.Center, 1u) });
        f.Frame(2.4);
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(2.5, 40990u, 1u, 0u, f.Center);
        f.Frame(2.6);
        f.EffectAt(2.7, 40993u, 1u, 0u, f.Center);
        DeactivateEwExSource(f, "LegitimateForce");

        // 5. Wind: Aeroquell + Twister + MissingLink + WindOfChange
        Ex3Director(f, 2.8, 0x02u);
        ActivateEwExSource(f, "Aeroquell");
        ActivateEwExSource(f, "AeroquellTwister");
        ActivateEwExSource(f, "MissingLink");
        ActivateEwExSource(f, "WindOfChange");
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x467Cu, f.Center + new Vector3(5f, 0f, 0f)));
        f.Change(20u, a => a with { Cast = f.Spell(40997u, 2.9, 5f, f.Center, 102u) });
        f.Change(100u, a => a with { Tethers = [new ReplayTether((ushort)163, 102u)], Position = f.Center + new Vector3(-2f, 0f, -15f) });
        AfTether(f, 2.95, 100u, 163u, 102u);
        EwExStatus(f, 3.0, 100u, 4190u, 0, 8f, true);
        f.Frame(3.1);
        f.EffectAt(3.2, 40997u, 20u, 102u, f.Center);
        f.EffectAt(3.25, 40996u, 20u, 100u, f.Center);
        f.Change(20u, a => a with { Cast = null });
        f.Change(100u, a => a with { Tethers = [] });
        DeactivateEwExSource(f, "Aeroquell");
        DeactivateEwExSource(f, "AeroquellTwister");
        DeactivateEwExSource(f, "MissingLink");
        DeactivateEwExSource(f, "WindOfChange");

        // 6. Earth: VirtualShiftEarth + Towers + Gravity + Meteor + WeightyBlow
        Ex3Director(f, 3.3, 0x04u);
        ActivateEwExSource(f, "VirtualShiftEarth");
        EwExStatus(f, 3.35, 100u, 3770u, 0x15E, 10f, true);
        ActivateEwExSource(f, "LawsOfEarthBurst1");
        f.Frame(3.4);
        f.EffectAt(3.45, 41001u, 20u, 100u, f.Center);
        DeactivateEwExSource(f, "LawsOfEarthBurst1");

        ActivateEwExSource(f, "LawsOfEarthBurst2");
        ActivateEwExSource(f, "GravityPillar");
        ActivateEwExSource(f, "GravityRay");
        f.Change(20u, a => a with { Cast = f.Spell(41004u, 3.5, 8f, f.Center, 101u) });
        f.Change(103u, a => a with { Tethers = [new ReplayTether((ushort)17, 1u)] });
        AfTether(f, 3.55, 103u, 17u, 1u);
        f.Frame(3.6);
        f.EffectAt(3.65, 41004u, 20u, 101u, f.Center);
        f.EffectAt(3.7, 41005u, 20u, 103u, f.Center);
        f.Change(20u, a => a with { Cast = null });
        f.Change(103u, a => a with { Tethers = [] });
        DeactivateEwExSource(f, "GravityPillar");
        DeactivateEwExSource(f, "GravityRay");
        DeactivateEwExSource(f, "LawsOfEarthBurst2");

        ActivateEwExSource(f, "MeteorImpact");
        ActivateEwExSource(f, "WeightyBlow");
        f.Change(100u, a => a with { Position = new Vector3(92f, 0f, 94f) });
        AfIcon(f, 3.75, 559u, 100u);
        f.Frame(3.8);
        f.Actors.Add(Cll1Fixture.Actor(35u, 0x467Du, new Vector3(92f, 0f, 90f)));
        f.EffectAt(3.85, 41007u, 35u, 100u, new Vector3(92f, 0f, 90f));
        f.Change(1, a => a with { Cast = f.Spell(41011u, 3.9, 5f, f.Center, 1u) });
        f.Frame(4.0);
        f.Change(1, a => a with { Cast = null });
        f.EffectAt(4.05, 41012u, 35u, 100u, f.Center);
        f.EffectAt(4.1, 41010u, 35u, 0u, f.Center);
        DeactivateEwExSource(f, "MeteorImpact");
        DeactivateEwExSource(f, "WeightyBlow");
        DeactivateEwExSource(f, "VirtualShiftEarth");

        // 7. Coronation + AtomicRay + AbsoluteAuthority
        Ex3Director(f, 4.15, 0x01u);
        ActivateEwExSource(f, "Coronation");
        ActivateEwExSource(f, "AtomicRay");
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x467Bu, f.Center + new Vector3(-8f, 0f, 0f)));
        f.Change(100u, a => a with { Tethers = [new ReplayTether((ushort)271, 40u)] });
        AfTether(f, 4.2, 100u, 271u, 40u);
        f.Change(101u, a => a with { Tethers = [new ReplayTether((ushort)270, 40u)] });
        AfTether(f, 4.21, 101u, 270u, 40u);
        f.Change(20u, a => a with { Cast = f.Spell(40982u, 4.25, 6f, f.Center, 104u) });
        f.Frame(4.3);
        f.EffectAt(4.35, 40980u, 40u, 0u, f.Center);
        f.EffectAt(4.36, 40982u, 20u, 104u, f.Center);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "Coronation");
        DeactivateEwExSource(f, "AtomicRay");

        ActivateEwExSource(f, "AbsoluteAuthorityExpansionBoot");
        ActivateEwExSource(f, "AbsoluteAuthorityHeel");
        ActivateEwExSource(f, "AbsoluteAuthorityKnockback");
        EwExStatus(f, 4.4, 102u, 4186u, 0, 10f, true); // flare ignored by default
        EwExStatus(f, 4.41, 103u, 4187u, 0, 10f, true); // boot stack
        AfIcon(f, 4.42, 55u, 100u);
        f.Change(20u, a => a with { Cast = f.Spell(41029u, 4.45, 15f, f.Center, 20u) });
        f.Frame(4.5);
        f.EffectAt(4.55, 41031u, 20u, 103u, f.Center);
        f.EffectAt(4.56, 41032u, 20u, 100u, f.Center);
        f.EffectAt(4.57, 41029u, 20u, 0u, f.Center);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "AbsoluteAuthorityExpansionBoot");
        DeactivateEwExSource(f, "AbsoluteAuthorityHeel");
        DeactivateEwExSource(f, "AbsoluteAuthorityKnockback");

        // 8. Ice: VirtualShiftIce + LawsOfIce + Rush + IceDart + RaisedTribute
        Ex3Director(f, 4.6, 0x08u);
        ActivateEwExSource(f, "VirtualShiftIce");
        AfMap(f, 4.65, 0x04, 0x00200010u);
        AfMap(f, 4.66, 0x05, 0x00800004u);
        ActivateEwExSource(f, "LawsOfIce");
        AfIcon(f, 4.7, 554u, 100u);
        f.Frame(4.75);
        Check(f.Native.EndwalkerExtremeSpecialMode(f.Native.Actors[100u])?.Mode == "Freezing", "Ex3QueenEternal LawsOfIce SpecialMode");
        EwExStatus(f, 4.8, 100u, 2540u, 0, 4f, false);
        f.EffectAt(4.82, 41014u, 20u, 0u, f.Center);
        DeactivateEwExSource(f, "LawsOfIce");

        ActivateEwExSource(f, "Rush");
        var p1 = Cll1Fixture.Actor(45u, 0x4680u, new Vector3(95f, 0f, 114f)) with { Cast = f.Spell(41015u, 4.85, 12f, f.Center, 45u) };
        f.Actors.Add(p1);
        f.Change(45u, a => a with { Tethers = [new ReplayTether((ushort)57, 100u)] });
        AfTether(f, 4.9, 45u, 57u, 100u);
        f.Frame(4.95);
        f.Change(45u, a => a with { Cast = null, Tethers = [new ReplayTether((ushort)1, 100u)] });
        AfTether(f, 5.0, 45u, 1u, 100u);
        f.EffectAt(5.05, 41017u, 45u, 0u, f.Center);
        DeactivateEwExSource(f, "Rush");

        ActivateEwExSource(f, "IceDart");
        ActivateEwExSource(f, "RaisedTribute");
        f.Change(104u, a => a with { Tethers = [new ReplayTether((ushort)89, 1u)] });
        AfTether(f, 5.1, 104u, 89u, 1u);
        DtExIcon(f, 5.12, 524u, 20u, 105u);
        f.Frame(5.15);
        f.EffectAt(5.2, 41023u, 20u, 104u, f.Center);
        f.EffectAt(5.21, 41024u, 20u, 0u, f.Center);
        DeactivateEwExSource(f, "IceDart");
        DeactivateEwExSource(f, "RaisedTribute");
        DeactivateEwExSource(f, "VirtualShiftIce");
        Ex3Director(f, 5.25, 0x01u);

        // 9. Phase 2: RadicalShift + DimensionalDistortion + TyrannysGrasp + RoyalBanishment
        f.Actors.Add(Cll1Fixture.Actor(200u, 0x4678u, f.Center) with { InCombat = true, Targetable = true });
        f.Change(1, a => a with { Hp = 1, Cast = f.Spell(41034u, 5.3, 10f, f.Center, 1) });
        f.Frame(5.35);
        f.Change(1, a => a with { Cast = null });

        ActivateEwExSource(f, "RadicalShift");
        ActivateEwExSource(f, "RadicalShiftAOE");
        AfMap(f, 5.4, 0x09, 0x00020001u);
        AfMap(f, 5.41, 0x0C, 0x08000400u);
        f.Change(20u, a => a with { Cast = f.Spell(41040u, 5.45, 10f, f.Center, 102u) });
        f.Frame(5.5);
        Ex3Director(f, 5.55, 0x02u);
        f.EffectAt(5.6, 41040u, 20u, 102u, f.Center);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "RadicalShift");
        DeactivateEwExSource(f, "RadicalShiftAOE");
        Ex3Director(f, 5.65, 0x01u);

        ActivateEwExSource(f, "DimensionalDistortion");
        f.Change(20u, a => a with { Cast = f.Spell(41043u, 5.7, 5f, f.Center, 20u) with { Rotation = 0f } });
        f.Frame(5.75);
        f.Change(20u, a => a with { Cast = null });
        f.EffectAt(5.8, 41043u, 20u, 0u, f.Center);
        f.Frame(5.85);
        DeactivateEwExSource(f, "DimensionalDistortion");

        ActivateEwExSource(f, "TyrannysGraspAOE");
        ActivateEwExSource(f, "TyrannysGraspTowers");
        f.Change(20u, a => a with { Cast = f.Spell(41047u, 5.9, 6.2f, f.Center + new Vector3(-5f, 0f, 5f), 20u) });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, f.Center + new Vector3(5f, 0f, 5f))
            with { Cast = f.Spell(30418u, 5.9, 8.9f, f.Center + new Vector3(5f, 0f, 5f), 21u) });
        f.Frame(5.95);
        f.Change(20u, a => a with { Cast = null });
        f.EffectAt(6.0, 41047u, 20u, 100u, f.Center + new Vector3(-5f, 0f, 5f), 100u);
        f.Frame(6.05);
        DeactivateEwExSource(f, "TyrannysGraspAOE");
        DeactivateEwExSource(f, "TyrannysGraspTowers");

        ActivateEwExSource(f, "RoyalBanishment");
        DtExIcon(f, 6.1, 572u, 20u, 105u);
        f.Frame(6.15);
        f.EffectAt(6.2, 41051u, 20u, 0u, f.Center);
        DeactivateEwExSource(f, "RoyalBanishment");
    }

    // ==================== Ex4Zelenia ====================
    private static void Ex4ZeleniaColdReset()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex4Zelenia, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "Ex4Zelenia inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null && f.Native.EndwalkerExtremePhase == 0, "Ex4Zelenia active in P0");

        f.Change(1, a => a with { Cast = f.Spell(43189u, 0.3, 3f, f.Center, 1) });
        f.Frame(0.4);
        Check(f.Native.EndwalkerExtremePhase == 1 && f.Source!.StateMachine.ActivePhaseIndex == 1, "Ex4Zelenia transitioned to Phase 1 (Blessed Barricade)");

        f.Change(1, a => a with { Cast = f.Spell(43191u, 0.5, 9.2f, f.Center, 1) });
        f.Frame(0.6);
        Check(f.Native.EndwalkerExtremePhase == 2 && f.Source!.StateMachine.ActivePhaseIndex == 2
            && f.Native.EwExHas("ArenaChanges") && f.Native.EwExHas("FloorTiles"), "Ex4Zelenia transitioned to Phase 2");

        AfMap(f, 0.7, 0x01, 0x00020001u);
        AfMap(f, 0.71, 0x04, 0x00800040u);
        f.Frame(0.8);
        Check(f.Source!.Arena.Bounds.Contains(new(10f, 0f)) && !f.Source!.Arena.Bounds.Contains(default), "Ex4Zelenia DonutArena active");

        f.Frame(1.0, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && f.Native.EndwalkerExtremePhase == 0 && f.Native.Center == f.Center && f.Native.SampleRadius == 16f,
            "Ex4Zelenia wipe resets phase and arena");

        f.Actors.RemoveAll(a => a.Id == 1);
        f.Frame(1.2, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x47C6u, f.Center) with { InCombat = true });
        f.Frame(1.5);
        Check(f.Native.Active && f.Native.EndwalkerExtremePhase == 0, "Ex4Zelenia reactivated cleanly after wipe");
    }

    private static void Ex4ZeleniaFullTest()
    {
        using var f = EwExFixture(DawntrailExtremeCatalog.Ex4Zelenia);
        f.Frame(0.1);

        // 1. P1: Shock + Towers1 + SpecterOfTheLost + EscelonsFall + StockBreak
        ActivateEwExSource(f, "Towers1");
        ActivateEwExSource(f, "ShockSpread");
        AfIcon(f, 0.2, 581u, 100u);
        AfIcon(f, 0.21, 580u, 101u);
        f.Change(20u, a => a with { Cast = f.Spell(43226u, 0.25, 7f, f.Center + new Vector3(5f, 0f, 0f), 20u) });
        f.Frame(0.3);
        ActivateEwExSource(f, "ShockAOE");
        f.EffectAt(0.35, 43170u, 100u, 0u, f.Actors.First(a => a.Id == 100u).Position);
        f.EffectAt(0.36, 43177u, 101u, 0u, f.Actors.First(a => a.Id == 101u).Position);
        f.Frame(0.4);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "Towers1");
        DeactivateEwExSource(f, "ShockSpread");
        DeactivateEwExSource(f, "ShockAOE");

        ActivateEwExSource(f, "SpecterOfTheLost");
        f.Change(100u, a => a with { Tethers = [new ReplayTether((ushort)89, 1u)] });
        AfTether(f, 0.5, 100u, 89u, 1u);
        f.Frame(0.55);
        f.Change(100u, a => a with { Tethers = [] });
        f.EffectAt(0.6, 43168u, 20u, 100u, f.Center);
        DeactivateEwExSource(f, "SpecterOfTheLost");

        ActivateEwExSource(f, "EscelonsFall");
        EwExStatus(f, 0.65, 1u, 2970u, 0x2F6, 13f, true);
        EwExStatus(f, 0.66, 1u, 2970u, 0x2F7, 13f, true);
        f.Frame(0.7);
        for (var i = 0; i < 4; ++i)
            f.EffectAt(0.72 + i * 0.01, 43183u, 20u, 100u + (ulong)i, f.Center);
        f.Frame(0.8);
        DeactivateEwExSource(f, "EscelonsFall");

        ActivateEwExSource(f, "StockBreak");
        AfIcon(f, 0.85, 590u, 102u);
        f.Frame(0.9);
        f.EffectAt(0.95, 43222u, 20u, 102u, f.Center);
        DeactivateEwExSource(f, "StockBreak");

        // 2. Phase 1: BlessedBarricade (RosebloodDrop + Towers2 + SpearpointPush)
        f.Change(1, a => a with { Cast = f.Spell(43189u, 1.0, 3f, f.Center, 1) });
        f.Frame(1.1);
        f.Change(1, a => a with { Cast = null });
        var roseDrop = Cll1Fixture.Actor(40u, 0x47C2u, f.Center + new Vector3(0f, 0f, -8f)) with { InCombat = true };
        f.Actors.Add(roseDrop);
        f.Actors.Add(Cll1Fixture.Actor(41u, 0x47CAu, f.Center + new Vector3(-8f, 0f, 0f)) with { Rotation = 0f });
        Ex4Pate(f, 1.15, 41u, 0x0C90);
        f.Change(41u, a => a with { Tethers = [new ReplayTether((ushort)17, 100u)] });
        AfTether(f, 1.2, 41u, 17u, 100u);
        AfIcon(f, 1.22, 23u, 100u);
        f.Change(20u, a => a with { Cast = f.Spell(43068u, 1.25, 6f, f.Center + new Vector3(6f, 0f, 0f), 20u) });
        f.Frame(1.3);
        Check(f.Native.TargetPriority(roseDrop) == 0, "Ex4Zelenia RosebloodDrop TargetPriority == 0");
        f.Change(20u, a => a with { Cast = f.Spell(43187u, 1.35, 2.2f, f.Center + new Vector3(-8f, 0f, 0f), 20u) });
        f.Frame(1.4);
        f.Change(20u, a => a with { Cast = null });
        f.Change(41u, a => a with { Tethers = [] });

        // 3. Phase 2: ArenaChanges, FloorTiles, ThunderII/III/IV/Slash, DonutSectorTowers, Emblazon, ThornyVine, BanishIII, ValorousAscension, HolyHazard
        f.Change(1, a => a with { Cast = f.Spell(43191u, 1.5, 9.2f, f.Center, 1) });
        f.Frame(1.6);
        f.Change(1, a => a with { Cast = f.Spell(43194u, 1.65, 3.7f, f.Center, 1) });
        f.Frame(1.7);
        f.Change(1, a => a with { Cast = null });
        AfMap(f, 1.75, 0x01, 0x00020001u);

        AfMap(f, 1.8, 0x04, 0x00800040u);
        AfMap(f, 1.81, 0x06, 0x00800040u);
        AfMap(f, 1.82, 0x0C, 0x00800040u);
        AfMap(f, 1.83, 0x0D, 0x00800040u);

        ActivateEwExSource(f, "ActiveTiles");
        ActivateEwExSource(f, "AlexandrianThunderII");
        AfIcon(f, 1.85, 167u, 1u);
        f.Frame(1.9);
        f.Change(20u, a => a with { Cast = f.Spell(43199u, 1.95, 5.7f, f.Center, 20u) with { Rotation = 0f } });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, f.Center) with { Cast = f.Spell(43199u, 1.95, 5.7f, f.Center, 21u) with { Rotation = 120f * MathF.PI / 180f } });
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x233Cu, f.Center) with { Cast = f.Spell(43199u, 1.95, 5.7f, f.Center, 22u) with { Rotation = -120f * MathF.PI / 180f } });
        f.Frame(2.0);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(22u, a => a with { Cast = null });
        f.Frame(2.05, packet: new MechanicEventActionEffect(20u, 1, 43199u, 0u, (uint)2.05, f.Center, 0, 0, 0x8000, []),
            native: () => f.Region.Effect(20u, 43199u, 0u, f.Center, (uint)2.05, 0x8000));
        f.Frame(2.1);
        DeactivateEwExSource(f, "AlexandrianThunderII");
        DeactivateEwExSource(f, "ActiveTiles");

        ActivateEwExSource(f, "ActiveTiles");
        ActivateEwExSource(f, "ThunderSlash");
        ActivateEwExSource(f, "AlexandrianThunderIV");
        f.Change(20u, a => a with { Cast = f.Spell(43451u, 2.2, 6.7f, f.Center, 20u) });
        f.Change(21u, a => a with { Cast = f.Spell(43216u, 2.2, 6.7f, f.Center, 21u) with { Rotation = 0f } });
        f.Frame(2.25);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        DeactivateEwExSource(f, "ActiveTiles");
        DeactivateEwExSource(f, "ThunderSlash");
        DeactivateEwExSource(f, "AlexandrianThunderIV");

        // DonutSectorTowers + Emblazon (Bloom III)
        ActivateEwExSource(f, "DonutSectorTowers");
        ActivateEwExSource(f, "Emblazon");
        AfMap(f, 2.3, 0x14, 0x00020001u);
        for (var i = 0; i < 4; ++i)
            AfMap(f, 2.31 + i * 0.01, (byte)(0x0E + i), 0x00800040u);
        for (var i = 0; i < 4; ++i)
            AfIcon(f, 2.36 + i * 0.01, 592u, 100u + (ulong)i);
        f.Frame(2.45);
        DeactivateEwExSource(f, "DonutSectorTowers");
        DeactivateEwExSource(f, "Emblazon");

        // ThornyVine + AlexandrianBanishIII + TargetHint
        var emblazonSrc = ActivateEwExSource(f, "Emblazon");
        f.Native.DtEx4SetEmblazonMechanic(false);
        emblazonSrc.GetType().GetField("Mechanic")!.SetValue(emblazonSrc, false);
        for (var i = 0; i < 4; ++i)
            AfIcon(f, 2.5 + i * 0.01, 592u, 100u + (ulong)i);
        AfIcon(f, 2.55, 596u, 104u);
        f.Frame(2.6);
        DeactivateEwExSource(f, "Emblazon");

        ActivateEwExSource(f, "ThornyVine");
        f.Change(100u, a => a with { Tethers = [new ReplayTether((ushort)18, 104u)] });
        AfTether(f, 2.65, 100u, 18u, 104u);
        f.Frame(2.7);
        ActivateEwExSource(f, "AlexandrianBanishIIITargetHint");
        ActivateEwExSource(f, "AlexandrianBanishIII");
        AfIcon(f, 2.75, 597u, 102u);
        f.Frame(2.8);
        DeactivateEwExSource(f, "ThornyVine");
        DeactivateEwExSource(f, "AlexandrianBanishIII");
        DeactivateEwExSource(f, "AlexandrianBanishIIITargetHint");

        // ValorousAscensionRect + HolyHazard
        ActivateEwExSource(f, "ValorousAscensionRect");
        var thorn1 = Cll1Fixture.Actor(60u, 0x47C7u, f.Center + new Vector3(-5f, 0f, 0f)) with { Rotation = 0f };
        var thorn2 = Cll1Fixture.Actor(61u, 0x47C7u, f.Center + new Vector3(5f, 0f, 0f)) with { Rotation = MathF.PI };
        f.Actors.Add(thorn1);
        f.Actors.Add(thorn2);
        Ex4Pate(f, 2.85, 60u, 0x11DB);
        Ex4Pate(f, 2.86, 61u, 0x11DB);
        f.Frame(2.9);
        DeactivateEwExSource(f, "ValorousAscensionRect");

        ActivateEwExSource(f, "HolyHazard");
        f.Change(20u, a => a with { Cast = f.Spell(43234u, 2.95, 7.7f, f.Center, 20u) with { Rotation = 0f } });
        f.Frame(3.0);
        f.Change(20u, a => a with { Cast = null });
        DeactivateEwExSource(f, "HolyHazard");
    }
}
