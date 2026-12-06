using System.Reflection;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunAzeyma(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        var moduleType = assembly.GetType("BossMod.Endwalker.Alliance.A13Azeyma.A13Azeyma", true)!;
        var changesType = assembly.GetType(moduleType.Namespace + ".ArenaChanges", true)!;
        dynamic normal = moduleType.GetField("NormalBounds")!.GetValue(null)!;
        dynamic triangle = changesType.GetField("triangleBounds", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        dynamic shape = changesType.GetField("triangleCutOut", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        dynamic center = moduleType.GetField("NormalCenter")!.GetValue(null)!;
        object warningPolygon = shape.GetCombinedPolygon(center);
        var output = new StringBuilder("// Generated from real A13Azeyma resolved arenas using --azeyma-arenas.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class AzeymaArenas\n{\n");
        WriteAllianceBounds(output, (object)normal, (object)normal.Center, "Normal");
        WriteAllianceBounds(output, (object)triangle, (object)triangle.Center, "Triangle");
        WriteAllianceBounds(output, new { Polygon = warningPolygon, Radius = 29.5f }, (object)center, "Warning");
        output.Append("}\n");
        File.WriteAllText(destination, output.ToString(), new UTF8Encoding(false));
    }
}
