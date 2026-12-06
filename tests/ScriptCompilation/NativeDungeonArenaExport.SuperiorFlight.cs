using System.Reflection;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunSuperiorFlight(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        var type = assembly.GetType("BossMod.Shadowbringers.Alliance.A22SuperiorFlightUnits.A22SuperiorFlightUnits", true)!;
        dynamic bounds = type.GetField("ArenaShape", BindingFlags.Static | BindingFlags.Public)!.GetValue(null)!;
        var output = new StringBuilder("// Generated from real A22SuperiorFlightUnits resolved arena and source Offset(-1.5f).\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class SuperiorFlightArena\n{\n");
        WriteAllianceBounds(output, (object)bounds, (object)bounds.Center, "Ground");
        dynamic polygon = bounds.Polygon;
        object inset = polygon.Offset(-1.5f);
        WriteAllianceBounds(output, new { Polygon = inset, Radius = (float)bounds.Radius }, (object)bounds.Center, "BaitInset");
        output.Append("}\n");
        File.WriteAllText(destination, output.ToString(), new UTF8Encoding(false));
    }
}
