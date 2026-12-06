using System.Numerics;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Spatial.SafeZone;

internal static partial class BozjaRegression
{
    private static void RunCrescentMouths(Action<string, Action> run)
    {
        run("Crescent Mouths source all validated actions boundary and raidwide", CrescentMouthsOrdinary);
        run("Crescent Mouths source side lashes actor rotation replacement Finish death and strict expiry", CrescentMouthsLashes);
        run("Crescent Mouths source venom pulse duplicate recovery final window and live puddles", CrescentMouthsVenom);
    }

    private static void CrescentMouthsOrdinary()
    {
        using var f = CrescentCEFixture(CrescentMouthsCatalog.Definition);
        f.Frame(0);
        var time = .1d;
        foreach (var action in CrescentMouthsCatalog.Definition.Rules.Single(r => r.Component == "ManyMouthsAOEs").Actions)
        {
            f.Change(20, a => a with { Cast = f.Spell(action, time, total: 2) });
            f.Frame(time);
            DisplacementEffect(f, time += 2.3d, action);
            f.Change(20, a => a with { Cast = null }); f.Frame(time += .1d);
            time += 11;
            f.Frame(time);
        }
        f.Change(20, a => a with { Cast = f.Spell(0xB87F, time, total: 2) }); f.Frame(time);
        f.Change(20, a => a with { Cast = null }); f.Frame(time + .1d);
    }

    private static void CrescentMouthsLashes()
    {
        using var f = CrescentCEFixture(CrescentMouthsCatalog.Definition);
        f.Frame(0);
        f.Change(20, a => a with { Rotation = .713f, Cast = f.Spell(0xB875, .1, total: 2) with { Rotation = -1.93f } });
        f.Frame(.1);
        var lash = f.Native.CrescentLashes.Visible(f.Native.Now).Single();
        Check(lash.Rotation == .713f - MathF.PI / 2, "Side lash locks actor rotation instead of packet rotation");
        f.Change(20, a => a with { Position = f.Center + Vector3.UnitX * 7, Rotation = 1.9f, Cast = null });
        f.Frame(.2);
        Check(ReferenceEquals(lash, f.Native.CrescentLashes.Visible(f.Native.Now).Single()), "Finish preserves locked lash");
        f.Change(20, a => a with { Dead = true }); f.Frame(.3);
        Check(f.Native.CrescentLashes.Visible(f.Native.Now).Count() == 1, "Death does not clear SideLashes");
        f.Frame(4.4);
        f.Frame(4.4001);
        Check(!f.Native.CrescentLashes.Visible(f.Native.Now).Any(), "Side lash strict activation plus two timeout");
        f.Change(20, a => a with { Dead = false, Cast = f.Spell(0xC241, 5, total: 2) }); f.Frame(5);
        DisplacementEffect(f, 5.1, 0xB875);
        Check(f.Native.CrescentLashes.Visible(f.Native.Now).Count() == 1, "Opposite AID cannot consume lash");
        DisplacementEffect(f, 5.2, 0xC241);
        Check(!f.Native.CrescentLashes.Visible(f.Native.Now).Any(), "Matching event removes lash before cast finish");
    }

    private static void CrescentMouthsVenom()
    {
        using var f = CrescentCEFixture(CrescentMouthsCatalog.Definition);
        f.Frame(0);
        f.Change(20, a => a with { Cast = f.Spell(0xB870, .1, total: 2) }); f.Frame(.1);
        var first = f.Native.CrescentVenom.Visible(f.Native.Now).Single();
        Check(first.Activation == START.AddSeconds(.1).AddSeconds((double)(2f + .3f) + 2.45f),
            "Venom first prediction preserves float cast offset ordering");
        f.Change(20, a => a with { Cast = null }); f.Frame(.2);
        for (var i = 0; i < 8; ++i)
        {
            var time = 1d + i * .1d;
            f.Frame(time, packet: new MechanicEventActionEffect(20, 1, 0xB871, 0, 0, default, 999, 0, 0, []),
                native: () => f.Region.Effect(20, 0xB871, globalSequence: 999));
        }
        Check(!f.Native.CrescentVenom.Visible(f.Native.Now).Any(), "Repeated nonzero sequence consumes all eight pulses");
        DisplacementEffect(f, 2, 0xB871);
        Check(((CircleTemplate)f.Native.CrescentVenom.Visible(f.Native.Now).Single().Shape).Radius == 7.5f,
            "Missing-start event recovers Pulse1");
        f.Change(20, a => a with { Dead = true }); f.Frame(2.1);
        Check(f.Native.CrescentVenom.Visible(f.Native.Now).Any(), "Venom retains source forecast through death");
        f.Frame(5.07);
        f.Frame(5.0701);
        Check(!f.Native.CrescentVenom.Visible(f.Native.Now).Any(), "Venom strict expiry follows event clock");
        f.Actors.Add(Cll1Fixture.Actor(30, 0x4BCD, Vector3.Zero)); f.Frame(6);
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitX * 30, Rotation = .5f }); f.Frame(6.1);
        f.Change(30, a => a with { Position = f.Center + Vector3.UnitX * 30.001f }); f.Frame(6.2);
        f.Change(30, a => a with { Position = f.Center, Dead = true }); f.Frame(6.3);
        f.Change(30, a => a with { Dead = false }); f.Frame(6.4);
        f.Actors.RemoveAll(a => a.Id == 30); f.Frame(6.5);
    }
}
