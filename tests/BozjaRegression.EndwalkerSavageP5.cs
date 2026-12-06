using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerSavageP5(Action<string, Action> run)
    {
        run("EndwalkerSavageP5 Lumina CFC BNpcName Action CastTime and Clipper Arena Bounds parity", EndwalkerSavageP5Client);
        run("EndwalkerSavageP5 P9S Kokytos full mechanics Dualspell Uplift Rockbreaker Combination Levinstrike Charibdys Comets Chimeric parity", P9SKokytosFullTest);
        run("EndwalkerSavageP5 P10S Pandaemonium full mechanics Border SoulGrasp DividingWings SteelWeb Bonds Meltdown Turrets Ray Plumes Hell parity", P10SPandaemoniumFullTest);
        run("EndwalkerSavageP5 P11S Themis full mechanics Dike Styx Jury Upheld Divisive Arcane Lightstream DarkAndLight DarkCurrent Letter parity", P11SThemisFullTest);
    }

    private static void EndwalkerSavageP5Client()
    {
        Initialize();

        var cfc937 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(937);
        Check(cfc937.HasValue && cfc937.Value.TerritoryType.RowId == 1148, "Lumina CFC 937 -> T1148 (P9S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12369) is { } n9 && !string.IsNullOrEmpty(n9.Singular.ToString()), "Lumina BNpcName 12369 Kokytos");

        var cfc939 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(939);
        Check(cfc939.HasValue && cfc939.Value.TerritoryType.RowId == 1150, "Lumina CFC 939 -> T1150 (P10S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12354) is { } n10 && !string.IsNullOrEmpty(n10.Singular.ToString()), "Lumina BNpcName 12354 Pandaemonium");

        var cfc941 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(941);
        Check(cfc941.HasValue && cfc941.Value.TerritoryType.RowId == 1152, "Lumina CFC 941 -> T1152 (P11S)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(12388) is { } n11 && !string.IsNullOrEmpty(n11.Singular.ToString()), "Lumina BNpcName 12388 Themis");

        Dictionary<uint, sbyte> expectedExtra = new()
        {
            [33133u] = 10,
            [33136u] = 10,
            [33138u] = 10,
            [33141u] = 20,
            [33145u] = 10,
            [33400u] = 6,
            [33408u] = 12,
            [33417u] = 2,
            [33419u] = 2,
            [33421u] = 10,
            [33423u] = 8,
            [33433u] = 11,
            [33437u] = 6,
            [33439u] = 6,
            [33254u] = 28,
            [33255u] = 28,
            [33260u] = 19,
            [33261u] = 19,
            [33306u] = 5,
            [33307u] = 5,
            [34692u] = 5,
            [34693u] = 5,
            [34739u] = 19,
            [34740u] = 19,
            [34768u] = 2,
            [34769u] = 2,
            [34771u] = 2,
            [34772u] = 2,
        };

        foreach (var def in new[] { EndwalkerSavageCatalog.P9SKokytos, EndwalkerSavageCatalog.P10SPandaemonium, EndwalkerSavageCatalog.P11SThemis })
            foreach (var aid in def.Rules.SelectMany(r => r.Actions).Distinct())
            {
                var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
                Check(row.HasValue, $"{def.Key} Lumina Action {aid} exists");
                var exp = expectedExtra.GetValueOrDefault(aid, (sbyte)0);
                Check(row!.Value.ExtraCastTime100ms == exp, $"{def.Key} Action {aid} ExtraCastTime100ms == {exp}");
            }
        foreach (var (aid, extra) in expectedExtra)
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(aid);
            Check(row.HasValue && row!.Value.ExtraCastTime100ms == extra, $"Lumina ExtraCastTime {aid} == {extra}");
            Check(MathF.Abs(EndwalkerSavageCatalog.ExtraCastTime(aid) * 10f - extra) < 0.01f, $"Catalog ExtraCastTime {aid} == {extra * 0.1f}");
        }

        // Verify Clipper & Circle Arena InBounds grid parity for P9S (default/0/45), P10S (Default/L/R/LR), P11S
        {
            using var fx9 = EwSav2Fixture(EndwalkerSavageCatalog.P9SKokytos);
            fx9.Frame(0);
            AssertGrid(fx9, "P9S default", 75f, 125f, 75f, 125f);
            fx9.Frame(0.5, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => fx9.Region.MapEffect(2, 0x00020001u));
            AssertGrid(fx9, "P9S uplift0", 75f, 125f, 75f, 125f);
            fx9.Frame(1.0, packet: new MechanicEventMapEffect(3, 0x00020001u), native: () => fx9.Region.MapEffect(3, 0x00020001u));
            AssertGrid(fx9, "P9S uplift45", 75f, 125f, 75f, 125f);
        }
        {
            using var fx10 = EwSav2Fixture(EndwalkerSavageCatalog.P10SPandaemonium);
            fx10.Frame(0);
            AssertGrid(fx10, "P10S default", 68f, 132f, 68f, 120f);
            fx10.Frame(0.5, packet: new MechanicEventMapEffect(3, 0x00020001u), native: () => fx10.Region.MapEffect(3, 0x00020001u));
            AssertGrid(fx10, "P10S ArenaL", 68f, 132f, 68f, 120f);
            fx10.Frame(1.0, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => fx10.Region.MapEffect(2, 0x00020001u));
            AssertGrid(fx10, "P10S ArenaLR", 68f, 132f, 68f, 120f);
            fx10.Frame(1.5, packet: new MechanicEventMapEffect(3, 0x00080004u), native: () => fx10.Region.MapEffect(3, 0x00080004u));
            AssertGrid(fx10, "P10S ArenaR", 68f, 132f, 68f, 120f);
        }
        {
            using var fx11 = EwSav2Fixture(EndwalkerSavageCatalog.P11SThemis);
            fx11.Frame(0);
            AssertGrid(fx11, "P11S circle", 75f, 125f, 75f, 125f);
        }

        static void AssertGrid(CastrumFixture fx, string label, float minX, float maxX, float minZ, float maxZ)
        {
            for (var x = minX; x <= maxX; x += 2.3f)
                for (var z = minZ; z <= maxZ; z += 2.3f)
                    Check(fx.Source!.Arena.InBounds(new(x, z)) == fx.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"{label} InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void P9SKokytosFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P9SKokytos);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // GluttonysAugur
        BossCast(33100u, 5f);
        f.EffectAt(t += 0.2, 33101u, 20, 100, c);

        // RaveningMage + DualityOfDeath + TripleDualspell
        BossCast(33048u, 4f);
        f.EffectAt(t += 0.2, 33051u, 20, 100, c);

        f.Frame(t += 0.2, packet: new MechanicEventIcon(468u, 100, 100), native: () => f.Region.Icon(100, 468u, 100));
        f.Frame(t += 0.1, packet: new MechanicEventIcon(468u, 101, 101), native: () => f.Region.Icon(101, 468u, 101));
        t += 0.1;
        f.Change(1, a => a with { Cast = f.Spell(33105u, t, 5f) });
        f.Frame(t, compare: true);
        t += 5.1; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.4, 33106u, 20, 100, c);
        f.EffectAt(t += 1.0, 33106u, 20, 101, c);

        for (var i = 0; i < 3; ++i)
        {
            uint castAid = i == 1 ? 33109u : 33108u;
            uint vis1 = i == 0 ? 33059u : (i == 1 ? 33116u : 33058u);
            uint aoeAid = vis1 == 33059u ? 33113u : 33111u;
            BossCast(castAid, 5f);
            f.EffectAt(t += 0.2, vis1, 20, 100, c);
            f.Frame(t, compare: true);
            f.EffectAt(t += 1.0, aoeAid, 20, 100, c);
        }

        // RaveningMartialist -> Uplift (MapEffect 2) -> AscendantFist -> ArchaicRockbreaker + Combination + Demolish
        BossCast(33049u, 4f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00020001u), native: () => f.Region.MapEffect(2, 0x00020001u));
        f.EffectAt(t += 0.2, 33051u, 20, 100, c);
        f.Change(20, a => a with { Position = new(100f, 0f, 118f), Cast = f.Spell(33118u, t += 0.1, 11f) });
        f.Frame(t, compare: true);
        t += 11.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);

        BossCast(33135u, 5f);

        // ArchaicRockbreaker (SafeWalls 0 deg) + Pairs + Line (maxCasts 8) + Combination Out + Front + SafeSpots
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33119u, t, 5f, point: c) });
        f.Change(102, a => a with { Position = new(100f, 0f, 114f) });
        f.Frame(t, compare: true);
        t += 5.1; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.Frame(t += 0.5, compare: true); // Shockwave SafeWalls active!
        f.EffectAt(t += 0.5, 33120u, 20, 100, c);
        f.Frame(t += 0.2, compare: true); // Pairs active
        f.EffectAt(t += 0.2, 33122u, 20, 100, c);

        for (var i = 0; i < 8; ++i)
        {
            var rad = i * (MathF.Tau / 8f);
            var pt = c + new Vector3(MathF.Sin(rad) * 18f, 0f, MathF.Cos(rad) * 18f);
            f.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233Cu, pt) with { Cast = f.Spell(33121u, t + 0.1, 8f, point: pt) });
        }
        BossCast(33127u, 6f);
        f.Frame(t += 0.1, compare: true); // Combination Out + ArchaicRockbreakerLine SafeSpots
        for (var i = 0; i < 8; ++i) f.Change((ulong)(30 + i), a => a with { Cast = null });
        f.EffectAt(t += 0.2, 33121u, 30, 100, c);
        f.EffectAt(t += 0.2, 33336u, 20, 100, c);
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 33314u, 20, 100, c);
        f.EffectAt(t += 0.2, 33337u, 20, 100, c);

        BossCast(33133u, 4f);
        f.Frame(t += 0.2, compare: true);
        f.EffectAt(t += 0.2, 33134u, 20, 100, c);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00080004u), native: () => f.Region.MapEffect(2, 0x00080004u));

        BossCast(33100u, 5f);
        f.EffectAt(t += 0.2, 33101u, 20, 100, c);
        BossCast(33135u, 5f);

        // RaveningChimeric -> LevinstrikeSummoning (Icemeld/Firemeld/Shock/Towers/TwoMinds)
        BossCast(33147u, 4f);
        f.EffectAt(t += 0.2, 33051u, 20, 100, c);
        BossCast(33148u, 4f);
        for (var i = 0; i < 4; ++i)
        {
            var ballPos = c + new Vector3(i == 0 ? 10f : i == 1 ? -10f : 0f, 0f, i == 2 ? 10f : i == 3 ? -10f : 0f);
            f.Actors.Add(Cll1Fixture.Actor((ulong)(40 + i), 0x3ED9u, ballPos));
        }
        f.Frame(t += 0.1);
        for (var i = 0; i < 4; ++i)
        {
            var idx = (uint)i;
            f.Frame(t += 0.05, packet: new MechanicEventIcon(330u, 100u + idx, 100u + idx), native: () => f.Region.Icon(100u + idx, 330u, 100u + idx));
            f.Frame(t += 0.05, packet: new MechanicEventIcon(79u + idx * 2u, 40u + idx, 40u + idx), native: () => f.Region.Icon(40u + idx, 79u + idx * 2u, 40u + idx));
            f.Frame(t += 0.05, packet: new MechanicEventIcon(80u + idx * 2u, 104u + idx, 104u + idx), native: () => f.Region.Icon(104u + idx, 80u + idx * 2u, 104u + idx));
        }
        BossCast(33149u, 10f);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t += 0.2, compare: true);
        for (var i = 0; i < 4; ++i)
        {
            f.EffectAt(t += 0.5, 33151u, 40 + (ulong)i, 100, c);
            f.EffectAt(t += 0.5, 33152u, 1, 104 + (ulong)i, c);
            f.EffectAt(t += 0.5, 33155u, 20, 100 + (ulong)i, c);
            f.EffectAt(t += 0.5, 33153u, 20, 100, c);
            f.Frame(t, compare: true);
        }
        f.Change(1, a => a with { Targetable = true });
        f.Frame(t += 0.2);
        BossCast(33156u, 7f);
        f.EffectAt(t += 0.2, 33058u, 20, 100, c);
        f.EffectAt(t += 0.2, 33111u, 20, 100, c);
        BossCast(33100u, 5f);
        f.EffectAt(t += 0.2, 33101u, 20, 100, c);

        // RaveningBeast -> Charibdys -> Comets (4 comets!) -> BeastlyBile (multi) -> Thunderbolt (multi) -> EclipticMeteor (LoS) -> BeastlyFury
        BossCast(33050u, 3f);
        f.EffectAt(t += 0.2, 33051u, 20, 100, c);
        BossCast(33136u, 3f);
        f.Change(20, a => a with { Cast = f.Spell(33137u, t += 0.1, 4f, target: 100, point: c + Vector3.UnitX * 5f) });
        f.Frame(t, compare: true);
        t += 4.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.1, 33137u, 20, 100, c + Vector3.UnitX * 5f);
        f.Actors.Add(Cll1Fixture.Actor(50, 0x1EB881u, c + Vector3.UnitX * 5f) with { EventState = 0 });
        f.Frame(t += 0.2, compare: true);

        // 4 Comets so upstream Thunderbolt comets![i] never throws; first one active (AnimationState2 = 1)
        Vector3[] cometPos = [new(112f, 0f, 100f), new(88f, 0f, 100f), new(100f, 0f, 112f), new(100f, 0f, 88f)];
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(60 + i), 0x3EDAu, cometPos[i]) with { HitboxRadius = 2.4f, AnimationState2 = (byte)(i == 0 ? 1 : 0) });
        BossCast(33138u, 5f);
        f.EffectAt(t += 0.2, 33139u, 60, 100, cometPos[0]);

        f.Change(107, a => a with { Position = c + new Vector3(15f, 0f, 0f) });
        BossCast(33143u, 5f);
        BossCast(33145u, 3f);
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 33146u, 20, 100, c, 100, 101, 102, 103);
        f.EffectAt(t += 0.2, 33144u, 20, 107, c, 106, 107);
        BossCast(33145u, 3f);
        f.EffectAt(t += 0.2, 33146u, 20, 100, c, 100, 101, 102, 103, 104);
        f.EffectAt(t += 0.2, 33144u, 20, 107, c, 104, 105);

        // EclipticMeteor LoS
        f.Frame(t += 0.1, packet: new MechanicEventIcon(435u, 60, 60), native: () => f.Region.Icon(60, 435u, 60));
        t += 0.1;
        f.Change(1, a => a with { Cast = f.Spell(33141u, t, 7f) });
        f.Change(20, a => a with { Position = cometPos[0], Cast = f.Spell(33160u, t, 1f) });
        f.Frame(t, compare: true);
        t += 1.1; f.Change(20, a => a with { Cast = null }); f.EffectAt(t, 33160u, 20, 100, cometPos[0]);
        t += 6.0; f.Change(1, a => a with { Cast = null }); f.Frame(t);

        BossCast(33158u, 5f);
        f.EffectAt(t += 0.2, 33159u, 20, 100, c);

        // RaveningChimeric -> Duality -> ArchaicRockbreakerDualspell -> GluttonysAugur -> ChimericSuccession + SwingingKick -> Dualspell
        BossCast(33147u, 4f);
        f.EffectAt(t += 0.2, 33051u, 20, 100, c);
        BossCast(33105u, 5f);
        f.EffectAt(t += 0.2, 33106u, 20, 100, c);
        f.EffectAt(t += 0.2, 33106u, 20, 101, c);
        BossCast(33119u, 5f);
        f.EffectAt(t += 0.2, 33120u, 20, 100, c);
        f.EffectAt(t += 0.2, 33122u, 20, 100, c);
        BossCast(33108u, 5f);
        f.EffectAt(t += 0.2, 33059u, 20, 100, c);
        f.EffectAt(t += 0.2, 33113u, 20, 100, c);
        BossCast(33100u, 5f);
        f.EffectAt(t += 0.2, 33101u, 20, 100, c);

        // ChimericSuccession
        BossCast(33211u, 5f);
        for (var i = 0; i < 4; ++i)
        {
            var idx = (uint)i;
            f.Frame(t += 0.1, packet: new MechanicEventIcon(79u + idx, 100u + idx, 100u + idx), native: () => f.Region.Icon(100u + idx, 79u + idx, 100u + idx));
        }
        t += 0.2;
        f.Change(1, a => a with { Cast = f.Spell(34702u, t, 8f) });
        f.Frame(t, compare: true);
        f.EffectAt(t += 1.0, 33155u, 20, 100, c);
        f.EffectAt(t += 1.0, 33168u, 20, 101, c);
        t += 6.1; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 34707u, 1, 107, c);
        f.EffectAt(t += 0.5, 33169u, 20, 102, c);
        BossCast(34709u, 3f);
        f.EffectAt(t += 0.2, 33170u, 20, 103, c);

        // Clean shutdown on boss death
        f.Change(1, a => a with { Dead = true, Hp = 0 });
        f.Frame(t += 1.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "P9S cleanup on boss death");
    }

    private static void P10SPandaemoniumFullTest()
    {
        var c = EndwalkerSavageCatalog.P10SCenter;
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P10SPandaemonium);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // Ultima -> SoulGrasp
        BossCast(33445u, 5f);
        f.Frame(t += 0.1, packet: new MechanicEventIcon(467u, 100, 100), native: () => f.Region.Icon(100, 467u, 100));
        BossCast(33439u, 5f);
        f.Frame(t += 0.1, compare: true);
        for (var i = 0; i < 4; ++i)
            f.EffectAt(t += 0.5, 33440u, 20, 100, c);

        // DividingWings1: Tether 242 + SteelWeb Icon 428 + Web tethers 226/227 -> CirclesHoly
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3F21u, new(90f, 0f, 95f)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x3F21u, new(110f, 0f, 95f)));
        BossCast(33431u, 3f);
        BossCast(34595u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventTether(20, 242u, 102), native: () => f.Region.Tether(20, 242u, 102));
        f.Frame(t += 0.1, packet: new MechanicEventIcon(428u, 100, 100), native: () => f.Region.Icon(100, 428u, 100));
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 33432u, 20, 102, c);
        f.EffectAt(t += 0.2, 33407u, 20, 100, c);
        f.Frame(t += 0.1, packet: new MechanicEventTether(100, 226u, 30), native: () => f.Region.Tether(100, 226u, 30));
        BossCast(33446u, 4f);

        // WickedStep + EntanglingWeb (Bridge L activate via MapEffect 3) + Pillars (Towers + Imprisonment/Cannonspawn/PealOfDamnation)
        BossCast(33433u, 6f);
        f.Change(20, a => a with { Position = new(90f, 0f, 92.5f), Cast = f.Spell(33434u, t += 0.1, 7.1f) });
        f.Change(100, a => a with { Position = new(90f, 0f, 92.5f) });
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, new(110f, 0f, 92.5f)) with { Cast = f.Spell(33435u, t, 9.5f) });
        f.Frame(t, compare: true);
        t += 7.2; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        t += 2.4; f.Change(21, a => a with { Cast = null }); f.Frame(t);

        BossCast(34594u, 3f);
        f.Frame(t += 0.1, packet: new MechanicEventIcon(430u, 100, 100), native: () => f.Region.Icon(100, 430u, 100));
        f.Change(20, a => a with { Position = new(83f, 0f, 92.5f), Cast = f.Spell(33406u, t += 0.2, 3f, point: new(83f, 0f, 92.5f)) });
        f.Frame(t, compare: true);
        t += 3.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(3, 0x00020001u), native: () => f.Region.MapEffect(3, 0x00020001u));

        BossCast(33408u, 5f);
        f.Change(20, a => a with { Position = new(95f, 0f, 95f), Cast = f.Spell(33410u, t += 0.1, 6.2f, point: new(95f, 0f, 95f)) });
        f.Frame(t, compare: true);
        t += 6.3; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        BossCast(33447u, 4f);
        f.Change(20, a => a with { Position = new(95f, 0f, 95f), Cast = f.Spell(33413u, t += 0.1, 3.5f, point: new(95f, 0f, 95f)) });
        f.Frame(t, compare: true);
        t += 3.6; f.Change(20, a => a with { Cast = null }); f.Frame(t);

        // Silkspit -> DaemoniacBonds + PandaemoniacMeltdown + Touchdown -> Bonds resolve
        BossCast(33404u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventIcon(427u, 100, 100), native: () => f.Region.Icon(100, 427u, 100));
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 33405u, 20, 100, c);

        BossCast(33441u, 3f);
        f.Change(100, a => a with { Statuses = [new(3550u, 0, 1, f.Native.Now.AddSeconds(12))] });
        f.Change(101, a => a with { Statuses = [new(3551u, 0, 1, f.Native.Now.AddSeconds(16))] });
        f.Frame(t += 0.2);

        f.Frame(t += 0.1, packet: new MechanicEventIcon(23u, 102, 102), native: () => f.Region.Icon(102, 23u, 102));
        f.Frame(t += 0.1, packet: new MechanicEventIcon(23u, 103, 103), native: () => f.Region.Icon(103, 23u, 103));
        f.EffectAt(t += 0.1, 26708u, 20, 104, c);
        BossCast(33437u, 5f);
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 33438u, 20, 104, c);
        BossCast(33421u, 8f);
        f.EffectAt(t += 0.2, 33422u, 20, 100, c);
        f.Frame(t += 0.1, compare: true); // DaemoniacBonds Show() spread phase active
        f.EffectAt(t += 0.2, 33442u, 20, 100, c);
        f.Frame(t += 0.1, compare: true); // DaemoniacBonds stacked second phase active
        f.EffectAt(t += 0.2, 33443u, 20, 101, c);

        // Ultima -> SoulGrasp -> DaemoniacBonds + Turrets (8 turrets Order1..4, StopAfterWall!) -> PandaemoniacRay + JadePassage
        BossCast(33445u, 5f);
        BossCast(33439u, 5f);
        for (var i = 0; i < 4; ++i) f.EffectAt(t += 0.2, 33440u, 20, 100, c);

        BossCast(33441u, 3f);
        f.Change(100, a => a with { Statuses = [new(3550u, 0, 1, f.Native.Now.AddSeconds(30))] });
        f.Change(101, a => a with { Statuses = [new(3696u, 0, 1, f.Native.Now.AddSeconds(25))] });
        BossCast(34735u, 5f);
        for (var i = 0; i < 8; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(50 + i), 0x3F20u, new(90f + i * 2f, 0f, 88f)) with { TargetId = 100 });
        f.Frame(t += 0.1);
        for (var i = 0; i < 8; ++i)
        {
            var idx = (uint)i;
            f.Frame(t += 0.05, packet: new MechanicEventIcon(336u + (idx / 2u), 50u + idx, 50u + idx),
                native: () => f.Region.Icon(50u + idx, 336u + (idx / 2u), 50u + idx));
        }
        f.EffectAt(t += 0.2, 33410u, 20, 100, c);
        f.Frame(t += 0.2, compare: true); // Turrets 1 active with StopAfterWall
        for (var i = 0; i < 8; ++i)
        {
            f.EffectAt(t += 0.3, 33416u, 50 + (ulong)i, 100, c);
            f.Frame(t, compare: i < 6);
        }
        f.EffectAt(t += 0.2, 34734u, 20, 101, c);
        f.EffectAt(t += 0.2, 33442u, 20, 100, c);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(101, a => a with { Statuses = [] });

        // Fast-forward through remaining sequence to PartedPlumes (MaxDangerColor=2) + PandaemoniacRay + JadePassage + HarrowingHell
        BossCast(33445u, 5f);
        BossCast(33439u, 5f);
        for (var i = 0; i < 4; ++i) f.EffectAt(t += 0.2, 33440u, 20, 100, c);
        BossCast(33433u, 6f);
        f.EffectAt(t += 0.2, 33434u, 20, 100, c);
        f.EffectAt(t += 0.2, 33435u, 20, 100, c);
        BossCast(33404u, 3f);
        f.EffectAt(t += 0.2, 33405u, 20, 100, c);
        BossCast(33431u, 3f); BossCast(34595u, 3f);
        f.EffectAt(t += 0.2, 33432u, 20, 100, c);
        f.EffectAt(t += 0.2, 33407u, 20, 100, c);
        BossCast(33446u, 4f);
        BossCast(33439u, 5f);
        for (var i = 0; i < 4; ++i) f.EffectAt(t += 0.2, 33440u, 20, 100, c);
        BossCast(33431u, 3f); BossCast(34595u, 3f); BossCast(33421u, 8f);
        f.EffectAt(t += 0.2, 33432u, 20, 100, c);
        f.EffectAt(t += 0.2, 33407u, 20, 100, c);
        f.EffectAt(t += 0.2, 33422u, 20, 100, c);
        BossCast(33437u, 5f);
        f.EffectAt(t += 0.2, 33438u, 20, 100, c);
        BossCast(33445u, 5f);
        BossCast(33439u, 5f);
        for (var i = 0; i < 4; ++i) f.EffectAt(t += 0.2, 33440u, 20, 100, c);
        BossCast(33433u, 6f);
        f.EffectAt(t += 0.2, 33434u, 20, 100, c);
        f.EffectAt(t += 0.2, 33435u, 20, 100, c);
        BossCast(34594u, 3f);
        f.Change(20, a => a with { Cast = f.Spell(33406u, t += 0.1, 3f, point: c) });
        f.Frame(t);
        t += 3.1; f.Change(20, a => a with { Cast = null }); f.EffectAt(t, 33406u, 20, 100, c);

        // PartedPlumes (4 casters -> MaxDangerColor=2) + PartedPlumesVoidzone + PandaemoniacRay + JadePassage
        BossCast(33429u, 3f);
        for (var i = 0; i < 4; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(70 + i), 0x233Cu, new(100f, 0f, 100f)) with
            {
                Rotation = i * 0.5f,
                Cast = f.Spell(33429u, t + 0.1 + i * 0.2, 4f, point: new(100f, 0f, 100f)),
            });
        f.Actors.Add(Cll1Fixture.Actor(80, 0x3F22u, new(95f, 0f, 95f)));
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33417u, t, 5f) });
        f.Frame(t, compare: true); // PartedPlumes (MaxDangerColor=2) + Voidzone
        for (var i = 0; i < 4; ++i)
        {
            t += 0.5;
            f.Change((ulong)(70 + i), a => a with { Cast = null });
            f.EffectAt(t, 33429u, (ulong)(70 + i), 100, c);
        }
        t += 3.0; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33418u, 20, 100, c);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33446u, t, 4f) });
        f.Frame(t += 1.0, compare: true); // JadePassage active alongside Holy
        f.EffectAt(t += 0.2, 33420u, 80, 100, c);
        t += 3.0; f.Change(1, a => a with { Cast = null }); f.Frame(t);

        // Boss death cleanup
        f.Change(1, a => a with { Dead = true, Hp = 0 });
        f.Frame(t += 1.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "P10S cleanup on boss death");
    }

    private static void P11SThemisFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSav2Fixture(EndwalkerSavageCatalog.P11SThemis);
        f.Change(1, a => a with { TargetId = 100 });
        f.Frame(t);

        void BossCast(uint aid, float dur, ulong target = 100)
        {
            t += 1.0;
            f.Change(1, a => a with { Cast = f.Spell(aid, t, dur, target: target) });
            f.Frame(t);
            t += dur + 0.1;
            f.Change(1, a => a with { Cast = null });
            f.Frame(t);
        }

        // Eunomia -> Dike
        BossCast(33323u, 5f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(33325u, t, 7f) });
        f.Change(20, a => a with { Cast = f.Spell(33327u, t, 7f, target: 100) });
        f.Frame(t, compare: true); // Tankbuster taunt/pass check
        t += 7.1;
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.2, 33326u, 1, 100, c);

        // JuryOverruling Light (Proteans -> InevitableLaw party stacks -> IllusoryGlare)
        BossCast(33254u, 6f);
        f.Frame(t += 0.2, compare: true); // Protean baits
        f.EffectAt(t += 0.2, 33256u, 20, 100, c);
        f.Change(20, a => a with { Position = new(96f, 0f, 96f), Cast = f.Spell(33258u, t += 0.2, 3.1f, point: new(96f, 0f, 96f)) });
        f.Frame(t, compare: true); // Glare + InevitableLaw party stack (with NextTransitionWithFlag(Raidwide)!)
        t += 3.2; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);

        // UpheldOverruling Dark (tether -> tank spread -> DarkPerimeter -> pair stacks)
        f.Frame(t += 0.2, packet: new MechanicEventTether(1, 249u, 100), native: () => f.Region.Tether(1, 249u, 100));
        t += 0.1;
        f.Change(1, a => a with { Cast = f.Spell(34772u, t, 7.3f) });
        f.Frame(t, compare: true);
        t += 7.4; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33267u, 1, 100, c);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(33271u, t += 0.2, 3.5f, point: c) });
        f.Frame(t, compare: true);
        t += 3.6; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33277u, 20, 104, c);

        // DivisiveOverruling -> Styx (5 hits) -> ArcaneRevelationMirrors + DismissalOverruling + InnerLight
        BossCast(33260u, 6.3f);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(33262u, t += 0.1, 2f, point: c) });
        f.Frame(t, compare: true);
        t += 2.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);

        BossCast(33303u, 5f, target: 102);
        for (var i = 0; i < 5; ++i) f.EffectAt(t += 0.3, i == 0 ? 33303u : 33304u, 1, 102, c);

        f.Actors.Add(Cll1Fixture.Actor(40, 0x3EF5u, new(90f, 0f, 80f)) with { Rotation = 0f });
        BossCast(33293u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(40, 0x1E46), native: () => f.Region.PlayActionTimeline(40, 0x1E46));
        t += 0.2;
        f.Change(1, a => a with { Cast = f.Spell(34692u, t, 5f) });
        f.Change(20, a => a with { Position = c, Cast = f.Spell(34694u, t, 5.5f, point: c) });
        f.Frame(t, compare: true); // DismissalOverruling knockback + ArcaneRevelation PATE mirror!
        t += 5.1; f.Change(1, a => a with { Cast = null }); f.Frame(t);
        t += 0.5; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33299u, 40, 100, new(90f, 0f, 80f));
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);

        // Fast-forward ShadowedMessengers -> Styx -> Lightstream (CW/CCW Icons) -> Eunomia -> Upheld
        BossCast(33305u, 4f);
        f.Change(20, a => a with { Position = new(80f, 0f, 100f), Rotation = MathF.PI * 0.5f, Cast = f.Spell(33308u, t += 0.2, 5f, point: new(80f, 0f, 100f)) });
        f.Frame(t, compare: true);
        BossCast(34739u, 7.8f);
        for (var k = 0; k < 7; ++k) f.EffectAt(t += 0.2, 33308u, 20, 100, c);
        t += 0.1; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);
        f.EffectAt(t += 0.5, 33266u, 20, 100, c);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(33317u, t += 0.1, 3.5f, point: c) });
        f.Frame(t);
        t += 3.6; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.1, 33317u, 20, 100, c);
        BossCast(33254u, 6f);
        f.EffectAt(t += 0.2, 33256u, 20, 100, c);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);
        BossCast(33303u, 5f);
        for (var i = 0; i < 6; ++i) f.EffectAt(t += 0.2, i == 0 ? 33303u : 33304u, 1, 102, c);

        f.Actors.Add(Cll1Fixture.Actor(50, 0x3EF9u, new(100f, 0f, 80f)) with { Rotation = 0f });
        BossCast(33283u, 4f);
        f.Frame(t += 0.2, packet: new MechanicEventIcon(156u, 50, 50), native: () => f.Region.Icon(50, 156u, 50));
        f.Frame(t += 0.2, compare: true); // Lightstream 7 rotating rects
        for (var i = 0; i < 21; ++i) f.EffectAt(t += 0.1, i == 0 ? 33287u : 33288u, 50, 100, c);
        BossCast(33260u, 6.3f);
        f.EffectAt(t += 0.2, 33262u, 20, 100, c);
        f.EffectAt(t += 0.2, 33263u, 20, 100, c);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);

        BossCast(33323u, 5f);
        BossCast(34771u, 7.3f);
        f.EffectAt(t += 0.2, 33266u, 1, 100, c);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);

        // DarkAndLight (tethers 236..241 + Safespot hide after Spheres)
        BossCast(33278u, 4f);
        f.Frame(t += 0.1, packet: new MechanicEventTether(100, 236u, 106), native: () => f.Region.Tether(100, 236u, 106));
        f.Frame(t += 0.1, packet: new MechanicEventTether(102, 240u, 104), native: () => f.Region.Tether(102, 240u, 104));
        f.Frame(t += 0.1, compare: true); // Safespot + tether lines/outlines active
        f.Actors.Add(Cll1Fixture.Actor(42, 0x3EF7u, new(90f, 0f, 110f)));
        BossCast(33295u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventPlayActionTimeline(42, 0x1E46), native: () => f.Region.PlayActionTimeline(42, 0x1E46));
        f.Frame(t += 0.1, compare: true);
        f.EffectAt(t += 0.2, 33301u, 42, 100, new(90f, 0f, 110f));
        f.Frame(t += 0.1, compare: true); // ShowSafespots == false
        BossCast(33255u, 6f);
        f.EffectAt(t += 0.2, 33257u, 20, 100, c);
        f.EffectAt(t += 0.2, 33277u, 20, 104, c);
        BossCast(33261u, 6.3f);
        f.EffectAt(t += 0.2, 33262u, 20, 100, c);
        f.EffectAt(t += 0.2, 33264u, 20, 100, c);
        f.EffectAt(t += 0.2, 33277u, 20, 104, c);
        BossCast(33282u, 4f);

        // Styx -> Dike -> DarkCurrent (MapEffect 1 CW + Colors.Danger on first 3) + BlindingLight
        BossCast(33303u, 5f);
        for (var i = 0; i < 7; ++i) f.EffectAt(t += 0.1, i == 0 ? 33303u : 33304u, 1, 102, c);
        BossCast(33325u, 7f);
        f.EffectAt(t += 0.2, 33326u, 1, 100, c);

        BossCast(33284u, 4f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(1, 0x00020001u), native: () => f.Region.MapEffect(1, 0x00020001u));
        t += 0.2;
        f.Change(1, a => a with { Cast = f.Spell(33321u, t, 5f) });
        f.Change(20, a => a with { Cast = f.Spell(33322u, t, 5f, target: 100) });
        f.Frame(t, compare: true); // DarkCurrent 9 visible (3 Danger) + BlindingLight
        for (var i = 0; i < 24; ++i) f.EffectAt(t += 0.1, i == 0 ? 33289u : 33290u, 20, 100, c);
        t += 5.0; f.Change(1, a => a with { Cast = null }); f.Change(20, a => a with { Cast = null }); f.Frame(t);

        // Jury -> Upheld -> Divisive -> Eunomia -> LetterOfTheLaw (Twofold + HeartOfJudgment towers)
        BossCast(33254u, 6f);
        f.EffectAt(t += 0.2, 33256u, 20, 100, c);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);
        BossCast(34771u, 7.3f);
        f.EffectAt(t += 0.2, 33266u, 1, 100, c);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);
        BossCast(33260u, 6.3f);
        f.EffectAt(t += 0.2, 33262u, 20, 100, c);
        f.EffectAt(t += 0.2, 33263u, 20, 100, c);
        f.EffectAt(t += 0.2, 33276u, 20, 102, c);
        BossCast(33323u, 5f);

        BossCast(34770u, 4f);
        BossCast(33297u, 5f);
        BossCast(33318u, 3f);
        f.EffectAt(t += 0.2, 33299u, 40, 100, c);
        f.EffectAt(t += 0.2, 33266u, 1, 100, c);
        f.Change(20, a => a with { Position = c, Cast = f.Spell(33317u, t += 0.1, 3.5f, point: c) });
        f.Frame(t);
        t += 3.6; f.Change(20, a => a with { Cast = null }); f.Frame(t);
        f.EffectAt(t += 0.1, 33317u, 20, 100, c);
        f.Frame(t += 0.2, compare: true); // HeartOfJudgment 4 towers active
        f.EffectAt(t += 0.2, 33319u, 20, 100, c);

        // Clean shutdown on boss death
        f.Change(1, a => a with { Dead = true, Hp = 0 });
        f.Frame(t += 1.0);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "P11S cleanup on boss death");
    }
}
