using System.Reflection;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunHeavyFlight(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        var type = assembly.GetType("BossMod.Shadowbringers.Alliance.A23HeavyArtilleryUnit.A23HeavyArtilleryUnit", true)!;
        dynamic bounds = type.GetField("arena", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var output = new StringBuilder("// Generated from real A23HeavyArtilleryUnit resolved DonutV arena.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class HeavyFlightArena\n{\n");
        WriteAllianceBounds(output, (object)bounds, (object)bounds.Center, "Ground");
        output.Append("}\n");
        File.WriteAllText(destination, output.ToString(), new UTF8Encoding(false));
    }
}
