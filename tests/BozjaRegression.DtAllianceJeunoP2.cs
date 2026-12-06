using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtAllianceJeunoP2(Action<string, Action> run)
    {
        run("ArkAngels source standard parameters ArenaChange Cloudsplitter and Triad AOEs", ArkAngelsStandardArenaCloudTriad);
        run("ArkAngels source DecisiveBattle Utsusemi HavokSpiral SpiralFinish Dragonfall Guillotine Dominion Rampage Arrogance", ArkAngelsMechanicsAndCompletion);
        run("ShadowLord source Teleport fork UmbraSmash Implosion GigaSlash DoomArc and DarkNova", ShadowLordTeleportUmbraImplosionGiga);
        run("ShadowLord source CthonicFury Burnings DarkNebula DamningStrikes Echoes Binding Unbridled", ShadowLordComplexNebulaTowersEchoesBindingUnbridled);
    }

    private static CastrumFixture ArkAngelsFixture(bool combat = true)
        => new(combat, alliance: ArkAngelsCatalog.Definition) { ContentFinderOverride = 1015 };

    private static CastrumFixture ShadowLordFixture(bool combat = true)
        => new(combat, alliance: ShadowLordCatalog.Definition) { ContentFinderOverride = 1015 };

    private static void ArkAngelsStandardArenaCloudTriad()
    {
        foreach (var rule in ArkAngelsCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.CastGaze or BozjaRuleKind.Interrupt or BozjaRuleKind.Raidwide && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = ArkAngelsFixture(!cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-4, 0, 5), Rotation = 1.1f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = ArkAngelsFixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x4682u, f2.Center + new Vector3(5, 0, 0)));
        f2.Actors.Add(Cll1Fixture.Actor(22, 0x4683u, f2.Center + new Vector3(-5, 0, 0)));
        f2.Frame(0);

        void CompareArena(string label)
        {
            Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, $"{label} center");
            for (var x = 828f; x <= 902f; x += 2.9f)
                for (var z = -857f; z <= -783f; z += 3.1f)
                {
                    var src = f2.Source.Arena.InBounds(new(x, z));
                    var nat = f2.Native.Arena.Contains(new(x, 0, z), 0);
                    Check(src == nat, $"{label} bounds {x:R},{z:R} (src={src}, nat={nat})");
                }
        }

        CompareArena("ArkAngels StartArena");

        // ArenaChange 41078 + ENVC (0x00, 0x00020001)
        BomberStart(f2, 1, 41078, actor: 1, total: 5f, point: f2.Center);
        AssertZonesParity(f2, "ArkAngels ArenaChange donut", _ => true, 829, 901, -856, -784);
        f2.Frame(2, packet: new MechanicEventMapEffect(0x00, 0x00020001u), native: () => f2.Region.MapEffect(0x00, 0x00020001u));
        BomberFinish(f2, 2.2, actor: 1);
        CompareArena("ArkAngels DefaultArena");

        // Cloudsplitter BaitAwayCast on non-target 101 then target 100
        BomberStart(f2, 3, 41079, actor: 21, total: 5f, target: 101);
        AssertZonesParity(f2, "ArkAngels Cloudsplitter non-target", _ => true, 838, 892, -847, -793);
        Check(f2.Native.DamageForHost(f2.NativeViewer).Any(d => d.Type == "Tankbuster" && (d.Mask & (1UL << 1)) != 0),
            "ArkAngels Cloudsplitter Tankbuster predicted damage");
        f2.Effect(5, 41079, source: 21);
        BomberFinish(f2, 5.1, actor: 21);

        BomberStart(f2, 6, 41079, actor: 21, total: 5f, target: 100);
        AssertZonesParity(f2, "ArkAngels Cloudsplitter self-target avoid buddies", _ => true, 838, 892, -847, -793);
        f2.Effect(8, 41079, source: 21);
        BomberFinish(f2, 8.1, actor: 21);

        // Triad overlap: ConcertedDissolution (41084) + LightsChain (41085) + CrossReaver (41092)
        BomberStart(f2, 10, 41084, actor: 20, total: 4f, point: f2.Center);
        BomberStart(f2, 10.2, 41085, actor: 21, total: 6f, point: f2.Center);
        BomberStart(f2, 10.4, 41092, actor: 22, total: 8f, point: f2.Center);
        AssertZonesParity(f2, "ArkAngels Triad Concerted risky only", _ => true, 838, 892, -847, -793);
        f2.Effect(14, 41084, source: 20);
        BomberFinish(f2, 14.1, actor: 20);
        AssertZonesParity(f2, "ArkAngels Triad LightsChain risky only", _ => true, 838, 892, -847, -793);
        f2.Effect(16, 41085, source: 21);
        BomberFinish(f2, 16.1, actor: 21);
        AssertZonesParity(f2, "ArkAngels Triad CrossReaver risky", _ => true, 838, 892, -847, -793);
        f2.Effect(18, 41092, source: 22);
        BomberFinish(f2, 18.1, actor: 22);
    }

    private static void ArkAngelsMechanicsAndCompletion()
    {
        using var f = ArkAngelsFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x4681u, f.Center + new Vector3(4, 0, 0)));   // HM
        f.Actors.Add(Cll1Fixture.Actor(22, 0x4682u, f.Center + new Vector3(-4, 0, 0)));  // EV
        f.Actors.Add(Cll1Fixture.Actor(23, 0x4683u, f.Center + new Vector3(0, 0, 4)));   // MR
        f.Actors.Add(Cll1Fixture.Actor(24, 0x4684u, f.Center + new Vector3(0, 0, -4)));  // TT
        f.Actors.Add(Cll1Fixture.Actor(25, 0x4754u, f.Center + new Vector3(8, 0, 0)));   // Shield
        f.Actors.Add(Cll1Fixture.Actor(26, 0x4687u, f.Center + new Vector3(12, 0, 0)));  // Clone
        f.Actors.Add(Cll1Fixture.Actor(27, 0x1EBCC7u, new(860f, 0f, -815f)));            // Dominion orb
        f.Frame(0);
        f.Frame(0.5, packet: new MechanicEventMapEffect(0x00, 0x00020001u), native: () => f.Region.MapEffect(0x00, 0x00020001u));

        // DecisiveBattle + Shield priority & DrawEnemies
        Check(f.Native.ArkAngelsTargetPriority(f.Native.Actors[21], f.NativeViewer) == -2, "HM deprioritized while Shield alive");
        Check(f.Native.ArkAngelsDrawEnemies(f.NativeViewer).Any(a => a.Actor.Id == 25), "Shield drawn while alive");
        SetActorStatus(f, 1, 100, 4192, duration: 15, gain: true);
        Check(f.Native.ArkAngelsTargetPriority(f.Native.Actors[23], f.NativeViewer) == 0
            && f.Native.ArkAngelsTargetPriority(f.Native.Actors[21], f.NativeViewer) == -2,
            "Status 4192 assigns MR");
        SetActorStatus(f, 1.5, 100, 4193, gain: false);
        f.Change(25, a => a with { Dead = true });
        f.Frame(1.6);

        // Utsusemi tether 293 + untether
        f.Frame(2, packet: new MechanicEventTether(26, 293u, 100), native: () => f.Region.Tether(26, 293u, 100));
        AssertZonesParity(f, "ArkAngels Utsusemi active", _ => true, 838, 892, -847, -793);
        Check(f.Native.Hints(f.NativeViewer!).Any(h => h.Text == "Kite the add!"), "ArkAngels Utsusemi kite hint");
        f.Frame(2.5, packet: new MechanicEventTetherCancel(26), native: () => f.Region.Tether(26, 0u, 0));
        AssertZonesParity(f, "ArkAngels Utsusemi cleared", _ => true, 838, 892, -847, -793);

        // HavokSpiral 167 CCW + 3 rotated 41070 casts -> 8 ticks of 41070/41071 Effect
        static float WrapRad(float a) { a = MathF.IEEERemainder(a, 2f * MathF.PI); return a <= -MathF.PI ? a + 2f * MathF.PI : a; }
        static void EffectRot(CastrumFixture fx, double at, uint aid, ulong src, float rad)
        {
            var raw = (ushort)Math.Clamp((int)MathF.Round((WrapRad(rad) + MathF.PI) / (2f * MathF.PI) * 65535f), 0, 65535);
            fx.Frame(at, packet: new MechanicEventActionEffect(src, 1, aid, 0, 0, default, 0, 0, raw, []),
                native: () => fx.Region.Effect(src, aid, rotationInt: raw));
        }

        f.Frame(3, packet: new MechanicEventIcon(167u, 20, 20), native: () => f.Region.Icon(20, 167u, 20));
        var r20 = 0f;
        var r21 = 2f * MathF.PI / 3f;
        var r22 = 4f * MathF.PI / 3f;
        f.Change(20, a => a with { Position = f.Center, Rotation = r20, Cast = f.Spell(41070u, 3.1, 5.5f, f.Center) with { Rotation = r20 } });
        f.Change(21, a => a with { Position = f.Center, Rotation = r21, Cast = f.Spell(41070u, 3.1, 5.5f, f.Center) with { Rotation = r21 } });
        f.Change(22, a => a with { Position = f.Center, Rotation = r22, Cast = f.Spell(41070u, 3.1, 5.5f, f.Center) with { Rotation = r22 } });
        f.Frame(3.1);
        AssertZonesParity(f, "ArkAngels HavokSpiral initial", _ => true, 838, 892, -847, -793);
        EffectRot(f, 8.6, 41070u, 20, r20);
        EffectRot(f, 8.6, 41070u, 21, r21);
        EffectRot(f, 8.6, 41070u, 22, r22);
        AssertZonesParity(f, "ArkAngels HavokSpiral after 1st tick", _ => true, 838, 892, -847, -793);
        BomberFinish(f, 8.7, actor: 20);
        BomberFinish(f, 8.7, actor: 21);
        BomberFinish(f, 8.7, actor: 22);
        for (var tick = 0; tick < 7; ++tick)
        {
            var t = 9.8 + tick * 1.2;
            var angleOffset = -(tick + 1) * 30f * (MathF.PI / 180f);
            EffectRot(f, t, 41071u, 20, r20 + angleOffset);
            EffectRot(f, t, 41071u, 21, r21 + angleOffset);
            EffectRot(f, t, 41071u, 22, r22 + angleOffset);
        }
        Check(!f.Native.Visible(f.NativeViewer).Any(a => a.Cast.Rule.Component == "HavokSpiral"), "HavokSpiral cleared after 8 ticks");

        // SpiralFinish knockback + immunity
        f.Change(100, a => a with { Position = f.Center + new Vector3(0, 0, 5) });
        BomberStart(f, 20, 41069u, actor: 1, total: 5f, point: f.Center);
        AssertZonesParity(f, "ArkAngels SpiralFinish unimmune", p => (p - f.Native.Center).LengthSquared() > 1f, 838, 892, -847, -793);
        SetActorStatus(f, 21, 100, 160u, duration: 6, gain: true);
        AssertZonesParity(f, "ArkAngels SpiralFinish Surecast immune", _ => true, 838, 892, -847, -793);
        SetActorStatus(f, 22, 100, 160u, gain: false);
        f.Effect(25, 41069u, source: 1);
        BomberFinish(f, 25.1, actor: 1);

        // Dragonfall tether 249 on slot 1 & slot 2, then 41087 sets ForbiddenMask on slot 0 -> damage parity & avoid
        f.Frame(26, packet: new MechanicEventTether(101, 249u, 1), native: () => f.Region.Tether(101, 249u, 1));
        f.Frame(26.1, packet: new MechanicEventTether(102, 249u, 1), native: () => f.Region.Tether(102, 249u, 1));
        f.EffectAt(28, 41087u, source: 1, target: 101, point: f.Actors.Single(a => a.Id == 101).Position, 100u);
        f.Change(100, a => a with { Position = f.Actors.Single(x => x.Id == 102).Position + new Vector3(1, 0, 0) });
        f.Frame(28.5);
        AssertZonesParity(f, "ArkAngels Dragonfall forbidden viewer avoid", _ => true, 838, 892, -847, -793);
        Check(f.Native.Hints(f.NativeViewer!).Any(h => h.Text == "GTFO from forbidden stacks!"), "Dragonfall GTFO forbidden hint");
        Check(f.Native.DamageForHost(f.NativeViewer).Any(d => d.Type == "Share"), "Dragonfall Share predicted damage when mask != all");
        f.Change(100, a => a with { Position = f.Center + new Vector3(0, 0, 5) });
        f.EffectAt(30, 41087u, source: 1, target: 102, point: f.Actors.Single(a => a.Id == 102).Position, 102u);

        // Guillotine + Dominion orb + Rampage + ArroganceIncarnate
        BomberStart(f, 32, 41063u, actor: 21, total: 5f, point: f.Center);
        AssertZonesParity(f, "ArkAngels Guillotine", _ => true, 838, 892, -847, -793);
        f.Effect(37, 41065u, source: 21);
        BomberFinish(f, 37.1, actor: 21);

        f.Frame(38, packet: new MechanicEventEObjAnimation(27, 0x0001, 0x0002), native: () => f.Region.EAnim(27, 0x00010002u));
        AssertZonesParity(f, "ArkAngels DominionSlash orb", _ => true, 838, 892, -847, -793);
        f.Effect(44, 41094u, source: 27);

        BomberStart(f, 45, 41073u, actor: 22, total: 5f, point: new(865f, 0f, -810f));
        BomberStart(f, 45.2, 41074u, actor: 23, total: 6f, point: new(865f, 0f, -830f));
        AssertZonesParity(f, "ArkAngels Rampage", _ => true, 838, 892, -847, -793);
        f.Effect(50, 41075u, source: 22);
        f.Effect(51, 41077u, source: 23);
        BomberFinish(f, 51.2, actor: 22);
        BomberFinish(f, 51.3, actor: 23);

        f.Frame(52, packet: new MechanicEventIcon(305u, 100, 100), native: () => f.Region.Icon(100, 305u, 100));
        BomberStart(f, 52.1, 41095u, actor: 1, total: 5f, point: f.Center);
        for (var i = 0; i < 5; ++i)
            f.Effect(57 + i * 0.5, 41096u, source: 1);
        BomberFinish(f, 59.5, actor: 1);

        // Completion only when all 5 boss OIDs are dead
        f.Change(1, a => a with { Dead = true });
        f.Frame(60);
        Check(!f.Native.Completed, "ArkAngels not completed while HM..TT alive");
        foreach (var id in new ulong[] { 21, 22, 23, 24 })
            f.Change(id, a => a with { Dead = true });
        f.Frame(61);
        Check(f.Native.Completed, "ArkAngels completed after all 5 bosses dead");
    }

    private static void ShadowLordTeleportUmbraImplosionGiga()
    {
        using var f = ShadowLordFixture(combat: false);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x4658u, f.Center + new Vector3(0, 0, -5)));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x4659u, f.Center + new Vector3(12, 0, 12)));
        f.Frame(0);

        // Cold pre-pull Teleport fork active before combat, then 40810 Effect clears fork
        BomberStart(f, 0.5, 40810u, actor: 21, total: 3f, point: f.Center + new Vector3(5, 0, 5));
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.6);
        Check(f.Native.ActiveRules.Any(r => r.Component == "Teleport"), "ShadowLord Teleport active on pre-fork pull");
        AssertZonesParity(f, "ShadowLord Teleport", _ => true, 118, 182, 768, 832);
        f.Effect(1.0, 40810u, source: 21);
        BomberFinish(f, 1.1, actor: 21);
        Check(!f.Native.ActiveRules.Any(r => r.Component == "Teleport"), "ShadowLord Teleport exited after 40810 effect");

        // DoomArc (GlobalHint) & DarkNova (Spread)
        BomberStart(f, 2, 40806u, actor: 1, total: 4f, point: f.Center);
        Check(f.Native.GlobalHints().Contains("Raidwide"), "ShadowLord DoomArc global hint");
        f.Effect(2.5, 40806u, source: 1);
        BomberFinish(f, 2.6, actor: 1);

        BomberStart(f, 3, 41335u, actor: 1, total: 4f, point: f.Center);
        AssertZonesParity(f, "ShadowLord DarkNova spread", _ => true, 118, 182, 768, 832);
        BomberFinish(f, 3.5, actor: 1);

        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, f.Center));

        // Implosion shown alone, then suppressed by GigaSlash (40766 -> 2 cleaves + middle safe circle)
        BomberStart(f, 4, 40774u, actor: 21, total: 5f, point: f.Center);
        BomberStart(f, 4.1, 40776u, actor: 22, total: 5f, point: f.Center);
        Check(f.Native.NavigationForHost(f.NativeViewer).Count(z => z.Component == "Implosion") == 2, "ShadowLord Implosion nav visible");
        BomberFinish(f, 9.1, actor: 21);
        BomberFinish(f, 9.2, actor: 22);

        BomberStart(f, 10, 40766u, actor: 1, total: 5f, point: f.Center);
        BomberStart(f, 10.2, 40774u, actor: 22, total: 10f, point: f.Center);
        AssertZonesParity(f, "ShadowLord GigaSlash + middle inverted circle + Implosion hidden",
            p => f.Native.Arena.Contains(p, 0) && (p - f.Center).LengthSquared() > 1f, 118, 182, 768, 832);
        BomberFinish(f, 15.1, actor: 1);
        BomberStart(f, 15.3, 40768u, actor: 23, total: 0.5f, point: f.Center);
        BomberFinish(f, 15.8, actor: 23);
        BomberStart(f, 16.0, 40769u, actor: 23, total: 0.5f, point: f.Center);
        BomberFinish(f, 16.5, actor: 23);
        Check(f.Native.NavigationForHost(f.NativeViewer).Count(z => z.Component == "Implosion") == 1, "ShadowLord Implosion resumes after GigaSlash finishes");
        BomberFinish(f, 20.2, actor: 22);

        // UmbraSmash exaflare lines + 40801 UmbraWave (OnCastFinished advances lines)
        f.Change(21, a => a with { Position = new(130f, 0f, 800f), Rotation = MathF.PI * 0.5f,
            Cast = f.Spell(40797u, 21, 4f, new(130f, 0f, 800f)) with { Rotation = MathF.PI * 0.5f } });
        f.Frame(21);
        Check(f.Native.NavigationForHost(f.NativeViewer).Any(z => z.Component == "UmbraSmash"), "UmbraSmash immediate nav");
        AssertZonesParity(f, "ShadowLord UmbraSmash initial", _ => true, 118, 182, 768, 832);
        BomberFinish(f, 25.1, actor: 21);
        for (var adv = 1; adv <= 5; ++adv)
        {
            var t = 25.2 + adv * 1.1;
            var posL = new Vector3(160f, 0f, 800f - 5f * adv);
            var posR = new Vector3(160f, 0f, 800f + 5f * adv);
            f.Change(23, a => a with { Position = posL, Cast = f.Spell(40801u, t, 1f, posL) });
            f.Change(24, a => a with { Position = posR, Cast = f.Spell(40801u, t, 1f, posR) });
            f.Frame(t);
            BomberFinish(f, t + 0.5, actor: 23);
            BomberFinish(f, t + 0.5, actor: 24);
            AssertZonesParity(f, $"ShadowLord UmbraSmash adv {adv}", _ => true, 118, 182, 768, 832);
        }
        Check(!f.Native.NavigationForHost(f.NativeViewer).Any(z => z.Component == "UmbraSmash"), "UmbraSmash cleared after 6 lines");
    }

    private static void ShadowLordComplexNebulaTowersEchoesBindingUnbridled()
    {
        using var f = ShadowLordFixture();
        // Expand to 24 alliance party members so DamningStrikes 8-soaker math matches upstream.
        for (var i = 8; i < 24; ++i)
        {
            var id = (ulong)(100 + i);
            f.Actors.Add(Cll1Fixture.Actor(id, 0, f.Center + new Vector3(-20 + i, 0, -5)) with { Kind = 1, SubKind = 4 });
            f.Party.Add(new(i, "", id));
        }
        f.Actors.Add(Cll1Fixture.Actor(21, 0x4658u, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x4659u, new(166.251f, 0f, 800f)) with { Rotation = -45f * (MathF.PI / 180f) });
        f.Actors.Add(Cll1Fixture.Actor(23, 0x465Au, new(150f, 0f, 783.812f)) with { Rotation = -135f * (MathF.PI / 180f) });
        f.Actors.Add(Cll1Fixture.Actor(24, 0x465Bu, new(140f, 0f, 800f)));
        f.Frame(0);

        void CompareArena(string label)
        {
            Check(f.Source!.Arena.Center.ToVec3() == f.Native.Center, $"{label} center");
            for (var x = 118f; x <= 182f; x += 2.9f)
                for (var z = 768f; z <= 832f; z += 3.1f)
                {
                    var src = f.Source.Arena.InBounds(new(x, z));
                    var nat = f.Native.Arena.Contains(new(x, 0, z), 0);
                    Check(src == nat, $"{label} bounds {x:R},{z:R} (src={src}, nat={nat})");
                }
        }

        // CthonicFury 40778 complex arena + clipper polygon + DarkNebula 1-caster & 2-caster parity + 40779 restore
        BomberStart(f, 1, 40778u, actor: 1, total: 5f, point: f.Center);
        AssertZonesParity(f, "ShadowLord CthonicFury telegraph", _ => true, 118, 182, 768, 832);
        BomberFinish(f, 6, actor: 1);
        CompareArena("ShadowLord ComplexArena");

        // DarkNebula 1 caster -> JeunoInvertedRectIntersectionTemplate
        f.Change(100, a => a with { Position = new(166.251f, 0f, 800f) });
        BomberStart(f, 7, 41532u, actor: 22, total: 5f, point: new(166.251f, 0f, 800f));
        AssertZonesParity(f, "ShadowLord DarkNebula 1-caster intersection", _ => true, 125, 175, 775, 825);
        // DarkNebula 2 casters -> single JeunoInvertedRectTemplate
        BomberStart(f, 7.5, 40785u, actor: 23, total: 5f, point: new(150f, 0f, 783.812f));
        AssertZonesParity(f, "ShadowLord DarkNebula 2-caster single safe line", _ => true, 125, 175, 775, 825);
        BomberFinish(f, 12, actor: 22);
        BomberFinish(f, 12.5, actor: 23);

        // Burnings: 40780 (Circle), 40781 (Donut), 40782 (Rect), 40783 (Battlements polygon)
        BomberStart(f, 13, 40783u, actor: 21, total: 5f, point: f.Center);
        AssertZonesParity(f, "ShadowLord BurningBattlements polygon", _ => true, 125, 175, 775, 825);
        BomberFinish(f, 18, actor: 21);

        BomberStart(f, 19, 40781u, actor: 21, total: 5f, point: f.Center);
        BomberStart(f, 19.1, 40782u, actor: 24, total: 5f, point: f.Center);
        AssertZonesParity(f, "ShadowLord BurningMoat + BurningKeep", _ => true, 125, 175, 775, 825);
        BomberFinish(f, 24, actor: 21);
        BomberFinish(f, 24.2, actor: 24);

        // Restore DefaultArena via 40779
        BomberStart(f, 25, 40779u, actor: 1, total: 5f, point: f.Center);
        BomberFinish(f, 30, actor: 1);
        CompareArena("ShadowLord restored DefaultArena");

        // DamningStrikes: 3 towers -> 1st tower resolved with 40792 Effect setting ForbiddenMask on viewer 100
        var t0 = new Vector3(135f, 0f, 800f);
        var t1 = new Vector3(165f, 0f, 800f);
        BomberStart(f, 31, 40792u, actor: 21, total: 6f, point: t0);
        BomberStart(f, 31.1, 41110u, actor: 22, total: 8f, point: t1);
        AssertZonesParity(f, "ShadowLord DamningStrikes unsoaked", _ => true, 125, 175, 775, 825);
        f.EffectAt(33, 40792u, source: 21, target: 100, point: t0, 100u);
        BomberFinish(f, 33.1, actor: 21);
        AssertZonesParity(f, "ShadowLord DamningStrikes forbidden viewer avoids t1", _ => true, 125, 175, 775, 825);
        BomberFinish(f, 39.2, actor: 22);

        // BindingSigil: 2 waves (0s and +2s) -> 1s cutoff shows only wave 1
        BomberStart(f, 40, 41513u, actor: 21, total: 5f, point: new(140f, 0f, 800f));
        BomberStart(f, 42, 41513u, actor: 22, total: 5f, point: new(160f, 0f, 800f));
        AssertZonesParity(f, "ShadowLord BindingSigil 1s deadline", _ => true, 125, 175, 775, 825);
        BomberFinish(f, 45.1, actor: 21);
        BomberFinish(f, 47.1, actor: 22);
        BomberStart(f, 47.5, 41514u, actor: 21, total: 1f, point: new(140f, 0f, 800f));
        BomberStart(f, 47.6, 41514u, actor: 22, total: 1f, point: new(160f, 0f, 800f));
        BomberFinish(f, 48.5, actor: 21);
        BomberFinish(f, 48.6, actor: 22);

        // EchoesOfAgony (545 -> 5x 41900) & UnbridledRage (471 -> 40808)
        f.Frame(50, packet: new MechanicEventIcon(545u, 101, 101), native: () => f.Region.Icon(101, 545u, 101));
        for (var i = 0; i < 5; ++i)
            f.Effect(55 + i * 0.5, 41900u, source: 1);
        f.Frame(58, packet: new MechanicEventIcon(471u, 101, 101), native: () => f.Region.Icon(101, 471u, 101));
        AssertZonesParity(f, "ShadowLord UnbridledRage non-target rect", _ => true, 125, 175, 775, 825);
        f.Effect(63, 40808u, source: 1);
        AssertZonesParity(f, "ShadowLord UnbridledRage cleared", _ => true, 125, 175, 775, 825);
    }
}
