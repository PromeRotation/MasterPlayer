using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunForkedAevis(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.crescent.ftme1twoheadedaevis";
        var center = new Vector3(-900, 0, 700);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single(e => (bool)Read(e, "IsForkedAevis")!);
        object Primary(bool dead = false) => Actor(1, 0x4C18, center, targetable: false, dead: dead, subKind: 5);
        object Head(bool combat = false) => Actor(30, 0x4C19, center, combat: combat, subKind: 5);
        object Caster(bool casting = false) 
        {
            var cast = casting ? JsonSerializer.SerializeToNode(Cast(47685, 5, center + Vector3.UnitX * 5, .7f, 100, 1)) : null;
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(20, 0x233C, center, cast: cast, subKind: 5);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1346, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Icon(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 100UL, TargetId = 101UL, MarkerId = 0x2D3U, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"ForkedAevis routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "ForkedAevis discovered default enabled");
        load(ID, [Header(1346), World(0, [Primary(), Head(), Actor(31,0x4C1A,center,dead:true,targetable:false),
                Caster(), Actor(40,0x4C1B,center,tethers:[new {Id=(ushort)0x19B,TargetId=100UL}]),
                Actor(41,0x4C1F,center+Vector3.UnitX*2), Actor(42,0x4C20,center+Vector3.UnitZ*3),
                Actor(100,0,center), Actor(101,0,center+Vector3.UnitX*40)],true),
            World(1,[Head(true),Caster(true)]), Icon(1.2),
            World(2,[Caster()]), World(4,[Primary(dead:true)]), World(6,[])]);
        Seek(.1);
        Check(!(bool)Read(Model(),"Active")! && previews().Count(p=>((string)Read(p,"Id")!).Contains("/forkedmagic/head/"))==2
            && !previews().Any(p=>((string)Read(p,"Id")!).Contains("/forkedmagic/enemy")),
            "ForkedAevis draws only two heads including dead untargetable without primary");
        Seek(1.3);
        Check((bool)Read(Model(),"Active")! && dangers()==6 && Items(Model(),"forkedAevisCross").Length==4,
            "ForkedAevis head pull and validated plus four duplicate cross source entries");
        var mahjong=Items(Model(),"forkedMahjong");
        Check(mahjong.Length==2 && (bool)Read(mahjong[0],"Danger")! && !(bool)Read(mahjong[0],"Risky")!
            && (bool)Read(mahjong[1],"Risky")! && (Vector3)Read(mahjong[1],"Origin")! == center+Vector3.UnitX*2,
            "ForkedAevis cold thunder tether icon actor and independent delayed Risky colors");
        foreach(var action in new ushort[] {47639,47640,50727,47629,47641,50728,47630,47685,47686,47703,47702,50697,50698,47706,47707,49720})
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent {SourceId=20,ActionId=action}),
                "ForkedAevis consumed action "+action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent {SourceId=20,ActionId=47643}),
            "ForkedAevis unused DisplacementBreath not claimed");
        Seek(2.2);
        Check(dangers()==1 && Items(Model(),"forkedMahjong").Length==2,
            "ForkedAevis Finish clears both cross components but preserves delayed Mahjong");
        Seek(4.2);
        Check((bool)Read(Model(),"Completed")! && dangers()==0 && previews().Length==0,
            "ForkedAevis primary completion ends even when combat head remains alive");
        Seek(1.3);
        Check(Items(Model(),"forkedMahjong").Length==2 && dangers()==6,"ForkedAevis reverse Seek restores cached colors and events");
        var hints=Read(Script(),"Hints")!;
        Check(!(bool)Read(Read(hints,"_facing")!,"_hasRequest")! && (ulong)Read(hints,"target")! == 0,"ForkedAevis replay execution gate");
        stop();
        object snapshot=runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers()==0 && previews().Length==0 && Read(snapshot,"ArenaBoundary")==null,"ForkedAevis owner release");
        Console.WriteLine("PASS native ForkedAevis actual DLL head pull cross Mahjong cold tether and colors");
    }
}
