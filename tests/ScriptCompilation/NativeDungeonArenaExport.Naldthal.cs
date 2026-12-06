using System.Reflection;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunNaldthal(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        var moduleType = assembly.GetType("BossMod.Endwalker.Alliance.A14Naldthal.A14Naldthal", true)!;
        dynamic arena = moduleType.GetField("arena", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var output = new StringBuilder("// Generated from real A14Naldthal resolved arena using --naldthal-arena.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class NaldthalArena\n{\n");
        WriteAllianceBounds(output, (object)arena, (object)arena.Center, "Normal");
        output.Append("}\n");
        File.WriteAllText(destination, output.ToString(), new UTF8Encoding(false));
    }
}
