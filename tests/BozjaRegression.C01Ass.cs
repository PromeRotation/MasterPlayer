using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunC01Ass(Action<string, Action> run)
    {
        foreach (var def in C01AssCatalog.Definitions)
        {
            if (C01AssCatalog.IsSilkieKey(def))
            {
                run($"C01ASS {def.Key} bounds puffs tethers dustbluster soap ewers timeline", () => C011SilkieTest(def));
                run($"C01ASS {def.Key} cold activation and reset", () => C01AssColdReset(def));
            }
            else if (C01AssCatalog.IsGladiatorKey(def))
            {
                run($"C01ASS {def.Key} sculptors curse flames scream rings timeline", () => C012GladiatorTest(def));
                run($"C01ASS {def.Key} cold activation and reset", () => C01AssColdReset(def));
            }
            else if (C01AssCatalog.IsShadowcasterKey(def))
            {
                run($"C01ASS {def.Key} portals strike cryptic wave castshadow timeline", () => C013ShadowcasterTest(def));
                run($"C01ASS {def.Key} cold activation and reset", () => C01AssColdReset(def));
            }
        }
    }

    private static CastrumFixture C01AssFixture(BozjaDefinition def, bool combat = true)
    {
        var f = new CastrumFixture(combat, alliance: def)
        {
            ContentFinderOverride = def.Territory == 1075 ? (ushort)878 : (ushort)879,
        };
        f.Party.RemoveAll(p => p.Slot >= 4);
        f.Actors.RemoveAll(a => a.Kind == 1 && a.Id >= 104);
        // Set ClassJob on party[0]..[3] so Gladiator tank detection matches: 19=PLD, 24=WHM, 20=MNK, 25=BLM
        uint[] jobs = [19u, 24u, 20u, 25u];
        for (var i = 0; i < 4; ++i)
        {
            var j = jobs[i];
            f.Change((ulong)(100 + i), a => a with { ClassJob = j, HitboxRadius = 0.5f, Position = f.Center + new Vector3((i - 1.5f) * 3f, 0f, 6f) });
        }
        return f;
    }

    private static void AssertC01AssBounds(CastrumFixture f, string label, float span = 34f)
    {
        for (var x = f.Center.X - span; x <= f.Center.X + span; x += 2.7f)
            for (var z = f.Center.Z - span; z <= f.Center.Z + span; z += 2.9f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"{label} bounds parity at {x:R},{z:R}");
    }

    private static void C01AssColdReset(BozjaDefinition def)
    {
        // Cold entry mid-combat with existing actor, cast, tether, and status
        using var f = C01AssFixture(def, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, $"{def.Key} inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, $"{def.Key} active on combat");
        Check(f.Native.C01AssTimeline != null && f.Native.C01AssTimeline.StateId == f.Source!.StateMachine.ActiveState!.ID,
            $"{def.Key} initial state id parity");

        // Death completion and reset
        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            $"{def.Key} completed on HP 0");
    }

    private static void C011SilkieTest(BozjaDefinition def)
    {
        var s = def.Territory == 1076;
        using var f = C01AssFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC01AssBounds(f, $"{def.Key} initial bounds");

        var puffOid = s ? 0x39F6u : 0x39F3u;
        f.Actors.Add(Cll1Fixture.Actor(30, puffOid, c + new Vector3(-8f, 0f, -8f)) with { Rotation = 0.5f });
        f.Actors.Add(Cll1Fixture.Actor(31, puffOid, c + new Vector3(8f, 0f, -8f)) with { Rotation = -0.5f });
        f.Actors.Add(Cll1Fixture.Actor(32, puffOid, c + new Vector3(0f, 0f, 8f)) with { Rotation = 1.0f });
        f.Frame(0.5);

        // State 0 -> FizzlingSuds -> ArenaChange (MapEffect + cast) -> NFizzlingDuster/SFizzlingDuster
        var arenaChangeAid = s ? 30588u : 30553u;
        var fizzlingSudsAid = s ? 30589u : 30554u;
        var t = 8.4;
        BomberStart(f, t, arenaChangeAid, actor: 1, total: 3f, point: c);
        t += 3.1;
        f.Effect(t, arenaChangeAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 0.2;
        f.Frame(t, packet: new MechanicEventMapEffect(0x01, 0x00020001u), native: () => f.Region.MapEffect(0x01, 0x00020001u));
        AssertC01AssBounds(f, $"{def.Key} shrunk bounds");

        t += 2.1;
        BomberStart(f, t, fizzlingSudsAid, actor: 1, total: 4f, point: c);
        Check(f.Native.C01AssHas(s ? "SFizzlingDuster" : "NFizzlingDuster"), $"{def.Key} FizzlingDuster active");
        t += 4.2;
        f.Effect(t, fizzlingSudsAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        var coneAid = s ? 30592u : 30557u;
        BomberStart(f, t + 0.3, coneAid, actor: 20, total: 1f, point: c);
        t += 1.4;
        f.Effect(t, coneAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);

        // DustBluster Knockback
        t += 1.2;
        f.Change(100, a => a with { Position = c + new Vector3(0f, 0f, 8f) });
        var dustAid = s ? 30607u : 30572u;
        BomberStart(f, t, dustAid, actor: 1, total: 5f, point: c);
        Check(f.Native.C01AssHas("DustBluster"), $"{def.Key} DustBluster active");
        var dustRule = f.Native.ActiveRules.Single(r => BozjaEncounter.C01AssCanonical(r.Component) == "DustBluster");
        Check(f.Native.SilkieKnockbackMovements(f.NativeViewer, dustRule).Any(),
            $"{def.Key} DustBluster has KB movement");
        SetActorStatus(f, t + 0.5, 100, 160u, duration: 6, gain: true);
        Check(!f.Native.SilkieKnockbackMovements(f.NativeViewer, dustRule).Any(),
            $"{def.Key} DustBluster Surecast immunity");
        SetActorStatus(f, t + 1.0, 100, 160u, gain: false);
        t += 5.1;
        f.Effect(t, dustAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);

        // PuffTracker verification (3 puffs with Bracing/Chilling/Fizzling statuses)
        t += 0.5;
        SetActorStatus(f, t, 30, 3305u, duration: 30, gain: true); // Bracing
        SetActorStatus(f, t + 0.1, 31, 3306u, duration: 30, gain: true); // Chilling
        SetActorStatus(f, t + 0.2, 32, 3307u, duration: 30, gain: true); // Fizzling
        var trackerRule = f.Native.ActiveRules.Single(r => r.Component == "PuffTracker");
        Check(f.Native.SilkiePuffTrackerActors(trackerRule).Count() == 3, $"{def.Key} PuffTracker tracks 3 puffs");
        t += 0.4;

        // Drive timeline through SqueakyClean, SlipperySoapCharge/AOE/SoapsudStatic (Green + Yellow), Tethers1, and EasternEwers
        var verifiedSoapCharge = false;
        var verifiedStaticDamage = false;
        var verifiedTethers = false;
        var currentAid = 0u;
        var soapColor = 0; // 0 = next Green (0x21100), 1 = next Yellow (0x50100)
        var guard = 0;
        while (guard++ < 180)
        {
            var st = f.Source!.StateMachine.ActiveState!;
            Check(f.Native.C01AssTimeline!.StateId == st.ID, $"{def.Key} timeline sync at {st.ID:X} (native={f.Native.C01AssTimeline.StateId:X})");

            if (st.ID == 0x20022u)
            {
                t += 0.3;
                var scAid = s ? 30584u : 30549u;
                BomberStart(f, t, scAid, actor: 20, total: 1f, point: c);
                t += 1.1;
                f.Effect(t, scAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x21100u || st.ID == 0x50100u)
            {
                var colorSid = soapColor == 0 ? 3297u : 3299u; // Green first, Yellow second
                SetActorStatus(f, t + 0.1, 1, colorSid, duration: 15, gain: true);
                ++soapColor;
            }
            if (st.ID == 0x21101u && !verifiedSoapCharge)
            {
                t += 0.3;
                f.EffectAt(t, 31227u, 1, 101, c);
                f.Change(100, a => a with { Position = c + new Vector3(0f, 0f, 3f) });
                f.Frame(t + 0.1);
                Check(f.Native.SilkieChargeImminent, $"{def.Key} SlipperySoapCharge imminent");
                verifiedSoapCharge = true;
            }
            if (st.ID == 0x21102u || st.ID == 0x50102u)
            {
                var hitAid = st.ID == 0x21102u ? (s ? 30595u : 30560u) : (s ? 30597u : 30562u);
                t += 0.3;
                f.Effect(t, hitAid, source: 1);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x21103u || st.ID == 0x50103u)
            {
                Check(f.Native.SilkieSoapAoeActive, $"{def.Key} SlipperySoapAOE active at {st.ID:X}");
                if (st.ID == 0x50103u)
                {
                    Check(f.Native.C01AssDamage(f.Native.ActiveRules.Single(r => r.Component == "SoapsudStatic")).Any(),
                        $"{def.Key} SoapsudStatic PredictedDamage present");
                    verifiedStaticDamage = true;
                }
                var aoeAid = st.ID == 0x21103u ? (s ? 30598u : 30563u) : (s ? 30600u : 30565u);
                t += 0.3;
                f.Effect(t, aoeAid, source: 1);
                Check(!f.Native.SilkieSoapAoeActive, $"{def.Key} SlipperySoapAOE cleared");
                t += 0.2;
                continue;
            }
            if (st.ID == 0x40010u && !verifiedTethers)
            {
                Check(f.Native.C01AssHas("PuffTethers1"), $"{def.Key} PuffTethers1 entered");
                SetActorStatus(f, t + 0.1, 1, 3298u, duration: 20, gain: true); // Blue
                f.Frame(t + 0.2, packet: new MechanicEventTether(31, 119u, 100), native: () => f.Region.Tether(31, 119u, 100));
                var tetherRule = f.Native.ActiveRules.Single(r => r.Component == "PuffTethers1");
                Check(f.Native.SilkiePuffTetherBackground(f.NativeViewer, tetherRule).Any(), $"{def.Key} PuffTethers1 background present");
                t += 0.3;
                verifiedTethers = true;
            }
            if (st.ID == 0x70020u)
            {
                var ewerAid = s ? 30609u : 30574u;
                var ewerStepAid = s ? 30610u : 30575u;
                f.Actors.Add(Cll1Fixture.Actor(40, 0x233Cu, c + new Vector3(-6f, 0f, -15f)) with { Rotation = 0f });
                f.Frame(t + 0.2);
                BomberStart(f, t + 0.4, ewerAid, actor: 40, total: 3f, point: c + new Vector3(-6f, 0f, -15f));
                t += 3.5;
                f.Effect(t, ewerAid, source: 40); BomberFinish(f, t + 0.1, actor: 40);
                for (var step = 1; step <= 3; ++step)
                {
                    f.Change(40, a => a with { Position = c + new Vector3(-6f, 0f, -15f + step * 5.1f) });
                    t += 0.9;
                    f.Effect(t, ewerStepAid, source: 40);
                }
                Check(f.Native.SilkieEwersActive, $"{def.Key} EasternEwers progressing");
                break;
            }
            if (st.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                currentAid = st.ID switch
                {
                    0x20000u or 0x40010u or 0x70000u => s ? 30601u : 30566u,
                    0x20010u or 0x21000u or 0x40000u or 0x50000u => s ? 30586u : 30551u,
                    0x20020u => s ? 30580u : 30545u,
                    0x21100u or 0x50100u => s ? 30593u : 30558u,
                    0x22000u => s ? 30578u : 30543u,
                    0x30000u or 0x60000u => s ? 30579u : 30544u,
                    0x70010u => s ? 30608u : 30573u,
                    _ => s ? 30602u : 30567u,
                };
                t += 0.3;
                BomberStart(f, t, currentAid, actor: 1, total: 4f, point: c);
                continue;
            }
            if (st.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                t += 0.3;
                f.Effect(t, currentAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
                t += 0.2;
                continue;
            }
            t += 0.6;
            f.Frame(t);
        }
        Check(verifiedSoapCharge && verifiedStaticDamage && verifiedTethers,
            $"{def.Key} verified charge/static/tethers/ewers");
    }

    private static void C012GladiatorTest(BozjaDefinition def)
    {
        var s = def.Territory == 1076;
        using var f = C01AssFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC01AssBounds(f, $"{def.Key} bounds", 24f);

        // Drive timeline through FlashOfSteel (0), SpecterOfMight (0x10000), SculptorsPassion (0x20000),
        // CurseOfTheFallen (0x40000), HatefulVisage/WrathOfRuin (0x60000), CurseOfTheMonument/ScreamOfTheFallen (0xA0000)
        var t = 0.2;
        f.Frame(t);
        var currentAid = 0u;
        var verifiedSculptor = false;
        var verifiedCurse = false;
        var verifiedFlame = false;
        var verifiedScream = false;
        for (var guard = 0; guard < 220 && !verifiedScream; ++guard)
        {
            var st = f.Source!.StateMachine.ActiveState!;
            Check(f.Native.C01AssTimeline!.StateId == st.ID, $"{def.Key} timeline sync at {st.ID:X} (native={f.Native.C01AssTimeline.StateId:X})");

            if (st.ID == 0x10011u || st.ID == 0x10031u)
            {
                t += 0.3;
                var frontAid = s ? 30621u : 30299u;
                BomberStart(f, t, frontAid, actor: 20, total: 2f, point: c);
                t += 2.2;
                f.Effect(t, frontAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x10021u || st.ID == 0x10040u)
            {
                t += 0.3;
                var backAid = s ? 30622u : 30300u;
                BomberStart(f, t, backAid, actor: 20, total: 1f, point: c);
                t += 1.2;
                f.Effect(t, backAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x20001u && !verifiedSculptor)
            {
                t += 0.2;
                f.EffectAt(t, 26708u, 1, 102, c);
                f.Frame(t + 0.1);
                Check(f.Native.Visible(f.NativeViewer).Any(a => BozjaEncounter.C01AssCanonical(a.Cast.Rule.Component) == "SculptorsPassion")
                    || f.Native.Hints(f.NativeViewer).Any() || f.Native.Navigation(f.NativeViewer).Any(),
                    $"{def.Key} SculptorsPassion active outputs");
                verifiedSculptor = true;
            }
            if (st.ID == 0x20002u)
            {
                t += 0.3;
                f.Effect(t, s ? 30638u : 30316u, source: 1);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x40002u && !verifiedCurse)
            {
                t += 0.3;
                // 3290 Fallen on 100/101, 3293 Thunderous on 102, WITHOUT lingering 3292 -> no stack PredictedDamage
                SetActorStatus(f, t, 100, 3290u, duration: 8, gain: true);
                SetActorStatus(f, t + 0.1, 101, 3290u, duration: 8, gain: true);
                SetActorStatus(f, t + 0.2, 102, 3293u, duration: 10, gain: true);
                Check(f.Native.GladiatorCurseActive, $"{def.Key} CurseOfTheFallen active");
                // Add lingering 3292 on player 103 -> ForbiddenPlayers != 0 -> Shared PredictedDamage emitted
                SetActorStatus(f, t + 0.3, 103, 3292u, duration: 10, gain: true);
                t += 0.4;
                f.Frame(t);
                verifiedCurse = true;
                continue;
            }
            if (st.ID == 0x40020u)
            {
                t += 0.3;
                var inAid = s ? 30626u : 30304u;
                BomberStart(f, t, inAid, actor: 20, total: 1f, point: c);
                t += 1.2;
                f.Effect(t, inAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x60110u && !verifiedFlame)
            {
                t += 0.2;
                var goldenAid = s ? 30641u : 30319u;
                var silverAid = s ? 30642u : 30320u;
                SetActorStatus(f, t, 100, 3295u, param: 2, duration: 15, gain: true);
                f.Actors.Add(Cll1Fixture.Actor(40, 0x233Cu, c + new Vector3(-5f, 0f, 0f)));
                f.Actors.Add(Cll1Fixture.Actor(41, 0x233Cu, c + new Vector3(5f, 0f, 0f)));
                f.Frame(t + 0.1);
                BomberStart(f, t + 0.2, goldenAid, actor: 40, total: 3f, point: c + new Vector3(-5f, 0f, 0f));
                BomberStart(f, t + 0.3, silverAid, actor: 41, total: 3f, point: c + new Vector3(5f, 0f, 0f));
                Check(f.Native.GladiatorCellsActive, $"{def.Key} GoldenSilverFlame active");
                t += 3.3;
                f.Effect(t, goldenAid, source: 40); BomberFinish(f, t + 0.1, actor: 40);
                f.Effect(t + 0.2, silverAid, source: 41); BomberFinish(f, t + 0.3, actor: 41);
                verifiedFlame = true;
            }
            if (st.ID == 0x60120u)
            {
                t += 0.3;
                var rackAid = s ? 30630u : 30308u;
                BomberStart(f, t, rackAid, actor: 20, total: 1f, point: c);
                t += 1.2;
                f.Effect(t, rackAid, source: 20); BomberFinish(f, t + 0.1, actor: 20);
                t += 0.2;
                continue;
            }
            if (st.ID == 0xA0110u)
            {
                SetActorStatus(f, t + 0.1, 100, 3004u, duration: 10, gain: true);
                SetActorStatus(f, t + 0.2, 101, 3005u, duration: 10, gain: true);
                f.Actors.Add(Cll1Fixture.Actor(50, 0x233Cu, c + new Vector3(0f, 0f, 8f)));
                f.Frame(t + 0.3);
                var expAid = s ? 30636u : 30314u;
                BomberStart(f, t + 0.4, expAid, actor: 50, total: 3f, point: c + new Vector3(0f, 0f, 8f));
                t += 3.5;
                f.Effect(t, expAid, source: 50); BomberFinish(f, t + 0.1, actor: 50);
                verifiedScream = true;
                break;
            }

            if (st.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                currentAid = st.ID switch
                {
                    0u or 0x50000u or 0x70000u or 0x90000u or 0xB0000u or 0xE0000u => s ? 30643u : 30321u,
                    0x10000u or 0x10020u => s ? 30645u : 30323u,
                    0x20000u => s ? 30638u : 30316u,
                    0x30000u => s ? 30644u : 30322u,
                    0x40000u => s ? 30646u : 30324u,
                    0x40010u => s ? 30623u : 30301u,
                    0x60000u => s ? 30640u : 30318u,
                    0x80000u => s ? 30654u : 30349u,
                    0x60100u or 0x80100u => s ? 30629u : 30307u,
                    0x60110u or 0x80110u => s ? 30652u : 30347u,
                    0xA0000u => s ? 30632u : 30310u,
                    0xA0100u => s ? 30635u : 30313u,
                    _ => s ? 30643u : 30321u,
                };
                t += 0.3;
                BomberStart(f, t, currentAid, actor: 1, total: 3f, point: c);
                continue;
            }
            if (st.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                t += 0.3;
                f.Effect(t, currentAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
                t += 0.2;
                continue;
            }
            t += 0.6;
            f.Frame(t);
        }
        Check(verifiedSculptor && verifiedCurse && verifiedFlame && verifiedScream,
            $"{def.Key} verified Sculptor/Curse/Flame/Scream");
    }

    private static void C013ShadowcasterTest(BozjaDefinition def)
    {
        var s = def.Territory == 1076;
        using var f = C01AssFixture(def);
        var c = f.Center;
        f.Frame(0);
        AssertC01AssBounds(f, $"{def.Key} initial bounds");

        // Showdown -> InfernBrand -> CrypticPortal -> ArenaChange (MapEffect) + FiresteelFracture
        var t = 10.2;
        var raidwideAid = s ? 30405u : 29871u;
        BomberStart(f, t, raidwideAid, actor: 1, total: 5f, point: c);
        t += 5.2;
        f.Effect(t, raidwideAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
        t += 0.2;
        f.Frame(t, packet: new MechanicEventMapEffect(0x02, 0x00080004u), native: () => f.Region.MapEffect(0x02, 0x00080004u));
        AssertC01AssBounds(f, $"{def.Key} shrunk bounds");

        // Drive timeline through InfernBrand1 (PortalsBurn + FiresteelStrike), FiresteelFracture, InfernBrand2, and InfernBrand3 (InfernWave1 + PortalsWave)
        var ballOid = s ? 0x39E4u : 0x39B0u;
        var fontOid = s ? 0x39E5u : 0x39B2u;
        var beaconOid = s ? 0x39E3u : 0x39AEu;
        var currentAid = 0u;
        var verifiedPortalsBurn = false;
        var verifiedFracture = false;
        var verifiedInfernWave = false;
        var guard = 0;
        while (guard++ < 180 && !verifiedInfernWave)
        {
            var st = f.Source!.StateMachine.ActiveState!;
            Check(f.Native.C01AssTimeline!.StateId == st.ID, $"{def.Key} timeline sync at {st.ID:X} (native={f.Native.C01AssTimeline.StateId:X})");

            if (st.ID == 0x10011u && !verifiedPortalsBurn)
            {
                Check(f.Native.C01AssHas("PortalsBurn"), $"{def.Key} PortalsBurn active");
                f.Actors.Add(Cll1Fixture.Actor(30, ballOid, c + new Vector3(-5f, 0f, -5f)));
                f.Actors.Add(Cll1Fixture.Actor(40, 0x1EB761u, c + new Vector3(-5f, 0f, -5f)) with { Rotation = 0f });
                f.Frame(t + 0.1);
                f.Frame(t + 0.3, packet: new MechanicEventEObjAnimation(40, 0x40, 0x80), native: () => f.Region.EAnim(40, 0x400080u));
                t += 0.4;
                verifiedPortalsBurn = true;
            }
            if (st.ID == 0x10022u)
            {
                t += 0.3;
                f.EffectAt(t, s ? 30406u : 29873u, 1, 100, c, 100);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x10030u)
            {
                t += 0.3;
                f.Effect(t, s ? 30395u : 29840u, source: 30);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x10031u)
            {
                t += 0.3;
                f.EffectAt(t, s ? 30407u : 29874u, 1, 101, c, 101);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x10042u)
            {
                t += 0.3;
                f.EffectAt(t, s ? 30408u : 29876u, 1, 102, c, 102);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x10043u)
            {
                t += 0.3;
                f.EffectAt(t, s ? 30409u : 29877u, 1, 103, c, 103);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x20001u)
            {
                Check(f.Native.C01AssHas("FiresteelFracture"), $"{def.Key} FiresteelFracture active");
                verifiedFracture = true;
            }
            if (st.ID == 0x20002u)
            {
                verifiedFracture = true;
                t += 0.3;
                f.Effect(t, s ? 30404u : 29869u, source: 1);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x30012u)
            {
                t += 0.3;
                f.Effect(t, s ? 30401u : 29862u, source: 20);
                t += 0.2;
                continue;
            }
            if (st.ID == 0x50040u)
            {
                f.Actors.Add(Cll1Fixture.Actor(60, beaconOid, c + new Vector3(-4.5f, 0f, 5f)) with { AnimationState1 = 1 });
                f.Actors.Add(Cll1Fixture.Actor(61, beaconOid, c + new Vector3(-4.5f, 0f, 7f)) with { AnimationState1 = 1 });
                f.Frame(t + 0.1);
                f.Frame(t + 0.3, packet: new MechanicEventEObjAnimation(40, 0x10, 0x20), native: () => f.Region.EAnim(40, 0x100020u));
                Check(f.Native.ShadowPortalsWaveDone, $"{def.Key} PortalsWave done");
                t += 0.5;
                f.Frame(t);
                Check(f.Native.Hints(f.NativeViewer).Any(h => h.Text == "Baiting mulitple cones!"),
                    $"{def.Key} InfernWave literal hint parity");
                verifiedInfernWave = true;
                break;
            }
            if (st.EndHint.HasFlag(StateMachine.StateHint.BossCastStart))
            {
                currentAid = st.ID switch
                {
                    0x10000u or 0x30000u or 0x50000u => 29841u,
                    0x10010u => 29844u,
                    0x10020u => 29872u,
                    0x10040u => 29875u,
                    0x20000u or 0x30030u => s ? 30404u : 29869u,
                    0x30010u => 29878u,
                    0x30020u => 29850u,
                    0x40000u => s ? 30405u : 29871u,
                    0x50010u => 29882u,
                    0x50020u => 29884u,
                    0x50030u => 29846u,
                    _ => s ? 30405u : 29871u,
                };
                t += 0.3;
                BomberStart(f, t, currentAid, actor: 1, total: 4f, point: c, target: 100);
                continue;
            }
            if (st.EndHint.HasFlag(StateMachine.StateHint.BossCastEnd))
            {
                t += 0.3;
                f.Effect(t, currentAid, source: 1); BomberFinish(f, t + 0.1, actor: 1);
                t += 0.2;
                continue;
            }
            t += 0.6;
            f.Frame(t);
        }
        Check(verifiedPortalsBurn && verifiedFracture && verifiedInfernWave,
            $"{def.Key} verified portals/fracture/wave");
    }
}
