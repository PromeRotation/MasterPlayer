using System.Numerics;
using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.MechanicRuntime;

internal static partial class BozjaRegression
{
    private static void RunForkedNormalNecrophobia(Action<string, Action> run)
    {
        run("ForkedNormalNecrophobia source ten shapes hot cold and circle completion", ForkedNormalStandard);
        run("ForkedNormalNecrophobia source five ordered treads primary origin effect wave and risk promotion", ForkedNormalWaves);
        run("ForkedNormalNecrophobia source canceled Finish keeps queue strict TTL and new Start replacement", ForkedNormalCancel);
    }

    private static CastrumFixture ForkedNormalFixture(bool combat=true)
        => new(combat,alliance:ForkedNormalNecrophobiaCatalog.Definition) {ContentFinderOverride=1093};

    private static void ForkedNormalStandard()
    {
        foreach(var cold in new[]{false,true})
        {
            using var f=ForkedNormalFixture(!cold);
            f.Change(20,a=>a with {Cast=f.Spell(47455)});f.Frame(0);
            if(cold){f.Change(1,a=>a with {InCombat=true});f.Frame(.7);}
            for(var x=-25f;x<25;x+=.731f)
                for(var z=-25f;z<25;z+=.827f)
                    Check(f.Source!.Arena.InBounds(new(f.Center.X+x,f.Center.Z+z))==
                        f.Native.Arena.Contains(f.Center+new Vector3(x,0,z),0),"ForkedNormal circle23.9");
            var at=1d;
            foreach(var action in f.Native.Definition.Rules[0].Actions)
            {
                f.Change(20,a=>a with {Cast=f.Spell(action,at,point:f.Center+Vector3.UnitZ*5)});f.Frame(at);
                f.Change(20,a=>a with {Position=f.Center+Vector3.UnitX*4,Rotation=1.4f});f.Frame(at+.1);
                f.Change(20,a=>a with {Cast=null});f.Frame(at+.2);at+=1;
            }
            Check(!f.Native.Navigation(f.NativeViewer).Any(),"ForkedNormal ElectricBoundary has no hazard navigation");
            f.Change(1,a=>a with {Dead=true});f.Frame(at);
            Check(f.Native.Completed&&f.Source==null,"ForkedNormal default phase ends before unreachable UpdateModule reset");
        }
    }

    private static void ForkedNormalWaves()
    {
        using var f=ForkedNormalFixture();
        f.Change(1,a=>a with {Position=f.Center+Vector3.UnitX*2});
        f.Change(20,a=>a with {Position=f.Center+Vector3.UnitX*6,Cast=f.Spell(47477,point:f.Center+Vector3.UnitZ*30)});
        f.Frame(0);
        var views=f.Native.Visible(f.NativeViewer).ToArray();
        Check(views.Length==5&&views[0].Cast.Origin==f.Center+Vector3.UnitX*2
            &&views.Count(a=>a.Danger&&a.Risky)==1,"ForkedNormal primary position and central-only first wave");
        f.Effect(5.31,47477);
        views=f.Native.Visible(f.NativeViewer).ToArray();
        Check(views.Length==4&&views.Count(a=>a.Risky&&a.Danger)==2,"ForkedNormal central effect promotes both first side strips");
        f.Effect(5.32,47477);
        Check(f.Native.Visible(f.NativeViewer).Count()==4,"ForkedNormal duplicate helper event has no premature wave");
        f.Effect(7.41,47478);
        views=f.Native.Visible(f.NativeViewer).ToArray();
        Check(views.Length==2&&views.All(a=>a.Danger&&a.Risky),"ForkedNormal first helper effect consumes complete two-strip wave");
        f.Effect(9.51,47478);
        Check(!f.Native.Visible(f.NativeViewer).Any(),"ForkedNormal second effect consumes final wave");
    }

    private static void ForkedNormalCancel()
    {
        using var f=ForkedNormalFixture(false);
        f.Change(20,a=>a with {Cast=f.Spell(47477,point:f.Center+Vector3.UnitZ*30)});f.Frame(0);
        f.Change(1,a=>a with {InCombat=true});f.Frame(2);
        f.Change(20,a=>a with {Cast=null});f.Frame(2.1);
        Check(f.Native.Visible(f.NativeViewer).Count()==5,"ForkedNormal canceled Finish retains ordered preview");
        f.Frame(6.301);
        Check(f.Native.Visible(f.NativeViewer).Count()==4
            &&f.Native.Visible(f.NativeViewer).Count(a=>a.Risky)==2,"ForkedNormal strict TTL promotes first remaining side wave");
        f.Frame(10.501);
        Check(!f.Native.Visible(f.NativeViewer).Any(),"ForkedNormal all waves expire after one second");
        f.Change(20,a=>a with {Cast=f.Spell(47477,11)});f.Frame(11);
        f.Actors.Add(Cll1Fixture.Actor(30,0x233C,f.Center) with {Cast=f.Spell(47477,12,total:3)});f.Frame(12);
        Check(f.Native.Visible(f.NativeViewer).Count()==5,"ForkedNormal new caster replaces all pending waves");
        f.Change(20,a=>a with {Cast=null});f.Frame(12.1);
        Check(f.Native.Visible(f.NativeViewer).Count()==5,"ForkedNormal older caster Finish does not clear replacement");
    }
}
