using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunVariantDrakes(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.variant.v10drakes";
        var center = new Vector3(272.09f, 0, 55.15f);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Boss(uint hp = 1000, bool dead = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(1, 0x3CD8, center, combat: true, dead: dead, subKind: 5,
                objectIndex: 2, isEnemy: true))!;
            node["Hp"] = hp;
            return node;
        }
        object Relative(ulong id, uint oid, bool dead = false, bool casting = false)
        {
            var spell = casting ? JsonSerializer.SerializeToNode(Cast(30678, 3, center, .47f, 100, 1)) : null;
            if (spell != null) { spell["IsSpell"] = true; spell["TotalTime"] = 3; }
            return Actor(id, oid, center + Vector3.UnitZ * (id - 29), dead: dead, cast: spell, subKind: 5,
                objectIndex: (ushort)(id * 2), isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1069, at, actors, full, removed: removed, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"VariantDrakes routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "VariantDrakes entry is discovered and enabled");
        load(ID, [Header(1069), World(0, [Boss(), Relative(30, 0x3CD9), Relative(31, 0x3CDA),
                Relative(32, 0x3CDB), Relative(33, 0x3CDC), Actor(100, 0, center + Vector3.UnitX * 10)], true),
            World(1, [Relative(30, 0x3CD9, casting: true)]),
            World(2, [Boss(0)]), World(3, [Boss(0, true), Relative(30, 0x3CD9)]),
            World(4, [], removed: [30]), World(5, [Relative(30, 0x3CD9)]),
            World(6, [Relative(31, 0x3CDA, true), Relative(32, 0x3CDB, true), Relative(33, 0x3CDC, true)]),
            World(8, [])]);
        Seek(1.1);
        Check(dangers() == 1 && previews().Length > 0
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 30, ActionId = 30678 }),
            "VariantDrakes actual DLL cone and action takeover");
        Check((ulong)Read(Script(), "PlannedTargetId")! == 1, "VariantDrakes production target starts with father");
        Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Fater -> mother -> brother -> sister -> drakeling") == true,
            "VariantDrakes global hint survives production output");
        Seek(2.1);
        Check((bool)Read(Model(), "Active")!, "VariantDrakes HP0 without Dead retains phase");
        Seek(3.1);
        Check((bool)Read(Model(), "Active")! && dangers() == 0, "VariantDrakes father death keeps family phase and Finish clears cone");
        Check((ulong)Read(Script(), "PlannedTargetId")! == 30, "VariantDrakes production target advances to mother");
        Seek(5.1);
        Check((bool)Read(Read(Model(), "DrakeMother")!, "Destroyed")!
            && previews().Count(p => ((string)Read(p, "Id")!).Contains("/control/enemy/")) == 3,
            "VariantDrakes old destroyed mother stays cached and replacement is not drawn");
        Check((ulong)Read(Script(), "PlannedTargetId")! == 31, "VariantDrakes production target advances past destroyed original mother");
        Seek(6.1);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0
            && !previews().Any(p => ((string)Read(p, "Id")!).Contains("/control/enemy/")),
            "VariantDrakes ends on original family even with replacement mother alive");
        Seek(1.1);
        Check(dangers() == 1 && !(bool)Read(Read(Model(), "DrakeMother")!, "Destroyed")!,
            "VariantDrakes reverse Seek restores original family");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "VariantDrakes replay preserves execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
            "VariantDrakes owner releases cone and arena");
        Console.WriteLine("PASS native VariantDrakes actual DLL original family and cone");
    }
}
