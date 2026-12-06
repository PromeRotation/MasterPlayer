using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;

internal static partial class NativeDungeonArenaExport
{
    public static void RunThaliak(string runtimePath, string destination)
    {
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(runtimePath));
        var config = assembly.GetType("BossMod.Service", true)!.GetField("Config")!.GetValue(null)!;
        config.GetType().GetMethod("Initialize")!.Invoke(config, null);
        const string NS = "BossMod.Endwalker.Alliance.A31Thaliak.";
        const BindingFlags FLAGS = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var border = assembly.GetType(NS + "TetraktysBorder", true)!;
        dynamic bounds = border.GetField("TriangleBounds", FLAGS)!.GetValue(null)!;
        dynamic center = border.GetField("NormalCenter", FLAGS)!.GetValue(null)!;
        dynamic transition = border.GetField("transition", FLAGS)!.GetValue(null)!;
        object polygon = transition.GetCombinedPolygon(center);
        var arenas = new StringBuilder("// Generated from real A31Thaliak boolean polygons using --thaliak-data.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.Geometry;\n\n"
            + "namespace MasterPlayer.Mechanics.Dungeons;\n\ninternal static class ThaliakArenas\n{\n");
        WriteAllianceBounds(arenas, (object)bounds, (object)bounds.Center, "Triangle");
        WriteAllianceBounds(arenas, new { Polygon = polygon, Radius = 24f }, (object)center, "Warning");
        arenas.Append("}\n");
        File.WriteAllText(Path.Combine(destination, "ThaliakArenas.cs"), arenas.ToString(), new UTF8Encoding(false));

        var kosmos = assembly.GetType(NS + "TetraktuosKosmos", true)!;
        var combos = (Array)kosmos.GetField("combos", FLAGS)!.GetValue(null)!;
        var angles = (Array)kosmos.GetField("Angles", FLAGS)!.GetValue(null)!;
        if (combos.Length != 30 || angles.Length != 8) throw new InvalidOperationException("Unknown Thaliak pattern layout");
        var output = new StringBuilder("// Generated from actual A31Thaliak TetraktuosKosmos fields using --thaliak-data.\n"
            + "using System.Numerics;\nusing MasterPlayer.Spatial.SafeZone;\n\n"
            + "namespace MasterPlayer.Mechanics.Bozja;\n\ninternal static class ThaliakPatterns\n{\n"
            + "    internal static readonly (GeometryTemplate Shape, Vector3 Position, float Rotation)[] Combos =\n    [\n");
        foreach (ITuple entry in combos)
        {
            dynamic position = entry[1]!;
            dynamic angle = angles.GetValue((int)entry[2]!)!;
            var shape = entry[0]!;
            string template;
            if (shape.GetType().Name == "AOEShapeTriCone")
                template = FormattableString.Invariant($"new ThaliakTriConeTemplate({(float)((dynamic)shape).SideLength:R}f)");
            else if (shape.GetType().Name == "AOEShapeRect")
                template = FormattableString.Invariant($"RayRectangleTemplate.Symmetric({2 * (float)((dynamic)shape).HalfWidth:R}f, {(float)((dynamic)shape).LengthFront:R}f)");
            else throw new InvalidOperationException("Unknown Thaliak pattern shape " + shape.GetType().FullName);
            output.Append(FormattableString.Invariant($"        ({template}, new({(float)position.X:R}f, 0, {(float)position.Z:R}f), {(float)angle.Rad:R}f),\n"));
        }
        output.Append("    ];\n}\n");
        File.WriteAllText(Path.Combine(destination, "ThaliakPatterns.cs"), output.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"Exported Thaliak triangle, transition and {combos.Length} exact source combinations.");
    }
}
