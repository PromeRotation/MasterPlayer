using System.Numerics;
using BossMod;
using BossMod.Components;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Replay;

internal static partial class BozjaRegression
{
    private static void RunSlice(Action<string, Action> run)
    {
        run("Slice source precise arena noncombat entry leave HP0 no reentry and new actor", SliceLifecycle);
        run("Slice source EventObj cold Created and animation FIFO position shape no TTL", SliceBamboo);
        run("Slice source charge front extension cold cast cancellation and exact99 sorting", SliceCharge);
    }

    private static CastrumFixture SliceFixture()
        => new(false, alliance: SliceCatalog.Definition) { ContentFinderOverride = 0 };

    private static ReplayActorState SliceHelper(ulong id, uint oid, Vector3 point)
        => Cll1Fixture.Actor(id, oid, point) with { Kind = 7, SubKind = 0, Targetable = false, Rotation = .61f };

    private static void SliceLifecycle()
    {
        using var f = SliceFixture();
        f.Change(1, a => a with { Targetable = false });
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 16 });
        f.Frame(0);
        Check(!f.Native.Active && f.Source != null, "Slice loads outside arena without combat");
        Check(Service.LuminaRow<Lumina.Excel.Sheets.TerritoryType>(144)?.Name.ToString() == "w1eb"
            && Service.LuminaRow<Lumina.Excel.Sheets.GoldSaucerTextData>(181)?.Text.ToString() == "必中一闪快刀斩魔",
            "Slice actual client territory and event text");
        for (var x = -16f; x < 16; x += .1137f)
            for (var z = -16f; z < 16; z += .1713f)
                Check(f.Source!.Arena.InBounds(new(f.Center.X + x, f.Center.Z + z))
                    == f.Native.Arena.Contains(f.Center + new Vector3(x, 0, z), 0), "Slice exact source polygon containment");
        f.Change(100, a => a with { Position = f.Center }); f.Frame(1);
        Check(f.Native.Active, "Slice enters without combat and targetable primary");
        f.Change(1, a => a with { Hp = 0 }); f.Frame(2);
        Check(f.Native.Active, "Slice overrides HP0 completion");
        f.Change(100, a => a with { Dead = true }); f.Frame(3);
        Check(f.Native.Active, "Slice dead participant inside remains active");
        f.Change(100, a => a with { Position = f.Center + Vector3.UnitX * 16 }); f.Frame(4);
        Check(f.Native.Completed && f.Native.Primary == null, "Slice leaving retires original module");
        f.Change(100, a => a with { Position = f.Center, Dead = false }); f.Frame(5);
        Check(!f.Native.Active && f.Source == null, "Slice same actor cannot reactivate merely by reentry");
        f.Actors.RemoveAll(a => a.Id == 1); f.Frame(6);
        f.Actors.Add(Cll1Fixture.Actor(2, 0x25AB, f.Center) with { InCombat = false, Targetable = false }); f.Frame(7);
        Check(f.Native.Active, "Slice new actor loads a fresh module");
        f.Change(2, a => a with { Dead = true }); f.Frame(8);
        Check(f.Native.Completed && f.Source == null, "Slice real primary death ends phase");
    }

    private static void SliceBamboo()
    {
        foreach (var cold in new[] { false, true })
        {
            using var f = SliceFixture();
            var point = f.Center + new Vector3(1.234f, 0, 2.345f);
            if (cold)
                f.Actors.Add(SliceHelper(30, 0x1EAE9A, point));
            f.Frame(0);
            if (!cold)
            {
                f.Actors.Add(SliceHelper(30, 0x1EAE9A, point)); f.Frame(1);
            }
            f.Actors.Add(SliceHelper(31, 0x1EAE99, point));
            f.Actors.Add(SliceHelper(32, 0x1EAE9B, point)); f.Frame(2);
            Check(f.Native.Casts.Count == 3, "Slice three helper OIDs generate Created spawn circles");
            void Animate(double at, ulong id, uint state = 0x10002)
                => f.Frame(at, packet: new MechanicEventEObjAnimation(id, (ushort)(state >> 16), (ushort)state),
                    native: () => f.Native.EAnim(id, state));
            Animate(3, 30); Animate(4, 31); Animate(5, 32); Animate(6, 30, 0);
            Check(f.Native.Casts.Count == 7, "Slice double and single rectangles plus circle");
            // An arbitrary caster at this position consumes by quantized point and shape.
            f.Change(20, a => a with { Position = point }); f.Frame(7);
            f.Effect(8, 18327);
            Check(f.Native.Casts.Count(c => c.Action == 18327) == 2, "Slice spawn Effect removes only first position match");
            f.Effect(9, 18333);
            Check(f.Native.Casts.Count(c => c.Action == 18333) == 2, "Slice double rect first event removes one side");
            f.Effect(10, 18333); f.Effect(11, 18334);
            f.Change(31, a => a with { Dead = true, Cast = f.Spell(18333, 12) }); f.Frame(12);
            f.Change(31, a => a with { Cast = null }); f.Frame(13);
            f.Actors.RemoveAll(a => a.Id is 30 or 31 or 32); f.Frame(14);
            var before = f.Native.Casts.ToArray();
            f.Frame(100);
            Check(before.SequenceEqual(f.Native.Casts), "Slice no TTL cast Finish death or destruction bamboo cleanup");
            f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 9 }); f.Frame(101);
            f.Effect(102, 18333);
            Check(before.SequenceEqual(f.Native.Casts), "Slice mismatched point preserves pending AOEs");
            f.Change(20, a => a with { Position = point }); f.Frame(103);
            f.Effect(104, 18333);
            Check(!f.Native.Casts.Any(c => c.Action == 18333), "Slice last matching rectangle consumed");
        }
    }

    private static void SliceCharge()
    {
        using var f = SliceFixture();
        f.Change(20, a => a with { Cast = f.Spell(18335, point: f.Center + Vector3.UnitZ * 8) });
        f.Frame(0);
        var first = f.Native.Casts.Single();
        Check(first.Shape is MasterPlayer.Spatial.SafeZone.RayRectangleTemplate { Length: > 13 },
            "Slice charge includes additional front length from unquantized delta");
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitZ * 7, Rotation = 1.7f }); f.Frame(.1);
        Check(f.Native.Casts.Single().Origin == first.Origin && f.Native.Casts.Single().Rotation == first.Rotation,
            "Slice charge start locked origin and direction");
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        Check(f.Native.Casts.Count == 0, "Slice charge cancellation consumes original caster");
        for (var i = 0; i < 99; ++i)
            f.Actors.Add(Cll1Fixture.Actor((ulong)(200 + i), 0x25AC, f.Center)
                with { Cast = f.Spell(i % 2 == 0 ? 18335u : 18336u, 1, 110 - i, f.Center + Vector3.UnitX * 4) });
        f.Frame(1);
        Check(f.Native.Casts.Count == 99 && f.Native.Casts[0].Source.Actor.Id == 298,
            "Slice sorts precisely when 99th caster added");
        f.Actors.Add(Cll1Fixture.Actor(400, 0x25AC, f.Center)
            with { Cast = f.Spell(18335, 2, 1, f.Center + Vector3.UnitX * 4) }); f.Frame(2);
        Check(f.Native.Casts[^1].Source.Actor.Id == 400, "Slice 100th caster appends without another sort");
        f.Change(200, a => a with { Cast = null }); f.Frame(3);
        Check(f.Native.Casts.Count == 99 && f.Native.Casts.All(c => c.Source.Actor.Id != 200),
            "Slice grouped Finish removes matching caster rather than FIFO");
    }
}
