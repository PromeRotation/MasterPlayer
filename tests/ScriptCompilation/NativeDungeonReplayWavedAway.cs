using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunWavedAway(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.fate.wavedaway";
        var center = new Vector3(100,10,100);
        object? Read(object value,string name) => ReadQuestReplay(value,name);
        object[] Items(object value,string name) => ((IEnumerable)Read(value,name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID],"Script")!;
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object Npc(ulong source=20,uint action=0,double at=0,Vector3? position=null,Vector3? location=null)
        {
            JsonNode? cast = action==0 ? null : JsonSerializer.SerializeToNode(Cast(action,3,location??center,.4f,100,at));
            if (cast != null) { cast["IsSpell"]=true; cast["TotalTime"]=3f; }
            return Actor(source,0x233C,position??center,cast:cast,subKind:5);
        }
        object[] Initial(params object[] helpers) => [
            Actor(1,0x4B1F,center,combat:true,subKind:5),Actor(100,0,center+Vector3.UnitX*8),..helpers];
        string World(double at,IEnumerable<object> actors,bool full=false)
            => JsonSerializer.Serialize(new { t=at,kind="WorldFrame",data=new {
                Full=full,Territory=1346,LocalPlayerId=100,SourcePlayerId=100,AllowedFateId=2077,
                ActiveFate=new { Id=2077,Center=Pose(center),Radius=40 },Actors=actors.ToArray(),
                Party=new[] {new {Slot=0,EntityId=100UL}} }});
        string Effect(double at) => JsonSerializer.Serialize(new {
            t=at,kind="ActionEffect",type="MasterPlayer.Scripting.NativeActionEffectEvent",
            data=new {SourceId=20UL,ActionType=1,ActionId=47388,GlobalSequence=77,TargetIndex=0,MainTargetId=0UL}});
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount==0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage=="",
                $"WavedAway routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        object[] Shown() => previews().Where(p=>((string)Read(p,"Id")!).Contains("crescent/aoe/")).ToArray();
        int Goals() => Items(Snapshot(),"GoalAreas").Length;
        void Release()
        {
            var hints=Read(Script(),"Hints")!;
            Check(!(bool)Read(Read(hints,"_facing")!,"_hasRequest")! && (ulong)Read(hints,"target")! == 0,
                "WavedAway replay prevents PR requests");
            stop();
            Check(dangers()==0 && Goals()==0 && previews().Length==0
                && Read(Snapshot(),"ArenaBoundary")==null,"WavedAway owner releases all output");
        }
        var events=new List<string> {Header(1346),World(0,Initial(Npc(action:47387)),true),
            World(1,[Npc()]),World(20,[])};
        for(var i=0;i<8;++i)
        {
            var sign=i<4?-1:1;
            events.Add(World(21+i,[Npc(position:center+Vector3.UnitX*sign*(5+5*(i%4)))]));
            events.Add(Effect(21.01+i));
        }
        events.Add(World(30,[Npc(action:47385,at:30)]));
        events.Add(World(31,[Npc()]));
        events.Add(World(32,[Npc(action:47386,at:32)]));
        events.Add(World(33,[Npc()]));
        events.Add(World(40,[]));
        Check((bool)manager.IsScriptEnabled(ID),"WavedAway entry default discovered");
        load(ID,events);
        Seek(.1);
        Check(Shown().Length==5 && dangers()==1 && Goals()==0,
            "WavedAway initial storm plus four display-only waves and skipped binary goal");
        foreach(var action in new uint[]{47383,47386,47385,47387,47388})
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent {SourceId=20,ActionId=(ushort)action}),
                "WavedAway action takeover "+action);
        Seek(1.1); Check(Shown().Length==4 && dangers()==2,"WavedAway actual Finish enables only two current waves");
        Seek(20.1); Check(Shown().Length==4 && dangers()==2,"WavedAway cached waves have no timeout");
        Seek(24.1); Check(Shown().Length==2 && dangers()==1,"WavedAway four same-sequence effects retire one side");
        Seek(28.1); Check(Shown().Length==0 && dangers()==0,"WavedAway paired lines retire after eight coordinate effects");
        Seek(30.1); Check(Shown().Length==1 && dangers()==1
            && (Vector4?)Read(Shown()[0],"Color")==new Vector4(1,1,0,1),"WavedAway puddle danger color");
        Seek(32.1); Check(Items(Script(),"PredictedDamage").Length==1,"WavedAway raidwide diagnostic only");
        Seek(.1); Check(Shown().Length==5 && dangers()==1,"WavedAway reverse Seek reconstructs cold wave risk");
        Release();
        var normal=new Vector3((float)Math.Cos(.4f),0,-(float)Math.Sin(.4f));
        var starts=Enumerable.Range(0,3).Select(i=>Npc((ulong)(20+i),47387,location:center+normal*(i-1)*4)).ToArray();
        load(ID,[Header(1346),World(0,Initial(starts),true),World(1,Enumerable.Range(20,3).Select(i=>Npc((ulong)i))),
            World(5,[])]);
        Seek(.1); Check(Goals()>0 && Shown().Length==15 && dangers()==3,"WavedAway sampled strong overlap goal is separate from wave displays");
        Seek(1.6); Check(Goals()==0 && Shown().Length==12 && dangers()==6,"WavedAway goal reevaluation and three finished sets");
        Release();
        Console.WriteLine("PASS native Crescent WavedAway actual DLL five components");
    }
}
