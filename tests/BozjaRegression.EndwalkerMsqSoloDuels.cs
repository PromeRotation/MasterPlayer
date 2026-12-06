using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerMsqSoloDuels(Action<string, Action> run)
    {
        run("EndwalkerMsqSoloDuels Lumina client Quest CFC BNpcName ExtraCastTime and bounds grid parity", EndwalkerMsqSoloDuelsClient);
        run("EndwalkerMsqSoloDuels Endwalker P1 P2 transition 23 components Puddles SilveredEdge AkhMorn parity", EndwalkerQuestFullTest);
        run("EndwalkerMsqSoloDuels Endwalker cold activation P1 wipe and P2 ZenosP2 completion reset", EndwalkerQuestColdReset);
        run("EndwalkerMsqSoloDuels WorthyOfHisBack 18 components DeathWall AfflatusAzem Parhelion Epea TrueHoly parity", WorthyOfHisBackFullTest);
        run("EndwalkerMsqSoloDuels WorthyOfHisBack cold activation and wipe reset", WorthyOfHisBackColdReset);
    }

    private static ReplayCast EwSpell(CastrumFixture f, uint action, double at, float total, float? rot = null, Vector3? point = null, ulong target = 100)
        => f.Spell(action, at, total, point, target) with { Rotation = rot ?? .47f };

    private static void EwSoloIcon(CastrumFixture f, double at, uint icon, ulong sourceId, ulong targetId)
        => f.Frame(at, packet: new MechanicEventIcon(icon, targetId, sourceId), native: () => f.Region.Icon(sourceId, icon, targetId));

    private static CastrumFixture EwSoloFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def);
        for (ulong id = 100u; id < 108u; ++id)
            f.Change(id, a => a with { HitboxRadius = 0.5f });
        f.Change(100u, a => a with
        {
            ClassJob = 19u,
            Position = f.Center + new Vector3(0f, 0f, 5f),
        });
        return f;
    }

    private static void EndwalkerMsqSoloDuelsClient()
    {
        Initialize();

        var q70000 = Service.LuminaRow<Lumina.Excel.Sheets.Quest>(70000);
        var q69968 = Service.LuminaRow<Lumina.Excel.Sheets.Quest>(69968);
        Check(q70000.HasValue && q70000.Value.Name.ToString() == "晓月之终途", "Lumina Quest 70000 Endwalker");
        Check(q69968.HasValue && q69968.Value.Name.ToString() == "上一任阿谢姆的教导", "Lumina Quest 69968 WorthyOfHisBack");

        var cfc798 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(798);
        var cfc795 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(795);
        Check(cfc798.HasValue && cfc798.Value.TerritoryType.RowId == 1013u, "Lumina CFC 798 -> Territory 1013");
        Check(cfc795.HasValue && cfc795.Value.TerritoryType.RowId == 1014u, "Lumina CFC 795 -> Territory 1014");

        var n10393 = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10393);
        var n10586 = Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10586);
        Check(n10393.HasValue && n10393.Value.Singular.ToString() == "芝诺斯·维托尔·加尔乌斯", "Lumina BNpcName 10393 Endwalker");
        Check(n10586.HasValue && n10586.Value.Singular.ToString() == "维涅斯", "Lumina BNpcName 10586 WorthyOfHisBack");

        foreach (var def in EndwalkerMsqSoloCatalog.Definitions)
        {
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue && row.Value.ExtraCastTime100ms == 0,
                    $"{def.Key} Action {aid} exists with ExtraCastTime100ms == 0");
            }
        }

        // Exact arena polygon grid parity: Endwalker Square(19.5f)
        using (var ew = EwSoloFixture(EndwalkerMsqSoloCatalog.EndwalkerQuest))
        {
            ew.Frame(0);
            Check(ew.Source!.Arena.Bounds.Radius == ew.Native.SampleRadius,
                $"Endwalker Arena Radius parity: src={ew.Source.Arena.Bounds.Radius:R} nat={ew.Native.SampleRadius:R}");
            for (var x = 78f; x <= 122f; x += 0.91f)
                for (var z = 78f; z <= 122f; z += 0.87f)
                    Check(ew.Source.Arena.InBounds(new(x, z)) == ew.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"Endwalker Square bounds mismatch at ({x:R},{z:R})");
        }

        // Exact arena polygon grid parity: WorthyOfHisBack 20-gon (24.5f initial & 20f DefaultBounds)
        using (var wb = EwSoloFixture(EndwalkerMsqSoloCatalog.WorthyOfHisBack))
        {
            wb.Frame(0);
            Check(MathF.Abs(wb.Source!.Arena.Bounds.Radius - wb.Native.SampleRadius) < 1e-4f,
                $"Worthy Start Radius parity: src={wb.Source.Arena.Bounds.Radius:R} nat={wb.Native.SampleRadius:R}");
            for (var x = -657f; x <= -603f; x += 0.91f)
                for (var z = 45f; z <= 99f; z += 0.87f)
                    Check(wb.Source.Arena.InBounds(new(x, z)) == wb.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"Worthy StartBounds mismatch at ({x:R},{z:R})");

            // Shrink via DeathWall (0x1EB27A) creation
            wb.Actors.Add(Cll1Fixture.Actor(40u, 0x1EB27Au, wb.Center));
            wb.Frame(0.2);
            Check(MathF.Abs(wb.Source.Arena.Bounds.Radius - wb.Native.SampleRadius) < 1e-4f,
                $"Worthy Default Radius parity: src={wb.Source.Arena.Bounds.Radius:R} nat={wb.Native.SampleRadius:R}");
            for (var x = -657f; x <= -603f; x += 0.91f)
                for (var z = 45f; z <= 99f; z += 0.87f)
                    Check(wb.Source.Arena.InBounds(new(x, z)) == wb.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"Worthy DefaultBounds mismatch at ({x:R},{z:R})");
        }
    }

    // ==================== Endwalker ====================
    private static void EndwalkerQuestColdReset()
    {
        using var f = EwSoloFixture(EndwalkerMsqSoloCatalog.EndwalkerQuest, combat: false);
        f.Change(20u, a => a with { Position = f.Center, Cast = EwSpell(f, 26919u, 0, 7.5f, point: new(100f, 0f, 105f)) });
        f.Frame(0);
        Check(!f.Native.Active, "Endwalker pre-combat remains inactive");

        f.Change(1u, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Any(), "Endwalker cold activation captures live cast");

        // Wipe reset via DirectorUpdate 0x40000005 -> fade in 0x40000011 -> re-engage fresh primary
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.4, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && !f.Native.Visible(f.NativeViewer).Any(), "Endwalker wipe resets");
        f.Actors.RemoveAll(a => a.Id == 1u);
        f.Frame(0.6, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));

        // Re-engage -> P1 -> Primary dies -> P2 -> ZenosP2 !Targetable && Hp <= 1 closes cleanly
        f.Actors.Add(Cll1Fixture.Actor(3u, 0x3364u, f.Center) with { InCombat = true });
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x3365u, f.Center) with { Targetable = false, Hp = 1000, MaxHp = 1000 });
        f.Frame(0.8);
        Check(f.Native.Active && f.Native.EndwalkerMsqPhase == 0, "Endwalker P1 active");

        f.Change(3u, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Change(2u, a => a with { Targetable = true, Hp = 1000, MaxHp = 1000 });
        f.Frame(1.0);
        Check(f.Native.Active && f.Native.EndwalkerMsqPhase == 1, "Endwalker Primary death enters P2 without completing");

        f.Change(2u, a => a with { Targetable = false, Hp = 1 });
        f.Frame(1.2);
        Check(!f.Native.Active && f.Native.Completed, "Endwalker ZenosP2 !Targetable && Hp <= 1 completes");
    }

    private static void EndwalkerQuestFullTest()
    {
        using var f = EwSoloFixture(EndwalkerMsqSoloCatalog.EndwalkerQuest);
        f.Change(20u, a => a with { Position = f.Center });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x3366u, new(95f, 0f, 100f))); // AvatarVisual
        f.Frame(0);

        // 1. Puddles (normal + inverted during Hellfire 26922) + JudgementBolt (26921) + Hellfire (26923)
        var p1 = Cll1Fixture.Actor(30u, 0x1E950Du, new(95f, 0f, 105f)) with { EventState = 0 };
        var p2 = Cll1Fixture.Actor(31u, 0x1E950Du, new(105f, 0f, 105f)) with { EventState = 0 };
        var pGone = Cll1Fixture.Actor(32u, 0x1E950Du, new(100f, 0f, 110f)) with { EventState = 7 };
        f.Actors.Add(p1);
        f.Actors.Add(p2);
        f.Actors.Add(pGone);
        f.Change(100u, a => a with { Position = new(95f, 0f, 105f) }); // inside p1
        f.Frame(0.2);
        var puddleAoes = f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "Puddles").ToArray();
        Check(puddleAoes.Length == 2 && puddleAoes.All(a => !a.SafeColor), "Puddles excludes EventState=7");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "GTFO from voidzone!"), "Puddles normal inside hint");

        f.Change(1u, a => a with { Cast = EwSpell(f, 26922u, 0.3, 6.0f) }); // Hellfire invert
        f.Change(20u, a => a with { Cast = EwSpell(f, 26923u, 0.3, 6.0f) });
        f.Frame(0.4);
        Check(f.Native.Visible(f.NativeViewer).Where(a => a.Cast.Rule.Component == "Puddles").All(a => a.SafeColor), "Puddles inverted during Hellfire");
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Stay in voidzone" && !h.Risky), "Puddles inverted inside safe hint");
        f.Change(100u, a => a with { Position = new(100f, 0f, 95f) }); // move outside puddles
        f.Frame(0.5);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Go to voidzone!" && h.Risky), "Puddles inverted outside warning");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.6);

        // 2. Megaflare + TidalWave (DirForward stopAtWall + Megaflare DestinationUnsafe + Surecast immunity)
        f.Change(20u, a => a with { Cast = EwSpell(f, 26919u, 0.7, 7.5f, point: new(100f, 0f, 119f)) });
        f.Change(21u, a => a with { Cast = EwSpell(f, 26918u, 0.7, 10.0f, 0f, f.Center) }); // DirForward +Z -> lands in Megaflare at Z=119
        f.Change(100u, a => a with { Position = new(100f, 0f, 105f) });
        f.Frame(0.8);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "About to be knocked into danger!"), "TidalWave detects Megaflare unsafe landing");
        EwExStatus(f, 0.9, 100u, (uint)BossMod.WHM.SID.Surecast, 0, 15d, true);
        Check(!f.Native.Hints(f.NativeViewer).Any(h => h.Text == "About to be knocked into danger!"), "TidalWave honors Surecast");
        EwExStatus(f, 1.0, 100u, (uint)BossMod.WHM.SID.Surecast, 0, 0d, false);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Frame(1.1);

        // 3. JudgementBolt + AkhMorn P1 (6 casts: finish + 5x 26925 effects) + foreground outline
        f.Change(20u, a => a with { Cast = EwSpell(f, 26921u, 1.2, 6.0f) });
        f.Change(1u, a => a with { Cast = EwSpell(f, 26924u, 1.2, 7.0f) });
        f.Frame(1.3);
        Check(f.Native.GlobalHints().Contains("Tankbuster x6"), "AkhMorn P1 global hint Tankbuster x6");
        Check(f.Native.EndwalkerMsqForegroundOutlines(f.NativeViewer).Count() == 1, "AkhMorn P1 foreground outline active");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Frame(1.4);
        for (var k = 0; k < 5; ++k) f.EffectAt(1.5 + k * 0.1, 26925u, 20u, 100u, f.Center);
        f.Frame(2.0);
        Check(!f.Native.EndwalkerMsqForegroundOutlines(f.NativeViewer).Any() && !f.Native.GlobalHints().Contains("Tankbuster x6"),
            "AkhMorn P1 clears on 6th count (1 Finish + 5 Effect)");

        // 4. StarBeyondStars + TheEdgeUnbound + WyrmsTongue + NineNightsAvatar/Helpers + VeilAsunder + MortalCoil + TidalWave2 + DeadGaze + DiamondDust + Exaflare
        f.Change(20u, a => a with { Cast = EwSpell(f, 26929u, 2.1, 5.0f, 0.2f, f.Center) });
        f.Change(22u, a => a with { Cast = EwSpell(f, 26963u, 2.1, 9.0f, 0f, new(95f, 0f, 100f)) }); // NineNightsAvatar (Danger even if 1!)
        f.Actors.Add(Cll1Fixture.Actor(23u, 0x233Cu, f.Center) with { Cast = EwSpell(f, 26964u, 2.1, 9.0f, point: new(105f, 0f, 100f)) });
        f.Actors.Add(Cll1Fixture.Actor(24u, 0x233Cu, f.Center) with { Cast = EwSpell(f, 26964u, 2.1, 9.2f, point: new(105f, 0f, 110f)) });
        f.Actors.Add(Cll1Fixture.Actor(25u, 0x233Cu, f.Center) with { Cast = EwSpell(f, 26964u, 2.1, 9.4f, point: new(90f, 0f, 100f)) });
        f.Actors.Add(Cll1Fixture.Actor(26u, 0x233Cu, f.Center) with { Cast = EwSpell(f, 26938u, 2.1, 5.0f) }); // DiamondDust
        f.Actors.Add(Cll1Fixture.Actor(27u, 0x233Cu, f.Center) with { Cast = EwSpell(f, 26968u, 2.1, 7.0f) }); // DeadGaze
        f.Actors.Add(Cll1Fixture.Actor(28u, 0x233Cu, new(88f, 0f, 100f)) with { Rotation = MathF.PI * 0.5f, Cast = EwSpell(f, 26935u, 2.1, 4.0f, MathF.PI * 0.5f, new(88f, 0f, 100f)) });
        f.Frame(2.2);
        Check(f.Native.GlobalHints().Contains("Raidwide. Turns floor to ice."), "DiamondDust custom global hint");
        f.EffectAt(2.3, 26935u, 28u, 0u, new(88f, 0f, 100f));
        f.Change(28u, a => a with { Cast = null });
        f.Frame(2.4);
        foreach (var id in new[] { 20u, 22u, 23u, 24u, 25u, 26u, 27u })
            f.Change(id, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = EwSpell(f, 26940u, 2.45, 3.0f, MathF.PI * 0.5f, f.Center) });
        f.Frame(2.5);
        f.Change(21u, a => a with { Cast = null });
        f.Frame(2.6);

        // 5. P1 -> P2 transition + P2 components (AetherialRay 5x, SilveredEdge tracking -> locked -> 3 effects, Candlewick, SwiftAsShadow, AkhMorn x8, UnmovingDvenadkatik, TheEdgeUnbound2)
        f.Change(1u, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Actors.Add(Cll1Fixture.Actor(2u, 0x3365u, new(100f, 0f, 92f)) with { Hp = 1000, MaxHp = 1000 });
        f.Frame(3.0);
        Check(f.Native.EndwalkerMsqPhase == 1, "P2 entered");

        // AetherialRay (26944 -> Finish + 4x 26945 = 5)
        f.Change(2u, a => a with { Cast = EwSpell(f, 26944u, 3.1, 5.0f) });
        f.Frame(3.2);
        Check(f.Native.GlobalHints().Contains("Tankbuster 5x"), "P2 AetherialRay global hint");
        f.Change(2u, a => a with { Cast = null });
        f.Frame(3.3);
        for (var k = 0; k < 4; ++k) f.EffectAt(3.4 + k * 0.1, 26945u, 20u, 100u, f.Center);
        f.Frame(3.8);

        // SilveredEdge (26946 casting tracks player with 0 AI zones -> Finish locks angle + emits AI -> 3x 26947 clears)
        f.Change(100u, a => a with { Position = new(105f, 0f, 105f) });
        f.Change(2u, a => a with { Cast = EwSpell(f, 26946u, 3.9, 3.0f) });
        f.Frame(4.0);
        f.Change(2u, a => a with { Cast = null });
        f.Frame(4.2);
        for (var k = 0; k < 3; ++k) f.EffectAt(4.3 + k * 0.1, 26947u, 20u, 0u, f.Center);
        f.Frame(4.7);

        // AkhMorn P2 (Primary is dead -> Tankbuster x8, NO outline, 1 Finish + 7 Effects)
        f.Change(2u, a => a with { Cast = EwSpell(f, 26924u, 4.9, 7.0f) });
        f.Frame(5.0);
        Check(f.Native.GlobalHints().Contains("Tankbuster x8") && !f.Native.EndwalkerMsqForegroundOutlines(f.NativeViewer).Any(),
            "P2 AkhMorn Tankbuster x8 and dead-source empty foreground outline");
        f.Change(2u, a => a with { Cast = null });
        for (var k = 0; k < 7; ++k) f.EffectAt(5.2 + k * 0.05, 26925u, 20u, 100u, f.Center);
        f.Frame(5.6);

        // Candlewick + SwiftAsShadow + UnmovingDvenadkatik + Extinguishment + TheEdgeUnbound2
        f.Change(2u, a => a with { Cast = EwSpell(f, 26949u, 5.7, 5.0f, point: f.Center) });
        f.Change(20u, a => a with { Cast = EwSpell(f, 26948u, 5.7, 2.5f, point: new(112f, 0f, 100f)) });
        f.Change(21u, a => a with { Cast = EwSpell(f, 26952u, 5.7, 4.0f, point: f.Center) });
        f.Change(23u, a => a with { Cast = EwSpell(f, 26956u, 5.7, 6.0f, 0.3f, f.Center) });
        f.Change(24u, a => a with { Cast = EwSpell(f, 26957u, 5.7, 4.0f, point: f.Center) });
        f.Frame(5.8);
        f.Change(2u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = EwSpell(f, 26950u, 5.9, 5.0f, point: f.Center) });
        f.Frame(6.0);
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(23u, a => a with { Cast = null });
        f.Change(24u, a => a with { Cast = null });
        f.Frame(6.2);
    }

    // ==================== WorthyOfHisBack ====================
    private static void WorthyOfHisBackColdReset()
    {
        using var f = EwSoloFixture(EndwalkerMsqSoloCatalog.WorthyOfHisBack, combat: false);
        f.Change(20u, a => a with { Position = f.Center, Cast = EwSpell(f, 25602u, 0, 5.0f, point: f.Center) });
        f.Frame(0);
        Check(!f.Native.Active, "WorthyOfHisBack pre-combat inactive");

        f.Change(1u, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Native.Visible(f.NativeViewer).Any(), "WorthyOfHisBack cold activation captures cast");

        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.4, packet: new MechanicEventDirectorUpdate(0, 0x40000005u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000005u));
        Check(!f.Native.Active && !f.Native.Visible(f.NativeViewer).Any(), "WorthyOfHisBack wipe resets");
        f.Actors.RemoveAll(a => a.Id == 1u);
        f.Frame(0.6, packet: new MechanicEventDirectorUpdate(0, 0x40000011u, 0, 0, 0, 0),
            native: () => f.Region.Director(0x40000011u));

        f.Actors.Add(Cll1Fixture.Actor(2u, 0x342Cu, f.Center) with { InCombat = true });
        f.Frame(0.8);
        Check(f.Native.Active, "WorthyOfHisBack reactivated after wipe");
        f.Change(2u, a => a with { Dead = true, Targetable = false, Hp = 0 });
        f.Frame(1.0);
        Check(!f.Native.Active && f.Native.Completed, "WorthyOfHisBack primary death completes");
    }

    private static void WorthyOfHisBackFullTest()
    {
        using var f = EwSoloFixture(EndwalkerMsqSoloCatalog.WorthyOfHisBack);
        var center = f.Center;
        f.Change(20u, a => a with { Position = center });
        f.Actors.Add(Cll1Fixture.Actor(21u, 0x233Cu, center));
        f.Actors.Add(Cll1Fixture.Actor(22u, 0x233Cu, center));
        f.Actors.Add(Cll1Fixture.Actor(30u, 0x342Du, new(-625f, 0f, 72f))); // VenatsPhantom
        f.Actors.Add(Cll1Fixture.Actor(31u, 0x342Fu, new(-622f, 0f, 75f))); // Thelema (Add priority 1)
        f.Actors.Add(Cll1Fixture.Actor(32u, 0x3864u, new(-638f, 0f, 75f))); // ThelemaAgape (Add priority 1)
        f.Frame(0);

        // 1. ArenaChange (Kleos 25597 -> donut + global hint -> DeathWall 0x1EB27A shrink)
        f.Change(1u, a => a with { Cast = EwSpell(f, 25597u, 0.1, 3.0f) });
        f.Frame(0.2);
        Check(f.Native.GlobalHints().Contains("Raidwide"), "Kleos global hint active alongside ArenaChange");
        f.Actors.Add(Cll1Fixture.Actor(40u, 0x1EB27Au, center));
        f.Change(1u, a => a with { Cast = null });
        f.Frame(0.4);

        // 2. CrepuscularRay + CircumzenithalArc (AI suppressed while CrepuscularRay active!)
        f.Change(30u, a => a with { Cast = EwSpell(f, 25595u, 0.5, 5.0f, point: new(-640f, 0f, 72f)) });
        f.Change(20u, a => a with { Cast = EwSpell(f, 28466u, 0.5, 7.3f, 0f, center) });
        f.Frame(0.6);
        f.Change(30u, a => a with { Cast = null });
        f.Frame(0.8);
        f.Change(20u, a => a with { Cast = null });
        f.Frame(0.9);

        // 3. EpeaPteroenta (2 casts -> [0] Danger sticky + [1], 3rd cast -> 2 shown, Finish -> pops [0])
        f.Change(1u, a => a with { Cast = EwSpell(f, 25605u, 1.0, 7.0f, 0f, center) });
        f.Frame(1.1);
        f.Change(20u, a => a with { Cast = EwSpell(f, 25607u, 1.15, 8.0f, 2f, center) });
        f.Frame(1.2);
        f.Change(21u, a => a with { Cast = EwSpell(f, 25607u, 1.25, 9.0f, 4f, center) });
        f.Frame(1.3);
        f.Change(1u, a => a with { Cast = null });
        f.Frame(1.4);
        f.Change(20u, a => a with { Cast = null });
        f.Frame(1.5);
        f.Change(21u, a => a with { Cast = null });
        f.Frame(1.6);

        // 4. ParhelionCone (3 rotations + icon 167 -> Finish advance) + ParhelionDonut (25612 -> 25613 -> 25614)
        for (var i = 0; i < 3; ++i)
        {
            var id = (uint)(20 + i);
            f.Change(id, a => a with { Rotation = i * 2.0943951f, Cast = EwSpell(f, 25610u, 1.7, 5.0f, i * 2.0943951f, center) });
        }
        EwSoloIcon(f, 1.8, 167u, 1u, 1u);
        f.Frame(1.9);
        f.Change(22u, a => a with { Cast = EwSpell(f, 25612u, 1.95, 4.0f, point: center) });
        f.Frame(2.0);
        foreach (var id in new[] { 20u, 21u, 22u })
            f.Change(id, a => a with { Cast = null });
        f.Frame(2.1);

        // 5. Enomotos Exaflare + AfflatusAzem Chaser (icon 197 + 25617 + 25618 effects) + TrueHoly (25619 Raidwide + KB 0 AI) + TrueStoneIV + EnomotosSmall
        f.Change(20u, a => a with { Position = new(-625f, 0f, 72f), Rotation = 0f, Cast = EwSpell(f, 25603u, 2.15, 5.0f, 0f, new(-625f, 0f, 72f)) });
        EwSoloIcon(f, 2.2, 197u, 100u, 100u);
        f.Change(1u, a => a with { Cast = EwSpell(f, 25617u, 2.3, 4.0f, point: new(-630f, 0f, 70f)) });
        f.Frame(2.4);
        f.Change(100u, a => a with { Position = new(-630f, 0f, 82f) });
        f.Frame(2.5);
        f.EffectAt(2.6, 25617u, 1u, 0u, new(-630f, 0f, 70f));
        f.Change(1u, a => a with { Cast = null });
        f.Frame(2.7);
        f.EffectAt(2.8, 25618u, 1u, 0u, new(-630f, 0f, 75f));
        f.Frame(2.9);

        // TrueHoly (KB 20f away + Raidwide, 0 KB AI zones) + TrueStoneIV + EnomotosSmall + Windage
        f.Change(100u, a => a with { Position = new(-630f, 0f, 85f) });
        f.Change(1u, a => a with { Cast = EwSpell(f, 25619u, 3.0, 5.0f, point: center) });
        f.Change(21u, a => a with { Cast = EwSpell(f, 25621u, 3.0, 6.0f, point: new(-620f, 0f, 72f)) });
        f.Change(22u, a => a with { Cast = EwSpell(f, 28392u, 3.0, 3.0f, point: new(-640f, 0f, 72f)) });
        f.Frame(3.1);
        Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "About to be knocked into danger!"), "TrueHoly edge knockback hint");
        f.Change(1u, a => a with { Cast = null });
        f.Change(20u, a => a with { Cast = null });
        f.Change(21u, a => a with { Cast = null });
        f.Change(22u, a => a with { Cast = null });
        f.Frame(3.3);
    }
}
