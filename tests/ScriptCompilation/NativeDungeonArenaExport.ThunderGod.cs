using System.Reflection;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunThunderGod(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        var type = assembly.GetType("BossMod.Stormblood.Alliance.A33ThunderGod.A33ThunderGod", true)!;
        dynamic bounds = type.GetField("arena", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var center = Activator.CreateInstance(assembly.GetType("BossMod.WPos", true)!, [-600f, -600f])!;
        var output = new StringBuilder("// Generated from real A33ThunderGod resolved arena using --thundergod-arena.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class ThunderGodArena\n{\n");
        // MiniArena uses the explicit module center, not Bounds' asymmetric automatic center.
        WriteAllianceBounds(output, (object)bounds, center, "Ground");
        output.Append("}\n");
        File.WriteAllText(destination, output.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Module center=(-600,-600); Bounds automatic center=({(float)bounds.Center.X:R},{(float)bounds.Center.Z:R}).");
    }
}
