using System.Numerics;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;

internal static partial class BozjaRegression
{
    private static void RunForkedAevis(Action<string, Action> run)
    {
        run("ForkedAevis source sixteen action shapes location targeting and head pull", ForkedAevisStandard);
        run("ForkedAevis source four cross shared replacement and any Finish", ForkedAevisCross);
        run("ForkedAevis source Mahjong cold colors icon actor conduit cutoff fixed risk and strict TTL", ForkedAevisMahjong);
    }

    private static CastrumFixture ForkedAevisFixture(bool combat = true)
        => new(combat, alliance: ForkedAevisCatalog.Definition) { ContentFinderOverride = 1114 };

    private static void ForkedAevisStandard()
    {
        using var f = ForkedAevisFixture(false);
        f.Change(1, a => a with { Targetable = false });
        f.Actors.Add(Cll1Fixture.Actor(30,0x4C19,f.Center) with { InCombat = true });
        f.Actors.Add(Cll1Fixture.Actor(31,0x4C1A,f.Center) with { Dead = true, Targetable = false });
        f.Frame(0);
        Check(f.Native.Active && f.Native.ForkedMagicEnemies().Select(a => a.Actor.Id).SequenceEqual(new ulong[] { 30,31 }),
            "ForkedAevis heads independently pull and display dead untargetable head without primary");
        var at = 1d;
        foreach (var action in ForkedAevisCatalog.Definition.Rules[0].Actions)
        {
            f.Change(20,a=>a with { Position=f.Center + Vector3.UnitX*3,
                Cast=f.Spell(action,at,point:f.Center+Vector3.UnitZ*7) });f.Frame(at);
            var cast=f.Native.Visible(f.NativeViewer).First(a=>a.Cast.Rule.Component=="TwoHeadedAevisAOEs").Cast;
            Check(cast.Origin==(ForkedAevisCatalog.LocationTargeted(action) ? f.Center+Vector3.UnitZ*7 : f.Center+Vector3.UnitX*3),
                "ForkedAevis source location/caster origin "+action);
            f.Change(20,a=>a with {Position=f.Center+Vector3.UnitX*8,Rotation=1.7f});f.Frame(at+.1);
            f.Change(20,a=>a with {Cast=null});f.Frame(at+.2);
            at+=1;
        }
        f.Change(1,a=>a with {Hp=0});f.Frame(at);
        Check(f.Native.Completed,"ForkedAevis primary HP0 completes even with living combat head");
    }

    private static void ForkedAevisCross()
    {
        using var f=ForkedAevisFixture();
        f.Change(20,a=>a with {Cast=f.Spell(47685,point:f.Center+Vector3.UnitX*9)});f.Frame(0);
        Check(f.Native.Visible(f.NativeViewer).Count()==5,"ForkedAevis base rectangle plus all four cross entries retained");
        f.Actors.Add(Cll1Fixture.Actor(30,0x233C,f.Center+Vector3.UnitZ*4)
            with {Cast=f.Spell(47685,1)});f.Frame(1);
        Check(f.Native.Visible(f.NativeViewer).Count(a=>a.Cast.Rule.Component=="IceFlameCross")==4,
            "ForkedAevis newer caster replaces whole cross");
        f.Change(20,a=>a with {Cast=null});f.Frame(2);
        Check(!f.Native.Visible(f.NativeViewer).Any(a=>a.Cast.Rule.Component=="IceFlameCross"),
            "ForkedAevis older caster Finish clears newer cross");
    }

    private static void ForkedAevisMahjong()
    {
        using var f=ForkedAevisFixture(false);
        f.Change(100,a=>a with {Position=f.Center});
        f.Actors.Add(Cll1Fixture.Actor(40,0x4C1B,f.Center) with
            {Tethers=[new(0x19B,100)]});
        f.Actors.Add(Cll1Fixture.Actor(41,0x4C1F,f.Center+Vector3.UnitX*15));
        f.Actors.Add(Cll1Fixture.Actor(42,0x4C1F,f.Center+Vector3.UnitX*15.01f));
        f.Actors.Add(Cll1Fixture.Actor(43,0x4C20,f.Center+Vector3.UnitZ*2));
        f.Actors.Add(Cll1Fixture.Actor(44,0x4C1F,f.Center) with {Dead=true});
        f.Frame(0);f.Change(1,a=>a with {InCombat=true});f.Frame(1);
        void Icon(double at,uint icon,ulong actor=100)
            =>f.Frame(at,packet:new MechanicEventIcon(icon,101,actor),
                native:()=>f.Region.Icon(actor,icon,101));
        Icon(2,0x2D2);
        var views=f.Native.Visible(f.NativeViewer).ToArray();
        Check(views.Length==2 && views[0].Danger && views[0].Risky && views[1].Cast.Origin==f.Center+Vector3.UnitX*15,
            "ForkedAevis cold thunder cache includes exact15 conduit excludes other color dead and outside");
        f.Frame(3);Check(f.Native.Visible(f.NativeViewer).Count()==2,"ForkedAevis immediate icon equality plus1 survives");
        f.Frame(3.001);Check(!f.Native.Visible(f.NativeViewer).Any(),"ForkedAevis immediate mark expires after1 not comment17");
        // Untether does not erase the remembered color; targetID is deliberately another actor.
        f.Change(40,a=>a with {Tethers=[]});f.Frame(4);
        Icon(4,0x2D3);Icon(4,0x2D4);Icon(4,0x2D5);
        views=f.Native.Visible(f.NativeViewer).ToArray();
        Check(views.Length==6 && views.Where(a=>a.Danger).All(a=>!a.Risky)
            && views.Where(a=>!a.Danger).All(a=>a.Risky),
            "ForkedAevis delayed marks Danger nonRisky while conduit fans Risky");
        Check(views.Where(a=>a.Danger).Select(a=>a.Cast.Activation).SequenceEqual(new[]
            {START.AddSeconds(16.5),START.AddSeconds(16),START.AddSeconds(15.5)}),
            "ForkedAevis indices2/3/4 Start delays12.5/12/11.5");
        f.Frame(16.5);
        Check(f.Native.Visible(f.NativeViewer).Count()==6,"ForkedAevis delayed marks never promote before individual expiry");
        f.Frame(17.501);Check(!f.Native.Visible(f.NativeViewer).Any(),"ForkedAevis individual strict delayed expiry");
        for(var i=0;i<33;++i)
        {
            var target=(ulong)(2000+i);
            f.Frame(20+i*.01,packet:new MechanicEventTether(40,0x19B,target),
                native:()=>f.Region.Tether(40,0x19B,target));
        }
        Icon(21,0x2D2);
        views=f.Native.Visible(f.NativeViewer).ToArray();
        Check(views.Length==2 && views[1].Cast.Origin==f.Center+Vector3.UnitZ*2,
            "ForkedAevis cache above32 clears original thunder color and falls back to ice");
    }
}
