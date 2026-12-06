using System.Numerics;
using BossMod;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunDtAllianceJeunoP1(Action<string, Action> run)
    {
        run("Prishe source standard parameters ArenaChanges Thorns BanishStorm Explosion KnuckleSandwich", PrisheStandardArenasStormExplosionKnuckle);
        run("Prishe source AsuranFists AuroralUppercut Hint and NullifyingDropkick", PrisheAsuranUppercutAndDropkick);
        run("Fafnir source standard parameters ArenaChange DragonBreath Touchdown and fire rotation", FafnirStandardArenaBreathTouchdown);
        run("Fafnir source BalefulBreath SharpSpike HurricaneWing Whirlwinds and Darter", FafnirBalefulSpikeHurricaneWhirlsDarter);
    }

    private static CastrumFixture PrisheFixture(bool combat = true)
        => new(combat, alliance: PrisheCatalog.Definition) { ContentFinderOverride = 1015 };

    private static CastrumFixture FafnirFixture(bool combat = true)
        => new(combat, alliance: FafnirCatalog.Definition) { ContentFinderOverride = 1015 };

    private static void PrisheStandardArenasStormExplosionKnuckle()
    {
        foreach (var rule in PrisheCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Raidwide or BozjaRuleKind.Spread && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = PrisheFixture(!cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(3, 0, -4), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-4, 0, 5), Rotation = 1.1f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = PrisheFixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center));
        f2.Change(100, a => a with { Position = new(818f, 0, 418f) });
        f2.Frame(0);

        void CompareArena(string label)
        {
            Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, $"{label} center");
            for (var x = 763f; x <= 837f; x += 2.9f)
                for (var z = 363f; z <= 437f; z += 3.1f)
                {
                    var src = f2.Source.Arena.InBounds(new(x, z));
                    var nat = f2.Native.Arena.Contains(new(x, 0, z), 0);
                    Check(src == nat, $"{label} bounds {x:R},{z:R} (src={src}, nat={nat})");
                }
        }

        CompareArena("Prishe default");
        f2.Frame(1, packet: new MechanicEventMapEffect(0x01, 0x00020001u), native: () => f2.Region.MapEffect(0x01, 0x00020001u));
        AssertZonesParity(f2, "Prishe ThornsHint 00020001", _ => true, 765, 835, 365, 435);
        f2.Frame(2, packet: new MechanicEventMapEffect(0x01, 0x00200010u), native: () => f2.Region.MapEffect(0x01, 0x00200010u));
        CompareArena("Prishe ENVC00020001");
        f2.Frame(3, packet: new MechanicEventMapEffect(0x01, 0x00080004u), native: () => f2.Region.MapEffect(0x01, 0x00080004u));
        CompareArena("Prishe restored 1");
        f2.Frame(4, packet: new MechanicEventMapEffect(0x01, 0x02000100u), native: () => f2.Region.MapEffect(0x01, 0x02000100u));
        AssertZonesParity(f2, "Prishe ThornsHint 02000100", _ => true, 765, 835, 365, 435);
        f2.Frame(5, packet: new MechanicEventMapEffect(0x01, 0x08000400u), native: () => f2.Region.MapEffect(0x01, 0x08000400u));
        CompareArena("Prishe ENVC02000100");
        f2.Frame(6, packet: new MechanicEventMapEffect(0x01, 0x00800004u), native: () => f2.Region.MapEffect(0x01, 0x00800004u));
        CompareArena("Prishe restored 2");

        // BanishStorm 3 configs (including advancing via 40947)
        f2.Frame(7, packet: new MechanicEventMapEffect(0x0A, 0x00020001u), native: () => f2.Region.MapEffect(0x0A, 0x00020001u));
        f2.Change(21, a => a with { Position = new(815f, 0f, 415f) });
        f2.Effect(16.1, 40947, source: 21);
        f2.Frame(16.2);

        // Explosion 1s danger cutoff
        BomberStart(f2, 17, 40955, actor: 20, total: 4f, point: new(805f, 0, 400f));
        BomberStart(f2, 17.1, 40955, actor: 21, total: 6f, point: new(795f, 0, 400f));
        Check(f2.Native.Visible(f2.NativeViewer).Count(a => a.Cast.Rule.Component == "Explosion" && a.Danger) == 1
            && f2.Native.Visible(f2.NativeViewer).Count(a => a.Cast.Rule.Component == "Explosion" && !a.Risky) == 1,
            "Prishe Explosion 1s danger/risky split");
        BomberFinish(f2, 21, actor: 20);
        BomberFinish(f2, 23.1, actor: 21);

        // KnuckleSandwich Circle + Donut delayed Risky and extra inverted circle
        BomberStart(f2, 24, 40939, actor: 20, total: 5f, point: f2.Center);
        BomberStart(f2, 24.1, 40942, actor: 21, total: 7f, point: f2.Center);
        AssertZonesParity(f2, "KnuckleSandwich early inverted only", _ => true, 765, 835, 365, 435);
        f2.Frame(27.5); // now past 29 - 9*0.25 = 26.75 -> circle becomes Risky too!
        AssertZonesParity(f2, "KnuckleSandwich risky + inverted", _ => true, 765, 835, 365, 435);
        BomberFinish(f2, 29.1, actor: 20);
        BomberFinish(f2, 31.1, actor: 21);
    }

    private static void PrisheAsuranUppercutAndDropkick()
    {
        using var f = PrisheFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(30, 0x1EBCC9, new(795f, 0, 405f)));
        f.Change(100, a => a with { ClassJob = 19, Position = new(801f, 0, 401f) });
        f.Change(101, a => a with { ClassJob = 21, Position = new(798f, 0, 398f) });
        f.Frame(0);

        // Switch to ENVC00020001 for AuroralUppercut tests
        f.Frame(1, packet: new MechanicEventMapEffect(0x01, 0x00200010u), native: () => f.Region.MapEffect(0x01, 0x00200010u));

        // AsuranFists tower + EAnim reposition + 40960 clear
        BomberStart(f, 2, 40956, actor: 1, total: 6.5f, point: f.Center);
        f.Frame(2.5, packet: new MechanicEventEObjAnimation(30, 0x0010, 0x0020), native: () => f.Region.EAnim(30, 0x00100020u));
        AssertZonesParity(f, "Prishe AsuranFists tower", _ => true, 765, 835, 365, 435);
        f.Effect(8.6, 40960, source: 21); f.Frame(8.7);
        Check(f.Native.PrisheTowerInfo() == null, "Prishe AsuranFists clears on 40960");

        // AuroralUppercut 12/25/38 + StatusLose(3517)
        BomberStart(f, 10, 40950, actor: 1, total: 11.4f, point: f.Center);
        SetActorStatus(f, 10.2, 100, 3517, duration: 15, gain: true);
        AssertZonesParity(f, "Prishe AuroralUppercut 12f", p => (p - f.Native.Center).LengthSquared() > 1f, 765, 835, 365, 435);
        SetActorStatus(f, 11, 100, 3517, gain: false);
        BomberFinish(f, 11.2, actor: 1);

        f.Frame(12, packet: new MechanicEventMapEffect(0x01, 0x08000400u), native: () => f.Region.MapEffect(0x01, 0x08000400u));
        BomberStart(f, 13, 40951, actor: 1, total: 11.4f, point: f.Center);
        SetActorStatus(f, 13.2, 100, 3517, duration: 15, gain: true);
        AssertZonesParity(f, "Prishe AuroralUppercut 25f", p => (p - f.Native.Center).LengthSquared() > 1f, 765, 835, 365, 435);
        SetActorStatus(f, 14, 100, 3517, gain: false);
        BomberFinish(f, 14.2, actor: 1);

        // NullifyingDropkick: tank viewer stacking with tank 101 + non-tank avoiding
        BomberStart(f, 15, 40957, actor: 21, total: 6.5f, point: f.Center, target: 101);
        AssertZonesParity(f, "Prishe Dropkick tank stack", _ => true, 765, 835, 365, 435);
        f.Change(100, a => a with { ClassJob = 25 }); f.Frame(15.2); // BLM non-tank
        AssertZonesParity(f, "Prishe Dropkick non-tank avoid", _ => true, 765, 835, 365, 435);
        BomberFinish(f, 16, actor: 21);
    }

    private static void FafnirStandardArenaBreathTouchdown()
    {
        foreach (var rule in FafnirCatalog.Definition.Rules.Where(r =>
            r.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Raidwide or BozjaRuleKind.Tankbuster or BozjaRuleKind.Spread && r.Actions.Length != 0))
            foreach (var action in rule.Actions)
                foreach (var cold in new[] { false, true })
                {
                    using var f = FafnirFixture(!cold);
                    BomberStart(f, 0, action, point: f.Center + new Vector3(4, 0, -3), target: 100);
                    if (cold) { f.Change(1, a => a with { InCombat = true }); f.Frame(1); }
                    f.Change(20, a => a with { Position = f.Center + new Vector3(-3, 0, 5), Rotation = 1.2f }); f.Frame(2);
                    f.Effect(3, action); f.Frame(20); BomberFinish(f, 21);
                }

        using var f2 = FafnirFixture();
        f2.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f2.Center));
        f2.Actors.Add(Cll1Fixture.Actor(30, 0x1EBCCB, f2.Center) with { Rotation = 0.5f });
        f2.Frame(0);

        void CompareArena(string label)
        {
            Check(f2.Source!.Arena.Center.ToVec3() == f2.Native.Center, $"{label} center");
            for (var x = -536f; x <= -464f; x += 2.9f)
                for (var z = 564f; z <= 636f; z += 3.1f)
                {
                    var src = f2.Source.Arena.InBounds(new(x, z));
                    var nat = f2.Native.Arena.Contains(new(x, 0, z), 0);
                    Check(src == nat, $"{label} bounds {x:R},{z:R} (src={src}, nat={nat})");
                }
        }

        // Start arena -> DarkMatterBlast donut -> Default arena
        BomberStart(f2, 1, 40854, actor: 1, total: 5f, point: f2.Center);
        f2.Frame(2, packet: new MechanicEventMapEffect(0x22, 0x00020001u), native: () => f2.Region.MapEffect(0x22, 0x00020001u));
        BomberFinish(f2, 2.2, actor: 1);
        CompareArena("Fafnir DefaultArena");

        // DragonBreath EAnim 00010002 -> FireArena + Touchdown suppression during DragonBreath
        f2.Frame(3, packet: new MechanicEventEObjAnimation(30, 0x0001, 0x0002), native: () => f2.Region.EAnim(30, 0x00010002u));
        CompareArena("Fafnir FireArena");
        BomberStart(f2, 3.2, 40814, actor: 1, total: 8f, point: f2.Center);
        BomberStart(f2, 3.3, 41116, actor: 21, total: 9.2f, point: f2.Center);
        Check(!f2.Native.Visible(f2.NativeViewer).Any(a => a.Cast.Rule.Component == "Touchdown"),
            "Touchdown hidden while DragonBreath active in FireArena");

        // EAnim 00040008 -> DragonBreath clears, Touchdown reappears, spinning arena expands at 30deg/s
        f2.Frame(5, packet: new MechanicEventEObjAnimation(30, 0x0004, 0x0008), native: () => f2.Region.EAnim(30, 0x00040008u));
        Check(f2.Native.Visible(f2.NativeViewer).Any(a => a.Cast.Rule.Component == "Touchdown"),
            "Touchdown reappears after DragonBreath cleared");
        CompareArena("Fafnir spinning t=0");
        f2.Frame(8);
        CompareArena("Fafnir spinning t=3");
        f2.Frame(17.1);
        CompareArena("Fafnir spinning t=12.1 restored");
        BomberFinish(f2, 18, actor: 1);
        BomberFinish(f2, 18.1, actor: 21);
    }

    private static void FafnirBalefulSpikeHurricaneWhirlsDarter()
    {
        using var f = FafnirFixture();
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233C, f.Center));
        f.Actors.Add(Cll1Fixture.Actor(40, 0x41E7, f.Center + new Vector3(12, 0, 0)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x41E8, f.Center + new Vector3(-10, 0, 0)) with { Rotation = 1f });
        f.Actors.Add(Cll1Fixture.Actor(50, 0x41E9, f.Center + new Vector3(5, 0, 5)));
        f.Change(100, a => a with { Position = f.Center + new Vector3(0, 0, 10) });
        f.Change(101, a => a with { Position = f.Center + new Vector3(0, 0, -10) });
        f.Frame(0);
        f.Frame(0.5, packet: new MechanicEventMapEffect(0x22, 0x00020001u), native: () => f.Region.MapEffect(0x22, 0x00020001u));

        // Darter draw + priority 1
        Check(f.Native.FafnirTargetPriority(f.Actors.Single(a => a.Oid == 0x41E9u)) == 1 && f.Native.FafnirDrawEnemies().Any(a => a.Actor.Oid == 0x41E9u),
            "Fafnir Darter priority and enemy draw");

        // BalefulBreath LineStack non-target (Icon 568 -> 3x 40853 clear) + target view
        f.Frame(1, packet: new MechanicEventIcon(568, 101, 1), native: () => f.Region.Icon(1, 568, 101));
        AssertZonesParity(f, "Fafnir BalefulBreath non-target", _ => true, -532, -468, 568, 632);
        f.Effect(1.5, 40853, source: 1);
        f.Effect(1.6, 40853, source: 1);
        f.Effect(1.7, 40853, source: 1);
        Check(f.Native.NavigationForHost(f.NativeViewer).All(z => z.Component != "BalefulBreath"), "BalefulBreath clears on 3rd 40853");

        // SharpSpike (Icon 342 -> Effect 40856)
        f.Frame(2, packet: new MechanicEventIcon(342, 101, 101), native: () => f.Region.Icon(101, 342, 101));
        AssertZonesParity(f, "Fafnir SharpSpike non-target", _ => true, -532, -468, 568, 632);
        f.Effect(2.5, 40856, source: 21);

        // HurricaneWingRW + HurricaneWingAOE (4 overlapping sorted)
        BomberStart(f, 3, 40817, actor: 1, total: 3f);
        Check(f.Native.GlobalHints().Contains("Raidwide x9"), "HurricaneWingRW global hint");
        f.Effect(3.5, 40818, source: 21);
        Check(!f.Native.GlobalHints().Contains("Raidwide x9"), "HurricaneWingRW clears on 40818 Effect");
        BomberFinish(f, 3.6, actor: 1);

        BomberStart(f, 4, 40829, actor: 20, total: 5f, point: f.Center);
        BomberStart(f, 4.1, 40830, actor: 21, total: 7f, point: f.Center);
        BomberFinish(f, 9.1, actor: 20);
        BomberFinish(f, 11.2, actor: 21);

        static void AssertWhirlwindsParity(CastrumFixture fixture, string label)
        {
            var sourceAi = new AIHints();
            foreach (var c in fixture.Source!.Components)
                c.AddAIHints(0, fixture.Viewer, default, sourceAi);
            var nav = fixture.Native.NavigationForHost(fixture.NativeViewer);
            var nativeForbidden = nav.Where(z => !z.Obstacle).SelectMany(z => z.Convert(fixture.Native.Center, fixture.Native.SampleRadius)).ToArray();
            var nativeObstacles = nav.Where(z => z.Obstacle).SelectMany(z => z.Convert(fixture.Native.Center, fixture.Native.SampleRadius)).ToArray();
            Check(sourceAi.ForbiddenZones.Count == nav.Count(z => !z.Obstacle), $"{label} forbidden count");
            Check(sourceAi.TemporaryObstacles.Count == nav.Count(z => z.Obstacle), $"{label} obstacle count");
            for (var x = -532f; x <= -468f; x += 2.3f)
                for (var z = 568f; z <= 632f; z += 2.7f)
                {
                    var p = new Vector3(x, 0f, z);
                    var srcForbidden = sourceAi.ForbiddenZones.Any(fz => fz.shapeDistance.Contains(new(x, z)));
                    var natForbidden = nativeForbidden.Any(nz => nz.Contains(p));
                    Check(srcForbidden == natForbidden, $"{label} forbidden parity {x:R},{z:R} (src={srcForbidden}, nat={natForbidden})");
                    var srcObstacle = sourceAi.TemporaryObstacles.Any(ob => ob.Contains(new(x, z)));
                    var natObstacle = nativeObstacles.Any(nz => nz.Contains(p));
                    Check(srcObstacle == natObstacle, $"{label} obstacle parity {x:R},{z:R} (src={srcObstacle}, nat={natObstacle})");
                }
        }

        // Whirlwinds: static then moving ArcCapsule + Capsule, then Timeline exit
        BomberStart(f, 12, 39873, actor: 40, total: 4.5f, point: f.Center + new Vector3(12, 0, 0));
        BomberStart(f, 12.1, 39874, actor: 41, total: 4.5f, point: f.Center + new Vector3(-10, 0, 0));
        AssertWhirlwindsParity(f, "Fafnir Whirlwinds static");

        f.Change(40, a => a with { Position = f.Center + new Vector3(12, 0, 1.5f), Rotation = 0f });
        f.Change(41, a => a with { Position = f.Center + new Vector3(-10, 0, 1.5f), Rotation = 1f });
        f.Frame(13);
        AssertWhirlwindsParity(f, "Fafnir Whirlwinds moving ArcCapsule+Capsule");

        f.Frame(14, packet: new MechanicEventPlayActionTimeline(40, 0x1E39), native: () => f.Region.PlayActionTimeline(40, 0x1E39));
        f.Frame(14.1, packet: new MechanicEventPlayActionTimeline(41, 0x1E3C), native: () => f.Region.PlayActionTimeline(41, 0x1E3C));
        BomberFinish(f, 16.5, actor: 40);
        BomberFinish(f, 16.6, actor: 41);
    }
}
