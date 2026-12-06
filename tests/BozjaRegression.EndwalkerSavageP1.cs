using System.Numerics;
using BossMod;
using BossMod.Endwalker.Savage.P1SErichthonios;
using BossMod.Endwalker.Savage.P2SHippokampos;
using BossMod.Endwalker.Savage.P3SPhoinix;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunEndwalkerSavageP1(Action<string, Action> run)
    {
        run("EndwalkerSavageP1 Lumina CFC BNpcName Action CastTime and Arena Bounds parity", EndwalkerSavageP1Client);
        run("EndwalkerSavageP1 P1S Erichthonios full mechanics Flails Cells Intemperance Shackles Knockback both forks parity", P1SErichthoniosFullTest);
        run("EndwalkerSavageP1 P2S Hippokampos full mechanics Deluge Cataract Flow Coherence Harma Avarice Flood Dissociation parity", P2SHippokamposFullTest);
        run("EndwalkerSavageP1 P3S Phoinix full mechanics Fireplume Brand Fires Birds Fledgling Fountain Flames Storms Twister parity", P3SPhoinixFullTest);
    }

    private static CastrumFixture EwSavFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def);
        f.Change(100, a => a with { ClassJob = 21, Hp = 100000, MaxHp = 100000 });
        f.Change(101, a => a with { Position = f.Center + new Vector3(2f, 0f, 2f), ClassJob = 19, Hp = 100000, MaxHp = 100000 });
        f.Change(102, a => a with { Position = f.Center + new Vector3(-2f, 0f, 2f), ClassJob = 24, Hp = 100000, MaxHp = 100000 });
        f.Change(103, a => a with { Position = f.Center + new Vector3(0f, 0f, -2f), ClassJob = 28, Hp = 100000, MaxHp = 100000 });
        f.Change(104, a => a with { Position = f.Center + new Vector3(4f, 0f, 0f), ClassJob = 31, Hp = 100000, MaxHp = 100000 });
        f.Change(105, a => a with { Position = f.Center + new Vector3(-4f, 0f, 0f), ClassJob = 25, Hp = 100000, MaxHp = 100000 });
        f.Change(106, a => a with { Position = f.Center + new Vector3(2f, 0f, -4f), ClassJob = 34, Hp = 100000, MaxHp = 100000 });
        f.Change(107, a => a with { Position = f.Center + new Vector3(-2f, 0f, -4f), ClassJob = 39, Hp = 100000, MaxHp = 100000 });
        return f;
    }

    private static void EndwalkerSavageP1Client()
    {
        Initialize();

        var cfc809 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(809);
        Check(cfc809.HasValue && cfc809.Value.TerritoryType.RowId == 1003, "Lumina CFC 809 -> T1003 (P1SErichthonios)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10576) is { } n1 && !string.IsNullOrEmpty(n1.Singular.ToString()), "Lumina BNpcName 10576 P1SErichthonios");

        var cfc811 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(811);
        Check(cfc811.HasValue && cfc811.Value.TerritoryType.RowId == 1005, "Lumina CFC 811 -> T1005 (P2SHippokampos)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10348) is { } n2 && !string.IsNullOrEmpty(n2.Singular.ToString()), "Lumina BNpcName 10348 P2SHippokampos");

        var cfc807 = Service.LuminaRow<Lumina.Excel.Sheets.ContentFinderCondition>(807);
        Check(cfc807.HasValue && cfc807.Value.TerritoryType.RowId == 1007, "Lumina CFC 807 -> T1007 (P3SPhoinix)");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.BNpcName>(10720) is { } n3 && !string.IsNullOrEmpty(n3.Singular.ToString()), "Lumina BNpcName 10720 P3SPhoinix");

        Dictionary<uint, sbyte> expectedExtra = [];
        for (var aid = 26102u; aid <= 26107u; ++aid) expectedExtra[aid] = 5;
        for (var aid = 26114u; aid <= 26119u; ++aid) expectedExtra[aid] = 5;

        foreach (var def in new[] { EndwalkerSavageCatalog.P1SErichthonios, EndwalkerSavageCatalog.P2SHippokampos, EndwalkerSavageCatalog.P3SPhoinix })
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

        // P2S default + SewageDeluge flooded Clipper bounds parity across all 4 corners
        foreach (byte corner in new byte[] { 1, 2, 3, 4 })
        {
            using var f2 = EwSavFixture(EndwalkerSavageCatalog.P2SHippokampos);
            f2.Frame(0);
            f2.Frame(1.0, packet: new MechanicEventMapEffect(corner, 0x00200010u), native: () => f2.Region.MapEffect(corner, 0x00200010u));
            f2.Frame(1.5, packet: new MechanicEventMapEffect(0x00, 0x00200010u), native: () => f2.Region.MapEffect(0x00, 0x00200010u));
            f2.Frame(9.5, packet: new MechanicEventMapEffect(0x00, 0x00020001u), native: () => f2.Region.MapEffect(0x00, 0x00020001u));
            for (var x = 80f; x <= 120f; x += 2.3f)
                for (var z = 76f; z <= 124f; z += 2.3f)
                    Check(f2.Source!.Arena.InBounds(new(x, z)) == f2.Native.Arena.Contains(new(x, 0f, z), 0f),
                        $"P2S SewageDeluge corner {corner} InBounds mismatch at ({x:F1},{z:F1})");
        }
    }

    private static void P1SErichthoniosFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSavFixture(EndwalkerSavageCatalog.P1SErichthonios);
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

        // 0..0x010000 HeavyHand + AetherialShackles
        BossCast(26153u, 5f);
        BossCast(26149u, 3f);
        t += 0.5;
        f.Change(100, a => a with { Statuses = [new(2744u, 0, 0, f.Native.Now.AddSeconds(5))] });
        f.Change(105, a => a with { Statuses = [new(2745u, 0, 0, f.Native.Now.AddSeconds(5))] });
        f.Frame(t);
        BossCast(26154u, 5f);
        t += 1.0;
        f.Change(100, a => a with { Statuses = [] });
        f.Change(105, a => a with { Statuses = [] });
        f.Frame(t);

        // 0x020000 GaolerFlail RL
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26102u, t, 11.5f) });
        f.Frame(t);
        t += 11.6;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 0.2;
        f.Change(20, a => a with { Cast = f.Spell(28070u, t, 1f) });
        f.Frame(t);
        t += 1.1;
        f.Change(20, a => a with { Cast = f.Spell(28075u, t, 1f) });
        f.Frame(t);
        t += 1.1;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);

        // 0x030000 KnockbackPurge
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26127u, t, 5f, target: 101) });
        f.Frame(t);
        t += 5.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 0.5;
        f.EffectAt(t, 26131u, 20, 101, c, 101);

        // 0x040000 GaolerFlail IO1 + 0x050000 WarderWrath
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26104u, t, 11.5f) });
        f.Frame(t);
        t += 11.6;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 0.2;
        f.Change(20, a => a with { Cast = f.Spell(28072u, t, 1f) });
        f.Frame(t);
        t += 1.1;
        f.Change(20, a => a with { Cast = f.Spell(28077u, t, 1f) });
        f.Frame(t);
        t += 1.1;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        BossCast(26154u, 5f);

        // 0x060000 Intemperance + position players across 8 distinct cells for assignment
        Vector3[] cells =
        [
            new(86f, 0f, 86f), new(100f, 0f, 86f), new(114f, 0f, 86f), new(114f, 0f, 100f),
            new(114f, 0f, 114f), new(100f, 0f, 114f), new(86f, 0f, 114f), new(86f, 0f, 100f),
        ];
        for (var i = 0; i < 8; ++i)
        {
            var pos = cells[i];
            f.Change((ulong)(100 + i), a => a with { Position = pos });
        }
        BossCast(26142u, 2f);
        uint[] asymmStates =
        [
            0x00800040u, 0x20001000u, 0x00020001u,
            0x00020001u, 0x00020001u, 0x00800040u,
            0x00800040u, 0x20001000u, 0x00020001u,
            0x00020001u, 0x20001000u, 0x00020001u,
            0x00800040u, 0x20001000u, 0x00020001u,
            0x00020001u, 0x00800040u, 0x00800040u,
            0x00800040u, 0x20001000u, 0x00020001u,
            0x00020001u, 0x20001000u, 0x00020001u,
        ];
        for (byte idx = 0; idx < 24; ++idx)
        {
            t += 0.02;
            var st = asymmStates[idx];
            f.Frame(t, packet: new MechanicEventMapEffect(idx, st), native: () => f.Region.MapEffect(idx, st));
        }
        BossCast(26143u, 10f);
        t += 0.5;
        f.EffectAt(t, 26148u, 20, 100, c, 100);
        BossCast(26154u, 5f);
        t += 0.5;
        f.EffectAt(t, 26148u, 20, 100, c, 100);
        BossCast(26154u, 5f);
        t += 0.5;
        f.EffectAt(t, 26148u, 20, 100, c, 100);

        // 0x070000 Knockback + 0x100000 ShiningCells + 0x110000 AetherflailRX
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26126u, t, 5f, target: 101) });
        f.Frame(t);
        t += 5.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        t += 0.5;
        f.EffectAt(t, 26130u, 20, 101, c, 101);
        BossCast(26134u, 7f);
        Check(f.Native.Arena.Contains(new(114f, 0f, 114f), 0f) == f.Source!.Arena.InBounds(new(114f, 114f)),
            "P1S ShiningCells bounds flip parity");

        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26114u, t, 11.5f) });
        f.Frame(t);
        t += 11.6;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x3524u, c));
        f.Change(1, a => a with { Statuses = [new(2195u, 0x14C, 0, f.Native.Now.AddSeconds(4))] });
        f.Frame(t += 0.1);
        Check(f.Native.Visible(f.NativeViewer).Any(v => v.Cast.Rule.Component == "AetherExplosion"), "P1S AetherExplosion visible cones");
        t += 0.2;
        f.Change(20, a => a with { Cast = f.Spell(28070u, t, 1f) });
        f.Frame(t);
        t += 1.1;
        f.Change(20, a => a with { Cast = f.Spell(28076u, t, 1f) });
        f.Frame(t);
        t += 1.1;
        f.Change(20, a => a with { Cast = null });
        f.Change(1, a => a with { Statuses = [] });
        f.Frame(t);
        f.Actors.RemoveAll(a => a.Id == 30);

        // Complete cells + SlamShut + Fourfold + Intemperance2 + ShiningCells -> reach CastStartFork 0x310000
        static double AdvanceToFork(CastrumFixture fx, Vector3 center, double nowT, uint forkAid)
        {
            void BC(uint aid, float dur, ulong tgt = 100)
            {
                nowT += 1.0;
                fx.Change(1, a => a with { Cast = fx.Spell(aid, nowT, dur, target: tgt) });
                fx.Frame(nowT);
                nowT += dur + 0.1;
                fx.Change(1, a => a with { Cast = null });
                fx.Frame(nowT);
            }
            // Knockback + Aetherflail + ShacklesOfTime + SlamShut
            BC(26126u, 5f, 101);
            nowT += 0.5; fx.EffectAt(nowT, 26130u, 20, 101, center, 101);
            BC(26116u, 11.5f);
            nowT += 0.2; fx.Change(20, a => a with { Cast = fx.Spell(28072u, nowT, 1f) }); fx.Frame(nowT);
            nowT += 1.1; fx.Change(20, a => a with { Cast = fx.Spell(28075u, nowT, 1f) }); fx.Frame(nowT);
            nowT += 1.1; fx.Change(20, a => a with { Cast = null }); fx.Frame(nowT);
            BC(26140u, 4f);
            nowT += 0.2; fx.Change(102, a => a with { Statuses = [new(2741u, 0, 0, fx.Native.Now.AddSeconds(12))] }); fx.Frame(nowT);
            BC(26153u, 5f);
            nowT += 0.5; fx.Change(102, a => a with { Statuses = [] }); fx.Frame(nowT);
            BC(26135u, 7f);
            // FourfoldShackles
            BC(26150u, 3f);
            for (var hit = 0; hit < 4; ++hit)
            {
                nowT += 0.5; fx.Change(100, a => a with { Statuses = [new(2744u, 0, 0, fx.Native.Now.AddSeconds(5))] });
                fx.Change(105, a => a with { Statuses = [new(2745u, 0, 0, fx.Native.Now.AddSeconds(5))] }); fx.Frame(nowT);
                nowT += 0.5; fx.Change(100, a => a with { Statuses = [] }); fx.Change(105, a => a with { Statuses = [] }); fx.Frame(nowT);
            }
            BC(26154u, 5f);
            // Intemperance 2 (with Flails overlap)
            BC(26142u, 2f);
            BC(26144u, 10f);
            nowT += 0.5; fx.EffectAt(nowT, 26148u, 20, 100, center, 100);
            nowT += 1.0; fx.Change(1, a => a with { Cast = fx.Spell(26102u, nowT, 11.5f) }); fx.Frame(nowT);
            nowT += 1.0; fx.EffectAt(nowT, 26148u, 20, 100, center, 100);
            nowT += 10.6; fx.Change(1, a => a with { Cast = null }); fx.Frame(nowT);
            nowT += 0.2; fx.Change(20, a => a with { Cast = fx.Spell(28070u, nowT, 1f) }); fx.Frame(nowT);
            nowT += 1.1; fx.Change(20, a => a with { Cast = fx.Spell(28075u, nowT, 1f) }); fx.Frame(nowT);
            nowT += 1.1; fx.Change(20, a => a with { Cast = null }); fx.Frame(nowT);
            nowT += 0.5; fx.EffectAt(nowT, 26148u, 20, 100, center, 100);
            BC(26154u, 5f);
            BC(26134u, 7f);
            // Enter Fork!
            nowT += 1.0;
            fx.Change(1, a => a with { Cast = fx.Spell(forkAid, nowT, forkAid == 26149u ? 3f : 4f) });
            fx.Frame(nowT);
            nowT += (forkAid == 26149u ? 3.1 : 4.1);
            fx.Change(1, a => a with { Cast = null });
            fx.Frame(nowT);
            return nowT;
        }

        // Branch Fork1 (26149)
        t = AdvanceToFork(f, c, t, 26149u);
        BossCast(26137u, 5f);
        BossCast(26137u, 5f);
        f.Change(100, a => a with { Statuses = [new(2744u, 0, 0, f.Native.Now.AddSeconds(5))] });
        f.Change(105, a => a with { Statuses = [new(2745u, 0, 0, f.Native.Now.AddSeconds(5))] });
        f.Frame(t += 0.3);
        f.Change(100, a => a with { Statuses = [] });
        f.Change(105, a => a with { Statuses = [] });
        f.Frame(t += 0.3);
        BossCast(26154u, 5f);
        BossCast(26140u, 4f);
        Check(f.Native.ActiveRules.Any(r => r.Component == "AetherExplosion"), "P1S Fork1 enters ShacklesOfTime cleanly");

        // Branch Fork2 (26140) using a clean second state run up to Fork2
        using var f2 = EwSavFixture(EndwalkerSavageCatalog.P1SErichthonios);
        f2.Change(1, a => a with { TargetId = 100 });
        double t2 = 0;
        f2.Frame(t2);
        void BC2(uint aid, float dur, ulong tgt = 100)
        {
            t2 += 1.0; f2.Change(1, a => a with { Cast = f2.Spell(aid, t2, dur, target: tgt) }); f2.Frame(t2);
            t2 += dur + 0.1; f2.Change(1, a => a with { Cast = null }); f2.Frame(t2);
        }
        BC2(26153u, 5f); BC2(26149u, 3f);
        f2.Change(100, a => a with { Statuses = [new(2744u, 0, 0, f2.Native.Now.AddSeconds(5))] });
        f2.Change(105, a => a with { Statuses = [new(2745u, 0, 0, f2.Native.Now.AddSeconds(5))] }); f2.Frame(t2 += 0.5);
        BC2(26154u, 5f);
        f2.Change(100, a => a with { Statuses = [] }); f2.Change(105, a => a with { Statuses = [] }); f2.Frame(t2 += 0.5);
        BC2(26102u, 11.5f);
        f2.Change(20, a => a with { Cast = f2.Spell(28070u, t2 += 0.2, 1f) }); f2.Frame(t2);
        f2.Change(20, a => a with { Cast = f2.Spell(28075u, t2 += 1.1, 1f) }); f2.Frame(t2);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(t2 += 1.1);
        BC2(26127u, 5f, 101); f2.EffectAt(t2 += 0.5, 26131u, 20, 101, c, 101);
        BC2(26104u, 11.5f);
        f2.Change(20, a => a with { Cast = f2.Spell(28072u, t2 += 0.2, 1f) }); f2.Frame(t2);
        f2.Change(20, a => a with { Cast = f2.Spell(28077u, t2 += 1.1, 1f) }); f2.Frame(t2);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(t2 += 1.1);
        BC2(26154u, 5f);
        BC2(26142u, 2f); BC2(26143u, 10f);
        f2.EffectAt(t2 += 0.5, 26148u, 20, 100, c, 100);
        BC2(26154u, 5f); f2.EffectAt(t2 += 0.5, 26148u, 20, 100, c, 100);
        BC2(26154u, 5f); f2.EffectAt(t2 += 0.5, 26148u, 20, 100, c, 100);
        BC2(26126u, 5f, 101); f2.EffectAt(t2 += 0.5, 26130u, 20, 101, c, 101);
        BC2(26134u, 7f);
        BC2(26114u, 11.5f);
        f2.Change(20, a => a with { Cast = f2.Spell(28070u, t2 += 0.2, 1f) }); f2.Frame(t2);
        f2.Change(20, a => a with { Cast = f2.Spell(28076u, t2 += 1.1, 1f) }); f2.Frame(t2);
        f2.Change(20, a => a with { Cast = null }); f2.Frame(t2 += 1.1);
        t2 = AdvanceToFork(f2, c, t2, 26140u);
        BC2(26127u, 5f, 101);
        f2.EffectAt(t2 += 0.5, 26131u, 20, 101, c, 101);
        f2.Change(102, a => a with { Statuses = [new(2741u, 0, 0, f2.Native.Now.AddSeconds(1))] }); f2.Frame(t2 += 0.3);
        f2.Change(102, a => a with { Statuses = [] }); f2.Frame(t2 += 0.3);
        BC2(26154u, 5f);
        BC2(26149u, 3f);
        Check(f2.Native.ActiveRules.Any(r => r.Component == "Shackles"), "P1S Fork2 enters AetherialShackles cleanly");
    }

    private static void P2SHippokamposFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSavFixture(EndwalkerSavageCatalog.P2SHippokampos);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x359Cu, new(100f, 0f, 92f)));
        f.Actors.Add(Cll1Fixture.Actor(31, 0x386Au, new(100f, 0f, 70f)));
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

        // 0 MurkyDepths + 0x010000 DoubledImpact (also verify non-tank viewer perspective)
        BossCast(26675u, 5f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26674u, t, 5f, target: 100) });
        f.Frame(t);
        Check(f.Native.Hints(f.Native.Actors[104]).Any(h => h.Text == "GTFO from tank!"), "P2S DoubledImpact non-tank hint");
        t += 5.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);

        // 0x100000 SewageDeluge + 0x110000 Cataract + 0x120000 Coherence
        BossCast(26640u, 5f);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00200010u), native: () => f.Region.MapEffect(2, 0x00200010u));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x00200010u), native: () => f.Region.MapEffect(0, 0x00200010u));
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(0, 0x00020001u), native: () => f.Region.MapEffect(0, 0x00020001u));
        BossCast(26648u, 8f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26651u, t, 12f) });
        f.Frame(t, packet: new MechanicEventTether(30, 84u, 100), native: () => f.Region.Tether(30, 84u, 100));
        t += 12.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.5, 26652u, 1, 100, c, 100);
        BossCast(26675u, 5f);

        // 0x140000 OminousBubbling + Shockwave + 0x150000 PredatoryAvarice + Cataract
        BossCast(26666u, 3f);
        BossCast(26671u, 8f);
        f.EffectAt(t += 0.5, 26667u, 20, 102, c, 102);
        BossCast(26663u, 4f);
        f.Change(104, a => a with { Statuses = [new(2768u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Change(102, a => a with { Statuses = [new(2769u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Frame(t += 0.5);
        BossCast(26647u, 8f);
        f.Change(104, a => a with { Statuses = [] });
        f.Change(102, a => a with { Statuses = [] });
        f.Frame(t += 0.5);

        // 0x200000 Flow1 -> DoubledImpact -> MurkyDepths -> Deluge reset
        BossCast(26654u, 5f);
        f.Change(104, a => a with { Statuses = [new(2770u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Change(105, a => a with { Statuses = [new(2771u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Frame(t += 0.5);
        f.Change(104, a => a with { Statuses = [new(2656u, 0, 0, f.Native.Now.AddSeconds(3))] });
        f.Frame(t += 0.5);
        f.Change(104, a => a with { Statuses = [] });
        f.Change(105, a => a with { Statuses = [] });
        f.Frame(t += 0.5);
        f.Frame(t += 0.2, packet: new MechanicEventMapEffect(2, 0x00080004u), native: () => f.Region.MapEffect(2, 0x00080004u));
        BossCast(26674u, 5f);
        BossCast(26675u, 5f);

        // 0x300000 SewageDeluge2 -> Shockwave -> KampeosHarma -> DoubledImpact -> MurkyDepths -> Flow2 -> Cataract
        BossCast(26640u, 5f);
        BossCast(26671u, 8f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26659u, t, 8.5f), Position = new(90f, 0f, 90f) });
        f.Frame(t);
        f.Frame(t += 0.2, packet: new MechanicEventIcon(145u, 100, 100), native: () => f.Region.Icon(100, 145u, 100));
        f.Frame(t += 0.1, packet: new MechanicEventIcon(149u, 101, 101), native: () => f.Region.Icon(101, 149u, 101));
        t += 8.3;
        f.Change(1, a => a with { Cast = null, Targetable = false });
        f.Frame(t);
        f.EffectAt(t += 0.5, 26660u, 1, 100, c, 100);
        f.Change(1, a => a with { Targetable = true, Position = c });
        f.Frame(t += 0.5);
        BossCast(26674u, 5f);
        BossCast(26675u, 5f);

        BossCast(28098u, 5f);
        f.Change(104, a => a with { Statuses = [new(2770u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Frame(t += 0.5);
        BossCast(26679u, 3f);
        f.Change(104, a => a with { Statuses = [new(2656u, 0, 0, f.Native.Now.AddSeconds(3))] });
        f.Frame(t += 0.5);
        f.EffectAt(t += 0.3, 26680u, 20, 100, c, 100);
        f.Change(104, a => a with { Statuses = [new(2772u, 0, 0, f.Native.Now.AddSeconds(10))] });
        f.Frame(t += 0.5);
        BossCast(26679u, 3f);
        f.Change(104, a => a with { Statuses = [new(2656u, 0, 0, f.Native.Now.AddSeconds(3))] });
        f.Frame(t += 0.5);
        f.EffectAt(t += 0.3, 26680u, 20, 100, c, 100);
        f.Change(104, a => a with { Statuses = [] });
        f.Frame(t += 0.5);
        BossCast(26647u, 8f);

        // 0x400000 Avarice + Dissociation + Cataract & 0x410000 Dissociation + SewageEruption + Flood + Coherence
        BossCast(26663u, 4f);
        BossCast(26668u, 4f);
        t += 1.0;
        f.Change(31, a => a with { Cast = f.Spell(26670u, t, 5f) });
        f.Frame(t);
        t += 5.1;
        f.Change(31, a => a with { Cast = null });
        f.Frame(t);
        BossCast(26647u, 8f);

        BossCast(26668u, 4f);
        BossCast(26672u, 5f);
        t += 0.3;
        f.Change(20, a => a with { Cast = f.Spell(26673u, t, 4f, c + Vector3.UnitX * 3f) });
        f.Frame(t);
        BossCast(26679u, 3f);
        t += 1.5;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        BossCast(26651u, 12f);
        f.EffectAt(t += 0.5, 26652u, 1, 100, c, 100);
    }

    private static void P3SPhoinixFullTest()
    {
        var c = new Vector3(100f, 0f, 100f);
        double t = 0;
        using var f = EwSavFixture(EndwalkerSavageCatalog.P3SPhoinix);
        f.Change(1, a => a with { HitboxRadius = 5.98f });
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

        // 0 ScorchedExaltation -> 0x010000 HeatOfCondemnation -> 0x020000 FireplumeMulti + Cinderwing
        BossCast(26374u, 5f);
        t += 1.0;
        f.Change(1, a => a with { Cast = f.Spell(26368u, t, 6f) });
        f.Frame(t, packet: new MechanicEventTether(100, 89u, 1), native: () => f.Region.Tether(100, 89u, 1));
        Check(f.Native.Hints(f.Native.Actors[104]).Any(h => h.Text == "GTFO from tankbuster!"), "P3S HeatOfCondemnation non-tank hint");
        t += 6.1;
        f.Change(1, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.5, 26369u, 20, 100, c, 100);
        f.Frame(t += 0.2, packet: new MechanicEventTether(100, 89u, 0), native: () => f.Region.Tether(100, 89u, 0));

        BossCast(26304u, 5f);
        t += 0.2;
        f.Change(20, a => a with { Position = new(115f, 0f, 100f), Cast = f.Spell(26305u, t, 2f) });
        f.Frame(t);
        for (var p = 0; p < 9; ++p)
        {
            t += 0.3;
            f.Change(20, a => a with { Cast = p % 2 == 0 ? f.Spell(26305u, t, 1f) : null });
            f.Frame(t);
        }
        BossCast(26370u, 5f);

        // 0x030000 DarkenedFire + BrightenedFire
        f.Actors.Add(Cll1Fixture.Actor(40, 0x3545u, new(90f, 0f, 90f)));
        f.Actors.Add(Cll1Fixture.Actor(41, 0x3545u, new(110f, 0f, 90f)));
        BossCast(26297u, 6f);
        BossCast(26300u, 5f);
        for (var i = 0; i < 8; ++i)
        {
            var iconTarget = (uint)(100 + i);
            f.Frame(t += 0.1, packet: new MechanicEventIcon((uint)(268 + i), iconTarget, iconTarget),
                native: () => f.Region.Icon(iconTarget, (uint)(268 + i), iconTarget));
            f.EffectAt(t += 0.1, 26301u, 1, (ulong)(100 + i), c, (ulong)(100 + i));
        }
        t += 7.0;
        f.Frame(t);
        f.Actors.RemoveAll(a => a.Id is 40 or 41);

        // 0x040000..0x070000 -> FlyAwayBirds -> FledglingFlight -> GloryplumeMulti -> FountainOfFire
        BossCast(26368u, 6f); f.EffectAt(t += 0.5, 26369u, 20, 100, c, 100);
        BossCast(26374u, 5f);
        BossCast(26318u, 3f);
        BossCast(26302u, 5f);
        t += 0.2;
        f.Change(20, a => a with { Cast = f.Spell(28035u, t, 20f, c) });
        f.Frame(t);
        BossCast(26372u, 3f);
        BossCast(26371u, 5f);
        t += 0.2;
        f.Change(20, a => a with { Cast = null });
        f.Frame(t, packet: new MechanicEventMapEffect(0x00, 0x00080004u), native: () => f.Region.MapEffect(0x00, 0x00080004u));
        BossCast(26368u, 6f); f.EffectAt(t += 0.5, 26369u, 20, 100, c, 100);

        // 0x100000 FlyAwayBirds
        BossCast(26302u, 5f);
        f.Change(1, a => a with { Targetable = false });
        f.Frame(t += 0.5);
        t += 0.5;
        f.Change(1, a => a with { Position = new(100f, 0f, 82f), Cast = f.Spell(26364u, t, 6f) });
        f.Change(20, a => a with { Cast = f.Spell(26365u, t, 7f, new(100f, 0f, 82f)) });
        f.Frame(t);
        t += 6.1;
        f.Change(1, a => a with { Cast = null });
        f.Change(20, a => a with { Cast = null });
        f.Frame(t);
        f.EffectAt(t += 0.5, 26367u, 20, 100, c, 100);

        // Small birds -> die -> Large birds -> tethers -> die -> Boss reappears
        var sb1 = Cll1Fixture.Actor(50, 0x3541u, new(90f, 0f, 100f)) with { TargetId = 100 };
        f.Actors.Add(sb1);
        f.Frame(t += 1.0);
        f.Change(50, a => a with { Dead = true, Hp = 0, Targetable = false });
        f.Frame(t += 1.0);

        var lb1 = Cll1Fixture.Actor(51, 0x3543u, new(90f, 0f, 100f)) with { TargetId = 100 };
        var lb2 = Cll1Fixture.Actor(52, 0x3543u, new(110f, 0f, 100f)) with { TargetId = 101 };
        var lb3 = Cll1Fixture.Actor(53, 0x3543u, new(100f, 0f, 90f)) with { TargetId = 100 };
        var lb4 = Cll1Fixture.Actor(54, 0x3543u, new(100f, 0f, 110f)) with { TargetId = 101 };
        f.Actors.AddRange([lb1, lb2, lb3, lb4]);
        f.Frame(t += 1.0);
        for (ulong bird = 51; bird <= 54; ++bird)
        {
            var birdId = (uint)bird;
            f.Change(birdId, a => a with { Tethers = [new(1, 104)] });
            f.Frame(t += 0.2, packet: new MechanicEventTether(birdId, 1u, 104), native: () => f.Region.Tether(birdId, 1u, 104));
            f.Change(104, a => a with { Tethers = [new(1, 105)] });
            f.Frame(t += 0.2, packet: new MechanicEventTether(104, 1u, 105), native: () => f.Region.Tether(104, 1u, 105));
            f.Change(birdId, a => a with { Tethers = [] });
            f.Frame(t += 0.2, packet: new MechanicEventTether(birdId, 1u, 0), native: () => f.Region.Tether(birdId, 1u, 0));
            f.Change(104, a => a with { Tethers = [] });
            f.Frame(t += 0.2, packet: new MechanicEventTether(104, 1u, 0), native: () => f.Region.Tether(104, 1u, 0));
        }
        f.Frame(t += 0.2);
        f.Frame(t += 0.2);
        foreach (var id in new ulong[] { 51, 52, 53, 54 })
            f.Change(id, a => a with { Dead = true, Hp = 0, Targetable = false });
        f.Frame(t += 1.0);
        f.Change(1, a => a with { Position = c, Targetable = true });
        f.Frame(t += 1.0);

        // 0x200000 DeadRebirth -> Heat -> FledglingFlight -> GloryplumeMulti -> FountainOfFire
        BossCast(26340u, 10f);
        BossCast(26368u, 6f); f.EffectAt(t += 0.5, 26369u, 20, 100, c, 100);
        BossCast(26282u, 3f);
        f.Frame(t += 0.2, packet: new MechanicEventIcon(296u, 100, 100), native: () => f.Region.Icon(100, 296u, 100));
        f.Actors.Add(Cll1Fixture.Actor(60, 0x3540u, new(110f, 0f, 100f)) with { Cast = f.Spell(26342u, t += 0.5, 4f) });
        f.Frame(t);
        f.Change(60, a => a with { Cast = null });
        f.Frame(t += 4.1);

        BossCast(26314u, 5f);
        f.EffectAt(t += 0.5, 26316u, 1, 100, c, 100);
        f.EffectAt(t += 0.5, 26317u, 20, 100, c, 100);
        BossCast(26343u, 6f);
        BossCast(26346u, 6f);
        for (ulong ss = 70; ss < 76; ++ss)
        {
            var ssId = (uint)ss;
            f.Actors.Add(Cll1Fixture.Actor(ss, 0x3544u, new(90f, 0f, 90f)));
            f.Change(ss, a => a with { Tethers = [new(1, 100)] });
            f.Frame(t += 0.1, packet: new MechanicEventTether(ssId, 1u, 100), native: () => f.Region.Tether(ssId, 1u, 100));
            f.EffectAt(t += 0.2, 26348u, ss, 100, c, 100);
        }

        // 0x300000..0x360000 Exaltation x2 -> Heat -> Firestorms -> Flames+Ashplume -> ConesStorms -> DarkblazeTwister!
        BossCast(26374u, 5f); BossCast(26374u, 5f);
        BossCast(26368u, 6f); f.EffectAt(t += 0.5, 26369u, 20, 100, c, 100);
        BossCast(26352u, 5f);
        var vz = Cll1Fixture.Actor(80, 0x1EA1FAu, new(95f, 0f, 95f)) with { EventState = 1 };
        f.Actors.Add(vz);
        BossCast(26353u, 3f);
        for (var i = 0; i < 6; ++i)
        {
            var id = (ulong)(90 + i);
            var act = i < 2 ? 26354u : i < 4 ? 26355u : 26356u;
            var dur = 7f + i * 0.5f;
            f.Actors.Add(Cll1Fixture.Actor(id, 0x233Cu, c) with { Rotation = i * 0.8f, Cast = f.Spell(act, t + 0.2, dur) });
        }
        f.Frame(t += 0.2);
        BossCast(26306u, 5f);
        f.EffectAt(t += 0.5, 26307u, 20, 100, c, 100);
        BossCast(26353u, 3f);
        BossCast(26357u, 8f);
        for (var i = 0; i < 6; ++i) f.Change((ulong)(90 + i), a => a with { Cast = null });
        f.Frame(t += 0.3);

        // 0x360000 DarkblazeTwister (Voidzone obstacle + DarkTwister stopAtWall KB + BurningTwister donut + SearingBreeze + Ashplume)
        var dt = Cll1Fixture.Actor(81, 0x3547u, new(92f, 0f, 100f)) with { Cast = f.Spell(26361u, t + 1.2, 17f, new(92f, 0f, 100f)) };
        var bt = Cll1Fixture.Actor(82, 0x3547u, new(108f, 0f, 100f)) with { Cast = f.Spell(26362u, t + 1.2, 19f, new(108f, 0f, 100f)) };
        f.Actors.AddRange([dt, bt]);
        BossCast(26360u, 4f);
        BossCast(26372u, 3f);
        BossCast(26308u, 5f);
        f.Change(81, a => a with { Cast = null });
        f.Frame(t += 0.5);
        f.Change(82, a => a with { Cast = null });
        f.Frame(t += 0.5);
        f.EffectAt(t += 0.5, 26362u, 82, 100, c, 100);
        f.EffectAt(t += 0.2, 26362u, 82, 100, c, 100);
        f.EffectAt(t += 0.5, 26309u, 20, 100, c, 100);
    }
}
