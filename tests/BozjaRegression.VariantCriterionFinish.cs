using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunVariantCriterionFinish(Action<string, Action> run)
    {
        run("VariantCriterionFinish V20ShishuChochin lanterns map illume multi-boss completion", V20ShishuChochinTest);
        run("VariantCriterionFinish V20ShishuChochin cold activation and multi-boss reset", V20ShishuChochinColdReset);
        run("VariantCriterionFinish C011DaryaTheSeaMaid echoes hydro march tidalspout spear shackles timeline", C011DaryaTest);
        run("VariantCriterionFinish C011DaryaTheSeaMaid cold activation and reset", () => C01AmtColdReset(C01AmtCatalog.Definitions[0]));
        run("VariantCriterionFinish C013PariOfPlenty flights wheel witchhunt curse chains doubling timeline", () => C013PariTest(uniqueRoles: true));
        run("VariantCriterionFinish C013PariOfPlenty ParisCurse fallback when roles not unique", () => C013PariTest(uniqueRoles: false));
        run("VariantCriterionFinish C013PariOfPlenty cold activation and reset", () => C01AmtColdReset(C01AmtCatalog.Definitions[1]));
    }

    private static CastrumFixture VariantCriterionFinishFixture(BozjaDefinition def, bool combat = true, bool uniqueRoles = true)
    {
        var f = new CastrumFixture(combat, alliance: def)
        {
            ContentFinderOverride = def.Key == "V20ShishuChochin" ? (ushort)945 : (ushort)1079,
        };
        f.Party.RemoveAll(p => p.Slot >= 4);
        f.Actors.RemoveAll(a => a.Kind == 1 && a.Id >= 104);
        f.Actors.Add(Cll1Fixture.Actor(21, 0x233Cu, f.Center + new Vector3(-3f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(22, 0x233Cu, f.Center + new Vector3(3f, 0f, 3f)));
        f.Actors.Add(Cll1Fixture.Actor(23, 0x233Cu, f.Center + new Vector3(0f, 0f, -3f)));
        uint[] jobs = uniqueRoles ? [19u, 24u, 20u, 25u] : [19u, 19u, 20u, 25u];
        for (var i = 0; i < 4; ++i)
        {
            var j = jobs[i];
            f.Change((ulong)(100 + i), a => a with { ClassJob = j, HitboxRadius = 0.5f, Position = f.Center + new Vector3((i - 1.5f) * 3f, 0f, 6f) });
        }
        if (def.Key == "V20ShishuChochin")
        {
            f.Change(1, a => a with { Position = new(700f, 0f, 35f), HitboxRadius = 2f });
            f.Actors.Add(Cll1Fixture.Actor(2, 0x3EFCu, new(690f, 0f, 52f)) with { InCombat = combat, HitboxRadius = 2f });
        }
        return f;
    }

    private static void AmtIcon(CastrumFixture f, double at, uint icon, ulong target, ulong source = 0)
        => f.Frame(at, packet: new MechanicEventIcon(icon, source == 0 ? target : source, target),
            native: () => f.Region.Icon(source == 0 ? target : source, icon, target));

    private static void AmtTether(CastrumFixture f, double at, ulong source, uint id, ulong target)
        => f.Frame(at, packet: new MechanicEventTether(source, id, target),
            native: () => f.Region.Tether(source, id, target));

    private static void AmtEAnim(CastrumFixture f, double at, ulong source, uint state)
        => f.Frame(at, packet: new MechanicEventEObjAnimation(source, (ushort)(state >> 16), (ushort)(state & 0xFFFF)),
            native: () => f.Region.EAnim(source, state));

    private static void AmtMap(CastrumFixture f, double at, byte index, uint state)
        => f.Frame(at, packet: new MechanicEventMapEffect(index, state),
            native: () => f.Region.MapEffect(index, state));

    private static void AmtStart(CastrumFixture f, double at, uint action, ulong actor = 20,
        float total = 5f, Vector3? point = null, float rot = 0f, ulong target = 100)
    {
        f.Change(actor, a => a with { Cast = f.Spell(action, at, total, point, target) with { Rotation = rot } });
        f.Frame(at);
    }

    private static void V20ShishuChochinColdReset()
    {
        using var f = VariantCriterionFinishFixture(V20ShishuChochinCatalog.Definition, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, "V20ShishuChochin inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Change(2, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, "V20ShishuChochin active on combat");

        // Killing only primary boss must keep encounter active because second 0x3EFC is still alive!
        var primaryId = f.Native.Primary!.Actor.Id;
        var secondaryId = primaryId == 1ul ? 2ul : 1ul;
        f.Change(primaryId, a => a with { Hp = 0, Dead = true });
        f.Frame(0.4);
        Check(f.Native.Active && !f.Native.Completed && f.Source!.StateMachine.ActiveState != null,
            "V20ShishuChochin remains active when 2nd 0x3EFC still alive");

        // Killing second 0x3EFC completes the encounter
        f.Change(secondaryId, a => a with { Hp = 0, Dead = true });
        f.Frame(0.6);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            "V20ShishuChochin completes when all 0x3EFC are dead");
    }

    private static void V20ShishuChochinTest()
    {
        using var f = VariantCriterionFinishFixture(V20ShishuChochinCatalog.Definition);
        f.Frame(0);

        for (var x = 678f; x <= 740f; x += 4.3f)
            for (var z = -32f; z <= 61f; z += 4.7f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"V20ShishuChochin bounds parity at {x:R},{z:R}");

        Check(f.Native.ShishuChochinLanterns().Count() == 3, "V20ShishuChochin initial 3 lanterns");
        f.Frame(1.0);
        // P12LanternAI=false default => zero navigation forbidden zones from Lanterns
        AmtStart(f, 2.0, 33618u, actor: 1, total: 3f, point: new(700f, 0f, 35f), rot: 0f);
        f.Frame(3.0);
        BomberFinish(f, 5.1, actor: 1);

        AmtMap(f, 6.0, 0x48, 0x00020001u);
        Check(f.Native.ShishuChochinLanterns().Count() == 2, "V20ShishuChochin removes 0x48 lantern");
        AmtMap(f, 7.0, 0x47, 0x00020001u);
        AmtMap(f, 8.0, 0x46, 0x00020001u);
        Check(!f.Native.ShishuChochinLanterns().Any(), "V20ShishuChochin removes all lanterns");
    }

    private static void C01AmtColdReset(BozjaDefinition def)
    {
        using var f = VariantCriterionFinishFixture(def, combat: false);
        f.Frame(0);
        Check(!f.Native.Active && f.Source!.StateMachine.ActiveState == null, $"{def.Key} inactive pre-combat");
        f.Change(1, a => a with { InCombat = true });
        f.Frame(0.2);
        Check(f.Native.Active && f.Source!.StateMachine.ActiveState != null, $"{def.Key} active on combat");
        Check(f.Native.C01AmtTimeline != null && f.Native.C01AmtTimeline.StateId == f.Source!.StateMachine.ActiveState!.ID,
            $"{def.Key} initial state id parity");

        f.Change(1, a => a with { Hp = 0, Dead = true });
        f.Frame(0.5);
        Check(!f.Native.Active && f.Native.Completed && (f.Source == null || f.Source.StateMachine.ActiveState == null),
            $"{def.Key} completed on HP 0");
    }

    private static void C011DaryaTest()
    {
        var def = C01AmtCatalog.Definitions[0];
        using var f = VariantCriterionFinishFixture(def);
        var c = f.Center;
        f.Frame(0);
        for (var x = c.X - 22f; x <= c.X + 22f; x += 3.5f)
            for (var z = c.Z - 22f; z <= c.Z + 22f; z += 3.5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"C011Darya bounds parity at {x:R},{z:R}");

        // 1. FamiliarCall phase: PiercingPlunge + EchoedSerenade + Hydrobullet + SurgingCurrent
        var t = 7.3;
        AmtStart(f, t, 45870u, actor: 1, total: 5f, point: c);
        t += 5.1;
        BomberFinish(f, t, actor: 1);
        f.Effect(t + 0.1, 45870u, source: 1);

        t += 10.4;
        AmtStart(f, t, 45771u, actor: 1, total: 3f, point: c);
        t += 3.1;
        BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x4A9Au, c + new Vector3(-16f, 0f, -18f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x4A9Eu, c + new Vector3(16f, 0f, -16f)) with { Rotation = MathF.PI });
        f.Actors.Add(Cll1Fixture.Actor(42, 0x4A9Cu, c + new Vector3(-18f, 0f, 16f)) with { Rotation = MathF.PI * 0.5f });
        f.Actors.Add(Cll1Fixture.Actor(43, 0x4A9Du, c + new Vector3(0f, 0f, 0f)) with { Rotation = 0f });

        f.Frame(t + 1.0, packet: new MechanicEventVfx(2741, 0, 1), native: () => f.Region.TargetVfx(1, 2741));
        f.Frame(t + 2.0, packet: new MechanicEventVfx(2746, 0, 1), native: () => f.Region.TargetVfx(1, 2746));
        f.Frame(t + 3.0, packet: new MechanicEventVfx(2744, 0, 1), native: () => f.Region.TargetVfx(1, 2744));
        f.Frame(t + 4.0, packet: new MechanicEventVfx(2745, 0, 1), native: () => f.Region.TargetVfx(1, 2745));

        t += 5.1;
        AmtStart(f, t, 45773u, actor: 1, total: 8.5f, point: c);
        for (var i = 0; i < 4; ++i)
            AmtStart(f, t + 1.0 + i * 0.05, 45848u, actor: 20 + (ulong)i, total: 3f, point: c, target: 100 + (ulong)i);
        // Adjust extra helper actors if needed
        t += 8.6;
        BomberFinish(f, t, actor: 1);
        t += 3.6; f.Effect(t, 45839u, source: 40);
        t += 3.1; f.Effect(t, 45843u, source: 41);
        t += 0.1;
        for (var i = 0; i < 4; ++i)
        {
            f.EffectAt(t + i * 0.02, 45848u, 20, 100 + (ulong)i, c);
            BomberFinish(f, t + i * 0.02 + 0.01, actor: 20 + (ulong)i);
        }
        t += 3.0; f.Effect(t, 45841u, source: 42);
        t += 3.2; f.Effect(t, 45842u, source: 43);
        t += 0.2; f.EffectAt(t, 45848u, 20, 100, c);
        f.Actors.RemoveAll(a => a.Id is 40 or 41 or 42 or 43);

        AmtStart(f, t + 0.5, 45866u, actor: 20, total: 6f, point: c, rot: 0f);
        t += 6.6;
        f.Effect(t, 45866u, source: 20); f.Effect(t + 0.02, 45866u, source: 20);
        f.Effect(t + 0.04, 45866u, source: 20); f.Effect(t + 0.06, 45866u, source: 20);
        BomberFinish(f, t + 0.1, actor: 20);

        void SetSlotStatus(double at, ulong actorId, uint sid, double duration, bool gain, int slot)
        {
            f.Change(actorId, a =>
            {
                var list = a.Statuses.Where(s => (s.SlotIndex ?? -1) != slot).ToList();
                if (gain)
                    list.Add(new(sid, 0, 1, START.AddSeconds(at + duration)) { SlotIndex = slot });
                return a with { Statuses = list.ToArray() };
            });
            f.Frame(at);
        }

        // 2. AlluringOrder1: ForcedMarch + Tidalspout + SwimmingInTheAir
        t += 6.3;
        AmtStart(f, t, 45861u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        SetSlotStatus(t + 0.1, 100, 4726u, duration: 25, gain: true, slot: 1);
        SetSlotStatus(t + 0.1, 102, 4726u, duration: 25, gain: true, slot: 1);
        SetSlotStatus(t + 0.2, 100, 2161u, duration: 12, gain: true, slot: 0);

        t += 5.4;
        AmtStart(f, t, 45845u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        for (var i = 0; i < 7; ++i)
            f.Actors.Add(Cll1Fixture.Actor(50 + (ulong)i, 0x1EBF1Bu, c + new Vector3(-12f + i * 4f, 0f, -8f)));
        f.Frame(t + 1.0);
        SetSlotStatus(t + 8.0, 100, 1257u, duration: 3, gain: true, slot: 0);
        SetSlotStatus(t + 11.2, 100, 1257u, duration: 0, gain: false, slot: 0);
        t += 13.6;
        f.Actors.RemoveAll(a => a.Id is >= 50 and <= 56);
        AmtStart(f, t, 45846u, actor: 20, total: 1f, point: c);
        SetSlotStatus(t + 0.5, 100, 4726u, duration: 0, gain: false, slot: 1); // verify Tidalspout.OnStatusLose clears ALL Stacks!
        SetSlotStatus(t + 0.55, 102, 4726u, duration: 0, gain: false, slot: 1);
        BomberFinish(f, t + 1.1, actor: 20);

        // 3. CeaselessCurrent: Exaflare + SurgingCurrent2 + CrossCurrent
        t += 7.4;
        AmtStart(f, t, 45862u, actor: 1, total: 4f, point: c);
        t += 4.1;
        BomberFinish(f, t, actor: 1);
        AmtStart(f, t + 1.0, 45863u, actor: 20, total: 5f, point: c + new Vector3(0f, 0f, -16f), rot: 0f);
        AmtStart(f, t + 1.05, 45863u, actor: 21, total: 5f, point: c + new Vector3(0f, 0f, 16f), rot: MathF.PI);
        AmtIcon(f, t + 2.0, 20u, target: 101);
        t += 8.1;
        f.Effect(t, 45863u, source: 20); BomberFinish(f, t + 0.02, actor: 20);
        f.Effect(t + 0.05, 45863u, source: 21); BomberFinish(f, t + 0.07, actor: 21);
        f.EffectAt(t + 0.5, 45860u, 20, 101, c);
        for (var step = 1; step <= 4; ++step)
        {
            t += 2.1;
            f.EffectAt(t, 45864u, 20, 0, c + new Vector3(0f, 0f, -16f + step * 8f));
            f.EffectAt(t + 0.05, 45864u, 21, 0, c + new Vector3(0f, 0f, 16f - step * 8f));
        }

        // 4. AlluringOrder2: SunkenTreasure + SurgingCurrent2 + ForcedMarch + Tidalspout
        t += 7.0;
        AmtStart(f, t, 45870u, actor: 1, total: 5f, point: c);
        t += 5.1; BomberFinish(f, t, actor: 1);
        t += 7.2;
        AmtStart(f, t, 45861u, actor: 1, total: 4f, point: c);
        t += 4.1; BomberFinish(f, t, actor: 1);
        SetActorStatus(f, t + 0.1, 100, 4726u, duration: 18, gain: true);
        t += 5.2;
        AmtStart(f, t, 45849u, actor: 1, total: 3f, point: c);
        f.Actors.Add(Cll1Fixture.Actor(60, 0x1EBF1Cu, c + new Vector3(-8f, 0f, 0f)));
        f.Actors.Add(Cll1Fixture.Actor(61, 0x1EBF1Du, c + new Vector3(8f, 0f, 0f)));
        t += 3.1; BomberFinish(f, t, actor: 1);
        AmtEAnim(f, t + 1.0, 60, 1048608u);
        AmtEAnim(f, t + 1.1, 61, 1048608u);
        AmtStart(f, t + 2.0, 45866u, actor: 20, total: 6f, point: c, rot: MathF.PI * 0.5f);
        SetActorStatus(f, t + 13.0, 100, 1257u, duration: 3, gain: true);
        SetActorStatus(f, t + 16.2, 100, 1257u, duration: 0, gain: false);
        AmtEAnim(f, t + 17.0, 60, 262152u);
        SetActorStatus(f, t + 17.1, 100, 4726u, duration: 0, gain: false);
        t += 20.4;
        BomberFinish(f, t, actor: 20);
        for (var k = 0; k < 4; ++k) f.Effect(t + k * 0.02, 45866u, source: 20);
        t += 3.4;
        for (var k = 0; k < 5; ++k) AmtEAnim(f, t + k * 0.02, 61, 262152u);
        f.Actors.RemoveAll(a => a.Id is 60 or 61);

        // 5. AquaSpear1: 5x5 grid + EchoedSerenade2 + AquaBall + CrossCurrent + EchoedReprise reset
        t += 5.9;
        AmtStart(f, t, 45852u, actor: 1, total: 3f, point: c);
        t += 3.1; BomberFinish(f, t, actor: 1);
        AmtStart(f, t + 0.5, 45853u, actor: 20, total: 6f, point: c + new Vector3(-8f, 0f, -8f));
        t += 6.8;
        BomberFinish(f, t, actor: 20);
        for (var k = 0; k < 4; ++k) f.EffectAt(t + k * 0.02, 45854u, 20, 0, c + new Vector3(8f, 0f, k * 4f));

        t += 4.7;
        AmtStart(f, t, 45771u, actor: 1, total: 3f, point: c);
        t += 3.1; BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(40, 0x4A9Au, c + new Vector3(-16f, 0f, -18f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(41, 0x4A9Bu, c + new Vector3(16f, 0f, -16f)) with { Rotation = MathF.PI });
        f.Actors.Add(Cll1Fixture.Actor(42, 0x4A9Eu, c + new Vector3(0f, 0f, 16f)) with { Rotation = 0f });
        f.Actors.Add(Cll1Fixture.Actor(43, 0x4A9Cu, c + new Vector3(-18f, 0f, 0f)) with { Rotation = MathF.PI * 0.5f });
        f.Frame(t + 0.5, packet: new MechanicEventVfx(2741, 0, 1), native: () => f.Region.TargetVfx(1, 2741));
        f.Frame(t + 1.0, packet: new MechanicEventVfx(2746, 0, 1), native: () => f.Region.TargetVfx(1, 2746));
        f.Frame(t + 1.5, packet: new MechanicEventVfx(2743, 0, 1), native: () => f.Region.TargetVfx(1, 2743));
        f.Frame(t + 2.0, packet: new MechanicEventVfx(2744, 0, 1), native: () => f.Region.TargetVfx(1, 2744));

        t += 5.1;
        AmtStart(f, t, 45773u, actor: 1, total: 8.5f, point: c);
        AmtStart(f, t + 1.0, 45868u, actor: 20, total: 3f, point: c + new Vector3(4f, 0f, 4f));
        t += 8.6; BomberFinish(f, t, actor: 1); BomberFinish(f, t + 0.05, actor: 20);
        t += 3.6; f.Effect(t, 45839u, source: 40);
        t += 3.1; f.Effect(t, 45843u, source: 41);
        t += 3.1; f.Effect(t, 45840u, source: 42);
        t += 3.1; f.Effect(t, 45841u, source: 43);

        t += 13.9;
        AmtStart(f, t, 45771u, actor: 1, total: 3f, point: c);
        t += 3.1; BomberFinish(f, t, actor: 1);
        t += 6.2;
        AmtStart(f, t, 45844u, actor: 1, total: 4f, point: c); // EchoedReprise resets indexVFX=0 & NumCasts=0
        t += 4.1; BomberFinish(f, t, actor: 1);
        t += 3.5; f.Effect(t, 45839u, source: 40);
        t += 3.1; f.Effect(t, 45843u, source: 41);
        t += 3.1; f.Effect(t, 45840u, source: 42);
        t += 3.1; f.Effect(t, 45841u, source: 43);
        f.Actors.RemoveAll(a => a.Id is 40 or 41 or 42 or 43);
        t += 5.9;
        for (var k = 0; k < 4; ++k) f.Effect(t + k * 0.02, 45866u, source: 20);

        // 6. SunkenTreasure1: SeaShackles (tethers 129/3/130) + HydrobulletStack + AquaBall baits
        t += 5.2;
        AmtStart(f, t, 45856u, actor: 1, total: 4f, point: c);
        t += 4.1; BomberFinish(f, t, actor: 1);
        AmtTether(f, t + 0.5, 100, 129u, 101);
        AmtTether(f, t + 0.6, 102, 3u, 103);
        SetActorStatus(f, t + 1.0, 101, 4968u, duration: 20, gain: true);
        t += 3.2;
        AmtStart(f, t, 45849u, actor: 1, total: 3f, point: c);
        f.Actors.Add(Cll1Fixture.Actor(62, 0x1EBF1Cu, c + new Vector3(-6f, 0f, 0f)));
        t += 3.1; BomberFinish(f, t, actor: 1);
        AmtEAnim(f, t + 1.0, 62, 1048608u);
        AmtTether(f, t + 2.0, 100, 130u, 101); // switch to Near tether (130) while maintaining 2 baits
        t += 8.2;
        AmtStart(f, t, 45867u, actor: 1, total: 2f, point: c);
        t += 2.1; BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(24, 0x233Cu, c));
        f.Actors.Add(Cll1Fixture.Actor(25, 0x233Cu, c));
        f.Actors.Add(Cll1Fixture.Actor(26, 0x233Cu, c));
        f.Actors.Add(Cll1Fixture.Actor(27, 0x233Cu, c));
        for (var k = 0; k < 4; ++k) AmtStart(f, t + 1.1 + k * 0.02, 45868u, actor: 20 + (ulong)k, total: 3f, point: c);
        for (var k = 0; k < 4; ++k) AmtStart(f, t + 3.1 + k * 0.02, 45868u, actor: 24 + (ulong)k, total: 3f, point: c);
        t += 5.6;
        for (var k = 0; k < 4; ++k) f.Effect(t + k * 0.02, 45868u, source: 20);
        f.EffectAt(t + 0.1, 47088u, 20, 101, c);
        AmtTether(f, t + 0.2, 100, 0u, 0);
        AmtTether(f, t + 0.3, 102, 0u, 0);
        t += 6.8;
        for (var k = 0; k < 8; ++k) AmtEAnim(f, t + k * 0.02, 62, 262152u);
        f.Actors.RemoveAll(a => a.Id is 62 or >= 22 and <= 27);

        // 7. Enrage
        t += 1.0;
        AmtStart(f, t, 45870u, actor: 1, total: 5f, point: c);
        t += 5.1; BomberFinish(f, t, actor: 1);
        t += 9.1;
        AmtStart(f, t, 45872u, actor: 1, total: 10f, point: c);
        f.Frame(t + 2.0);
    }

    private static void C013PariTest(bool uniqueRoles)
    {
        var def = C01AmtCatalog.Definitions[1];
        using var f = VariantCriterionFinishFixture(def, uniqueRoles: uniqueRoles);
        var c = f.Center;
        f.Frame(0);
        for (var x = c.X - 22f; x <= c.X + 22f; x += 3.5f)
            for (var z = c.Z - 22f; z <= c.Z + 22f; z += 3.5f)
                Check(f.Source!.Arena.InBounds(new(x, z)) == f.Native.Arena.Contains(new(x, 0f, z), 0f),
                    $"C013Pari bounds parity at {x:R},{z:R}");

        // 1. HeatBurst + FireFlight + SunCirclet + FireflightStackSpread
        var t = 8.2;
        AmtStart(f, t, 45517u, actor: 1, total: 5f, point: c);
        t += 5.1; BomberFinish(f, t, actor: 1); f.Effect(t + 0.1, 45517u, source: 1);

        f.Actors.Add(Cll1Fixture.Actor(40, 0x4A75u, c + new Vector3(10f, 0f, -10f)));
        f.Actors.Add(Cll1Fixture.Actor(41, 0x4A75u, c + new Vector3(10f, 0f, 10f)));
        f.Actors.Add(Cll1Fixture.Actor(42, 0x4A75u, c + new Vector3(-10f, 0f, 10f)));
        t += 10.1;
        AmtStart(f, t, 45436u, actor: 1, total: 10f, point: c); // FireflightByPyrelightLeft
        AmtTether(f, t + 1.0, 1, 355u, 40);
        AmtTether(f, t + 1.5, 1, 0u, 0);
        AmtTether(f, t + 2.0, 40, 355u, 41);
        AmtTether(f, t + 2.5, 40, 0u, 0);
        AmtTether(f, t + 3.0, 41, 355u, 42);
        AmtTether(f, t + 3.5, 41, 0u, 0);
        t += 10.1;
        BomberFinish(f, t, actor: 1);
        t += 2.6; AmtStart(f, t, 45442u, actor: 20, total: 2f); BomberFinish(f, t + 0.1, actor: 20);
        t += 2.1; AmtStart(f, t, 45443u, actor: 20, total: 2f); BomberFinish(f, t + 0.1, actor: 20);
        t += 2.0; AmtStart(f, t, 45442u, actor: 20, total: 2f); BomberFinish(f, t + 0.1, actor: 20);
        t += 1.7; AmtStart(f, t, 45448u, actor: 1, total: 2f, point: c);
        t += 2.1; BomberFinish(f, t, actor: 1);
        t += 1.0; f.Effect(t, 45445u, source: 20);
        f.Actors.RemoveAll(a => a.Id is 40 or 41 or 42);

        // 2. WheelOfFableFlight + FireOfVictory
        t += 12.7;
        f.Actors.Add(Cll1Fixture.Actor(45, 0x4A71u, c + new Vector3(-15f, 0f, -15f)) with { Rotation = 0f });
        AmtStart(f, t, 45478u, actor: 45, total: 11f, point: c);
        AmtStart(f, t + 0.05, 45478u, actor: 1, total: 11f, point: c);
        AmtStart(f, t + 0.1, 45538u, actor: 1, total: 8f, point: c);
        AmtIcon(f, t + 3.0, 628u, target: 45, source: 45);
        t += 11.1; BomberFinish(f, t, actor: 1); BomberFinish(f, t + 0.02, actor: 45);
        t += 0.3; f.Effect(t, 45469u, source: 45);
        t += 0.5; f.Effect(t, 45539u, source: 20);
        f.Actors.RemoveAll(a => a.Id == 45);

        t += 4.4;
        AmtStart(f, t, 45519u, actor: 1, total: 5f, point: c, target: 100);
        t += 5.1; BomberFinish(f, t, actor: 1);
        f.EffectAt(t + 0.05, 45519u, 1, 100, c);

        // 3. FireFlightFourLongNight + WitchHunt + WitchHuntStack
        t += 7.0;
        AmtStart(f, t, 45468u, actor: 1, total: 17f, point: c);
        SetActorStatus(f, t + 0.5, 1, 2970u, param: 0x3F4, duration: 20, gain: true);
        SetActorStatus(f, t + 0.6, 1, 2970u, param: 0x3F5, duration: 20, gain: true);
        AmtIcon(f, t + 2.0, 624u, target: 1, source: 1);
        AmtIcon(f, t + 5.0, 624u, target: 1, source: 1);
        t += 17.1; BomberFinish(f, t, actor: 1);
        t += 2.1; f.Effect(t, 45469u, source: 1); f.Effect(t + 0.02, 45476u, source: 20); f.Effect(t + 0.04, 45477u, source: 20);
        t += 3.0; f.Effect(t, 45470u, source: 1); f.Effect(t + 0.02, 45476u, source: 20); f.Effect(t + 0.04, 45477u, source: 20);
        t += 3.0; f.Effect(t, 45471u, source: 1);
        t += 3.0; f.Effect(t, 45472u, source: 1);
        t += 9.3;

        // 4. ParisCurse 4x4 grid (exercises both uniqueRoles == true assignment and uniqueRoles == false fallback)
        f.Actors.Add(Cll1Fixture.Actor(46, 0x4A73u, c + new Vector3(5f, 0f, -15f)));  // IcyBauble (tile 2)
        f.Actors.Add(Cll1Fixture.Actor(47, 0x4A72u, c + new Vector3(-5f, 0f, -5f)));  // FieryBauble 1 (tile 5)
        f.Actors.Add(Cll1Fixture.Actor(48, 0x4A72u, c + new Vector3(15f, 0f, 15f)));  // FieryBauble 2 (tile 15)
        f.Actors.Add(Cll1Fixture.Actor(49, 0x4A74u, c + new Vector3(5f, 0f, -15f)));  // Carpet tracker
        AmtStart(f, t, 45551u, actor: 1, total: 5f, point: c);
        t += 5.1; BomberFinish(f, t, actor: 1);
        AmtStart(f, t + 1.0, 45503u, actor: 1, total: 3f, point: c);
        BomberFinish(f, t + 4.1, actor: 1);
        AmtStart(f, t + 5.0, 45504u, actor: 49, total: 1f, point: c);
        BomberFinish(f, t + 6.1, actor: 49);
        AmtStart(f, t + 7.0, 45548u, actor: 47, total: 7f, point: c);
        AmtStart(f, t + 7.1, 45548u, actor: 48, total: 7f, point: c);
        AmtStart(f, t + 7.2, 45439u, actor: 20, total: 24.1f, point: c);
        SetActorStatus(f, t + 8.0, 100, 4617u, duration: 20, gain: true);
        SetActorStatus(f, t + 8.1, 101, 4617u, duration: 20, gain: true);
        SetActorStatus(f, t + 8.2, 102, 4615u, duration: 20, gain: true);
        SetActorStatus(f, t + 8.3, 103, 4615u, duration: 20, gain: true);
        AmtStart(f, t + 10.0, 45506u, actor: 49, total: 3f, point: c);
        f.Frame(t + 11.0);
        BomberFinish(f, t + 13.1, actor: 49);
        BomberFinish(f, t + 14.1, actor: 47); BomberFinish(f, t + 14.1, actor: 48);
        BomberFinish(f, t + 31.4, actor: 20);
        AmtStart(f, t + 31.5, 45501u, actor: 46, total: 2f, point: c);
        BomberFinish(f, t + 33.6, actor: 46);
        f.Actors.RemoveAll(a => a.Id is 46 or 47 or 48 or 49);

        if (!uniqueRoles)
            return;

        // 5. SpurningFlames + ImpassionedSparks + BurningPillar + BurningPillarSpreads + FireChains + ScouringScorn
        t += 35.0;
        AmtStart(f, t, 45482u, actor: 1, total: 7f, point: c);
        t += 7.1; BomberFinish(f, t, actor: 1);
        AmtStart(f, t + 1.0, 45488u, actor: 20, total: 6f, point: c + new Vector3(5f, 0f, 5f));
        for (var b = 0; b < 4; ++b)
        {
            var bt = t + 15.0 + b * 5.0;
            AmtStart(f, bt, 45527u, actor: 20, total: 4f, point: c + new Vector3(-10f + b * 6f, 0f, 0f));
            BomberFinish(f, bt + 0.1, actor: 20);
            if (b < 3)
            {
                AmtStart(f, bt + 0.2, 45527u, actor: 21, total: 4f, point: c + new Vector3(-10f + b * 6f, 0f, 10f));
                BomberFinish(f, bt + 0.3, actor: 21);
            }
        }
        BomberFinish(f, t + 32.0, actor: 20);
        AmtIcon(f, t + 36.0, 138u, target: 100);
        AmtTether(f, t + 36.5, 100, 9u, 101);
        t += 40.5;
        AmtStart(f, t, 45491u, actor: 1, total: 6f, point: c);
        t += 6.1; BomberFinish(f, t, actor: 1);
        AmtTether(f, t + 0.1, 100, 0u, 0);
        f.Effect(t + 0.2, 45542u, source: 20);

        // 6. Doubling + RedCrystals/2 + KindleFlameStackIcon + CharmedFlightFourNights
        t += 7.2;
        AmtStart(f, t, 47041u, actor: 1, total: 3f, point: c);
        t += 3.1; BomberFinish(f, t, actor: 1);
        f.Actors.Add(Cll1Fixture.Actor(70, 0x4A71u, new(-760f, 0f, -824.9f))); // North FalseFlame
        f.Actors.Add(Cll1Fixture.Actor(71, 0x4A71u, new(-740.095f, 0f, -805f))); // East
        f.Actors.Add(Cll1Fixture.Actor(72, 0x4A71u, new(-759.988f, 0f, -785.093f))); // South
        f.Actors.Add(Cll1Fixture.Actor(73, 0x4A71u, new(-779.885f, 0f, -804.986f))); // West
        AmtStart(f, t + 1.0, 45450u, actor: 70, total: 8f, point: c);
        AmtIcon(f, t + 1.1, 631u, target: 100);
        AmtIcon(f, t + 1.2, 631u, target: 102);
        AmtTether(f, t + 1.3, 70, 17u, 100);
        AmtTether(f, t + 1.4, 71, 17u, 101);
        AmtTether(f, t + 1.5, 72, 17u, 102);
        AmtTether(f, t + 1.6, 73, 17u, 103);
        f.Actors.Add(Cll1Fixture.Actor(80, 0x233Cu, c + new Vector3(-5f, 0f, -5f)));
        f.Actors.Add(Cll1Fixture.Actor(81, 0x233Cu, c + new Vector3(5f, 0f, -5f)));
        f.Actors.Add(Cll1Fixture.Actor(82, 0x233Cu, c + new Vector3(-5f, 0f, 5f)));
        f.Actors.Add(Cll1Fixture.Actor(83, 0x233Cu, c + new Vector3(5f, 0f, 5f)));
        AmtStart(f, t + 6.0, 45532u, actor: 80, total: 8f, point: c + new Vector3(-5f, 0f, -5f));
        AmtStart(f, t + 6.1, 45532u, actor: 81, total: 8f, point: c + new Vector3(5f, 0f, -5f));
        AmtStart(f, t + 6.2, 45532u, actor: 82, total: 8f, point: c + new Vector3(-5f, 0f, 5f));
        AmtStart(f, t + 6.3, 45532u, actor: 83, total: 8f, point: c + new Vector3(5f, 0f, 5f));
        t += 14.2;
        BomberFinish(f, t, actor: 80); BomberFinish(f, t + 0.01, actor: 81);
        BomberFinish(f, t + 0.02, actor: 82); BomberFinish(f, t + 0.03, actor: 83);
        f.Effect(t + 0.1, 45532u, source: 80); f.Effect(t + 0.11, 45532u, source: 81);
        f.Effect(t + 0.12, 45532u, source: 82); f.Effect(t + 0.13, 45532u, source: 83);
        t += 7.0;
        f.Effect(t, 45532u, source: 80);
        AmtIcon(f, t + 1.0, 161u, target: 100, source: 100);
        AmtIcon(f, t + 1.1, 161u, target: 101, source: 101);
        AmtStart(f, t + 2.0, 45548u, actor: 80, total: 7f, point: c + new Vector3(10f, 0f, 0f));
        t += 11.7;
        BomberFinish(f, t, actor: 80); f.Effect(t + 0.05, 45548u, source: 80);
        t += 5.0;
        AmtStart(f, t, 47032u, actor: 1, total: 17.5f, point: c);
        AmtIcon(f, t + 2.0, 645u, target: 1, source: 1);
        f.Frame(t + 3.0);
        f.Actors.RemoveAll(a => a.Id is >= 70 and <= 83);
    }
}
