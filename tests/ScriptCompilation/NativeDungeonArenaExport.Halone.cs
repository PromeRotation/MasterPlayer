using System.Reflection;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunHalone(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        var moduleType = assembly.GetType("BossMod.Endwalker.Alliance.A23Halone.A23Halone", true)!;
        var componentType = assembly.GetType(moduleType.Namespace + ".Octagons", true)!;
        const BindingFlags FLAGS = BindingFlags.Static | BindingFlags.NonPublic;
        var shapes = (Array)componentType.GetField("shapes", FLAGS)!.GetValue(null)!;
        var baseArena = componentType.GetField("baseArena", FLAGS)!.GetValue(null)!;
        dynamic center = moduleType.GetField("ArenaCenter")!.GetValue(null)!;
        var shapeType = assembly.GetType("BossMod.Shape", true)!;
        var boundsType = assembly.GetType("BossMod.ArenaBoundsCustom", true)!;
        var output = new StringBuilder("// Generated from real A23Halone Octagons boolean polygons using --halone-arenas.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class HaloneArenas\n{\n");
        for (var mask = 0; mask < 8; ++mask)
        {
            var indices = Enumerable.Range(0, 3).Where(i => (mask & (1 << i)) != 0).ToArray();
            var inner = Array.CreateInstance(shapeType, indices.Length);
            var outer = Array.CreateInstance(shapeType, indices.Length);
            for (var i = 0; i < indices.Length; ++i)
            {
                inner.SetValue(shapes.GetValue(indices[i] * 2), i);
                outer.SetValue(shapes.GetValue(indices[i] * 2 + 1), i);
            }
            dynamic bounds = Activator.CreateInstance(boundsType,
                [baseArena, outer, inner, .5f, 1f, false, 0f, false, false, null])!;
            WriteAllianceBounds(output, (object)bounds, (object)bounds.Center, "Layout" + mask);
        }
        dynamic warning = componentType.GetField("customShape", FLAGS)!.GetValue(null)!;
        object polygon = warning.GetCombinedPolygon(center);
        WriteAllianceBounds(output, new { Polygon = polygon, Radius = 29.5f }, (object)center, "Warning");
        output.Append("}\n");
        File.WriteAllText(destination, output.ToString(), new UTF8Encoding(false));
    }
}
