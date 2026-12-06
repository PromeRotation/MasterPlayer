using System.Numerics;
using BossMod.Components;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunHoneyNormal(Action<string, Action> run)
    {
        run("HoneyNormal source standard component parameters cold hot color cap and finish", HoneyNormalStandard);
        run("HoneyNormal source Sweethearts duplicate original actor unions death effect destroy", HoneyNormalHearts);
        run("HoneyNormal source Splinter locked effects Finish clear and delayed raidwide", HoneyNormalSplinter);
        run("HoneyNormal source Fracture compact alive party status59 mask and towers", HoneyNormalTowers);
        run("HoneyNormal source HoneyedBreeze target fallback FIFO dead and original source", HoneyNormalBaits);
    }

    private static CastrumFixture HoneyFixture(bool combat = true)
        => new(combat, alliance: HoneyNormalCatalog.Definition) { ContentFinderOverride = 987 };

    private static void HoneyNormalStandard()
    {
        uint[] actions = [37220, 39738, 39740, 39737, 39739, 37242, 39821,
            39617, 37235, 37243, 37232, 37231, 39525, 39526, 37237, 37238, 37239];
        foreach (var action in actions)
        {
            using var f = HoneyFixture(false);
            f.Change(20, a => a with { Cast = f.Spell(action, total: 7, point: f.Center + new Vector3(3, 0, -4)) });
            f.Frame(0);
            f.Change(1, a => a with { InCombat = true });
            f.Frame(1);
            f.Change(20, a => a with { Position = f.Center + new Vector3(-8, 0, 7), Rotation = -2 });
            f.Frame(2);
            f.Change(20, a => a with { Cast = null });
            f.Frame(3);
            Check(f.Native.Casts.Count == 0, "Honey standard Finish clears " + action);
        }
        using var many = HoneyFixture();
        for (var i = 0; i < 10; ++i)
            many.Actors.Add(Cll1Fixture.Actor((ulong)(30 + i), 0x233C, many.Center)
                with { Cast = many.Spell(37239, total: 5, point: many.Center + Vector3.UnitX * i) });
        many.Frame(0);
        Check(many.Native.Visible(many.NativeViewer).Count(a => a.Cast.Rule.Component == "HeartStruck3") == 8,
            "Honey HeartStruck3 eight visible with hidden promotion");
        many.Actors.RemoveAll(a => a.Id == 30);
        many.Frame(1);
        foreach (var actor in many.Actors.Where(a => a.Id >= 31 && a.Id < 40).ToArray())
            many.Change(actor.Id, a => a with { Cast = null });
        many.Frame(2);
        for (var i = 0; i < 3; ++i)
            many.Change((ulong)(31 + i), a => a with { Cast = many.Spell(39525, 3, 7) });
        many.Frame(3);
        Check(many.Native.Visible().Count(a => a.Danger) == 2, "Honey BlindingLove1 first two dangerous color");
    }

    private static void HoneyNormalHearts()
    {
        using var f = HoneyFixture();
        f.Actors.Add(Cll1Fixture.Actor(30, 0x422C, f.Center + Vector3.UnitZ * 4));
        f.Frame(0);
        void Timeline(double at, ushort id = 0x11D3) => f.Frame(at,
            packet: new MechanicEventPlayActionTimeline(30, id), native: () => f.Region.PlayActionTimeline(30, id));
        Timeline(.1, 0x11D2);
        Timeline(.2);
        Timeline(.3);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "SweetheartsN") == 2, "Honey duplicate timelines retained");
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitZ * 4 }); f.Frame(.4);
        f.Change(1, a => a with { HitboxRadius = 7 }); f.Frame(.5);
        f.Change(30, a => a with { Position = f.Center + new Vector3(6, 0, -2), Rotation = .72f, Dead = true });
        f.Frame(1);
        f.Tick(40);
        f.Effect(41, 37244, 30);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "SweetheartsN") == 1, "Honey effect removes first original only");
        f.Actors.RemoveAll(a => a.Id == 30);
        f.Frame(42);
        f.Actors.Add(Cll1Fixture.Actor(30, 0x422C, f.Center));
        f.Frame(43);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "SweetheartsN"), "Honey recreated ID not automatically tracked");
        Timeline(44);
        f.Frame(45);
    }

    private static void HoneyNormalSplinter()
    {
        using var f = HoneyFixture();
        f.Frame(0);
        void Effect(double at, uint action, Vector3 point) => f.Frame(at,
            packet: new MechanicEventActionEffect(20, 1, action, 0, 0, point, 0, 0, 0, []),
            native: () => f.Region.Effect(20, action, position: point));
        Effect(1, 37229, f.Center + Vector3.UnitX * 3);
        Effect(2, 37229, f.Center - Vector3.UnitZ * 4);
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 10 });
        f.Frame(20);
        Effect(21, 37230, f.Center);
        Check(f.Native.Visible().Count(a => a.Cast.Rule.Component == "Splinter") == 2, "Honey overdue and real Effect do not clear Splinter");
        f.Change(20, a => a with { Cast = f.Spell(37230, 22, 4) }); f.Frame(22);
        f.Change(20, a => a with { Cast = null }); f.Frame(23);
        Check(!f.Native.Visible().Any(a => a.Cast.Rule.Component == "Splinter"), "Honey any watched Finish clears all");
        f.Change(1, a => a with { Cast = f.Spell(37234, 24, 2) }); f.Frame(24);
        var clock = f.Native.HoneyLiveActivation;
        Check(clock == f.Source!.FindComponent<RaidwideCastDelay>()!.Activation, "Honey source delay with float 8.3, no extra action delay");
        f.Change(1, a => a with { Cast = null }); f.Frame(25);
        f.Tick(60);
        Check(f.Native.HoneyLiveActivation == clock, "Honey raidwide survives Finish and time");
        f.Effect(61, 39550);
        Check(f.Native.HoneyLiveActivation == default, "Honey real effect clears raidwide");
    }

    private static void HoneyNormalTowers()
    {
        using var f = HoneyFixture();
        f.Change(20, a => a with { Cast = f.Spell(37240, total: 8), Position = f.Center });
        f.Change(100, a => a with { Position = f.Center });
        f.Change(102, a => a with { Statuses = [new(3918, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Actors.Add(Cll1Fixture.Actor(112, 0, f.Center) with { Kind = 1, SubKind = 4,
            Statuses = [new(3919, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Party.Add(new(12, "", 112));
        f.Actors.Add(Cll1Fixture.Actor(124, 0, f.Center) with { Kind = 1, SubKind = 4 });
        f.Party.Add(new(24, "", 124));
        f.Frame(0);
        Check(f.Native.HoneyForbiddenSoakers == 4, "Honey real status59 sets compact index2");
        f.Change(101, a => a with { Dead = true });
        f.Frame(1);
        Check(f.Native.HoneyForbiddenSoakers == 2, "Honey dead preceding member shifts forbidden mask to compact index1");
        f.Party.RemoveAll(p => p.Slot == 1);
        f.Frame(2);
        f.Change(102, a => a with { Statuses = [new(3919, 0, 1, START.AddSeconds(100)) { SlotIndex = 58 }], Position = f.Center });
        f.Frame(3);
        f.Change(100, a => a with { Statuses = [new(3919, 0, 1, START.AddSeconds(100)) { SlotIndex = 59 }] });
        f.Frame(4);
        var original = f.Session.World.Actors.Find(20)!;
        f.Source!.FindComponent<CastTowers>()!.OnCastStarted(original, original.CastInfo!);
        f.Native.Start(f.Native.Actors[20]);
        f.Compare();
        f.Change(102, a => a with { Statuses = [] }); f.Frame(5);
        f.Change(20, a => a with { Cast = null }); f.Frame(6);
    }

    private static void HoneyNormalBaits()
    {
        using var f = HoneyFixture();
        f.Frame(0);
        void Icon(double at, ulong actor, ulong target) => f.Frame(at,
            packet: new MechanicEventIcon(230, target, actor), native: () => f.Region.Icon(actor, 230, target));
        Icon(1, 100, 101);
        Icon(2, 102, 0xFFFFFFFF);
        f.Change(20, a => a with { Cast = f.Spell(37224, 3, 1) }); f.Frame(3);
        f.Change(20, a => a with { Cast = null }); f.Frame(4);
        Check(f.Native.SeekerBaits.Count == 2, "Honey bait Finish does not dequeue");
        f.Effect(5, 37224);
        Check(f.Native.SeekerBaits.Single().Target.Actor.Id == 102, "Honey any effect FIFO");
        f.Change(102, a => a with { Dead = true }); f.Frame(6);
        Check(f.Native.SeekerBaits.Count == 0, "Honey Update removes dead target");
        Icon(7, 100, 100);
        f.Tick(40);
        Check(f.Native.SeekerBaits.Count == 1, "Honey no bait TTL");
        f.Effect(41, 37224);
    }
}
