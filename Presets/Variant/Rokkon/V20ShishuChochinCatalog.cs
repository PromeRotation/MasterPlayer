using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class V20ShishuChochinCatalog
{
    internal const uint TerritoryId = 1137;
    private const float Scale = 1048576f;

    private static readonly Vector2[] WorldVertices =
    [
        new(701.34f, -29.85f), new(701.24f, -19.5f), new(701.24f, 6.28f), new(701.24f, 6.79f), new(700.88f, 7.17f),
        new(686.24f, 17.56f), new(685.38f, 17.77f), new(685.07f, 18.25f), new(685.05f, 18.76f), new(685.12f, 19.34f),
        new(684.91f, 19.86f), new(684.9f, 31.92f), new(684.92f, 32.74f), new(685.45f, 33f), new(717.76f, 33f),
        new(717.89f, 38.42f), new(717.69f, 38.92f), new(717.07f, 39.1f), new(716.79f, 39.54f), new(716.79f, 40.25f),
        new(717.39f, 40.49f), new(717.92f, 40.66f), new(719.73f, 40.7f), new(719.77f, 41.29f), new(719.77f, 41.89f),
        new(720.04f, 42.97f), new(722.02f, 43.22f), new(722.42f, 42.81f), new(722.65f, 42.32f), new(723.67f, 42.25f),
        new(724.17f, 41.99f), new(724.24f, 41.4f), new(724.26f, 40.9f), new(724.58f, 40.49f), new(725.11f, 40.48f),
        new(725.64f, 40.41f), new(726.42f, 40.1f), new(727.45f, 40.01f), new(731.44f, 39.98f), new(731.99f, 40.06f),
        new(731.99f, 41.06f), new(732.37f, 41.45f), new(733.64f, 41.45f), new(733.73f, 41.99f), new(733.86f, 42.5f),
        new(734.24f, 42.9f), new(738.37f, 49.46f), new(738.46f, 49.96f), new(738.46f, 54.6f), new(737.91f, 54.69f),
        new(737.35f, 54.69f), new(736.89f, 54.91f), new(736.62f, 55.36f), new(736.65f, 55.95f), new(736.7f, 56.49f),
        new(736.49f, 56.97f), new(736.48f, 58.6f), new(735.17f, 58.6f), new(734.84f, 59.02f), new(728.56f, 59.02f),
        new(728.19f, 58.61f), new(727.04f, 58.58f), new(726.53f, 58.61f), new(724.22f, 58.61f), new(724.22f, 58.02f),
        new(723.84f, 57.67f), new(722.67f, 57.68f), new(722.44f, 58.13f), new(721.66f, 58.57f), new(720.57f, 58.61f),
        new(720.57f, 56.06f), new(720.23f, 55.6f), new(719.5f, 55.58f), new(719.42f, 55.06f), new(719.11f, 54.64f),
        new(717.44f, 54.56f), new(716.89f, 54.37f), new(715.18f, 54.46f), new(714.15f, 54.69f), new(713.64f, 54.9f),
        new(713.52f, 55.53f), new(712.87f, 55.65f), new(712.46f, 55.97f), new(712.48f, 58.6f), new(711.35f, 58.6f),
        new(711.26f, 56.92f), new(711.26f, 55.81f), new(710.81f, 55.41f), new(710.2f, 55.29f), new(710.15f, 54.75f),
        new(709.91f, 54.27f), new(709.4f, 54.16f), new(708.87f, 54.08f), new(708.27f, 54.19f), new(707.74f, 54.25f),
        new(707.45f, 54.78f), new(707.24f, 55.31f), new(706.67f, 55.37f), new(706.15f, 55.37f), new(705.55f, 55.41f),
        new(705.3f, 55.86f), new(705.2f, 56.44f), new(703.71f, 56.44f), new(703.35f, 56.82f), new(703.25f, 57.36f),
        new(703.38f, 58.48f), new(702.82f, 58.61f), new(696.11f, 58.97f), new(695.6f, 58.78f), new(695.11f, 58.61f),
        new(691.34f, 58.61f), new(691.34f, 58f), new(690.92f, 57.59f), new(689.88f, 57.66f), new(689.6f, 58.09f),
        new(688.21f, 58.57f), new(687.52f, 58.61f), new(684.39f, 58.59f), new(684.28f, 57.09f), new(684.29f, 55.39f),
        new(683.98f, 54.94f), new(683.41f, 54.93f), new(683.33f, 54.41f), new(682.9f, 54.02f), new(681.06f, 54.1f),
        new(680.46f, 54.1f), new(680.21f, 53.64f), new(680.22f, 53.08f), new(680.31f, 52.49f), new(680.81f, 52.49f),
        new(681.13f, 52.06f), new(681.13f, 51.03f), new(680.67f, 50.75f), new(680.21f, 50.55f), new(683.2f, 50.47f),
        new(683.73f, 50.39f), new(683.91f, 49.84f), new(683.92f, 48.65f), new(683.89f, 48.15f), new(683.34f, 47.88f),
        new(682.77f, 47.84f), new(682.28f, 47.61f), new(682.29f, 46.4f), new(681.83f, 45.99f), new(681.34f, 45.84f),
        new(680.77f, 46.02f), new(680.2f, 45.83f), new(680.51f, 45.42f), new(682.8f, 45.32f), new(683.36f, 45.06f),
        new(683.54f, 44.58f), new(683.49f, 44.08f), new(683.55f, 43.52f), new(683.64f, 42.9f), new(683.74f, 41.22f),
        new(683.94f, 40.73f), new(684.99f, 40.56f), new(685.08f, 42.41f), new(685.45f, 42.86f), new(686.51f, 43.18f),
        new(687.03f, 43.32f), new(687.55f, 43.14f), new(689.22f, 43.06f), new(689.67f, 42.7f), new(689.67f, 42.14f),
        new(689.57f, 41.58f), new(689.54f, 41.03f), new(694.38f, 40.54f), new(694.47f, 41.4f), new(694.88f, 41.77f),
        new(695.85f, 41.77f), new(696.26f, 41.43f), new(696.22f, 40.55f), new(697.72f, 40.55f), new(698.46f, 40.71f),
        new(698.6f, 41.21f), new(700.16f, 42.65f), new(701.8f, 43.48f), new(702.15f, 43.07f), new(702.46f, 42.62f),
        new(705.33f, 42.63f), new(705.91f, 42.61f), new(706.18f, 43.6f), new(706.63f, 43.89f), new(707.39f, 43.89f),
        new(707.92f, 43.86f), new(708.13f, 44.32f), new(708.65f, 44.63f), new(709.16f, 44.57f), new(710.25f, 44.51f),
        new(710.8f, 44.3f), new(711.32f, 44.03f), new(711.58f, 43.54f), new(711.8f, 42.39f), new(711.91f, 40.84f),
        new(714.53f, 40.45f), new(714.88f, 40.07f), new(714.87f, 39.54f), new(714.41f, 39.24f), new(712.09f, 39.24f),
        new(711.44f, 39.11f), new(711.37f, 37.16f), new(710.86f, 36.88f), new(710.22f, 36.92f), new(709.14f, 36.92f),
        new(680.96f, 36.97f), new(680.96f, 22.45f), new(681.02f, 17.95f), new(680.54f, 17.66f), new(680.45f, 15.48f),
        new(680.97f, 15.39f), new(681.5f, 15.39f), new(681.85f, 14.94f), new(681.94f, 14.41f), new(681.94f, 13.85f),
        new(681.87f, 12.77f), new(681.44f, 12.46f), new(680.85f, 12.46f), new(680.45f, 7.79f), new(684.94f, 7.54f),
        new(685.23f, 7.08f), new(685.23f, 5.67f), new(685.02f, 1.02f), new(685.09f, -29.98f), new(701.27f, -30.04f),
    ];

    internal static readonly Vector3 Center;
    internal static readonly IGeometryShape Arena;
    internal static readonly BozjaDefinition Definition;

    static V20ShishuChochinCatalog()
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        clipper.AddSubject([new Path64(WorldVertices.Select(p => new Point64(p.X * Scale, p.Y * Scale)))]);
        var union = new Paths64();
        if (!clipper.Execute(ClipType.Union, FillRule.NonZero, union))
            throw new InvalidOperationException("ShishuChochin arena build failed.");
        var world = union.Select(p => p.Select(v => new Vector2(v.X * (1f / Scale), v.Y * (1f / Scale))).ToArray()).ToArray();
        var pts = world.SelectMany(p => p).ToArray();
        float minX = pts.Min(p => p.X), maxX = pts.Max(p => p.X), minZ = pts.Min(p => p.Y), maxZ = pts.Max(p => p.Y);
        var autoCenter = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
        var sampleRadius = Math.Max(Math.Max(Math.Abs(maxX - autoCenter.X), Math.Abs(minX - autoCenter.X)),
            Math.Max(Math.Abs(maxZ - autoCenter.Y), Math.Abs(minZ - autoCenter.Y)));
        Center = new(autoCenter.X, 0f, autoCenter.Y);
        var local = world.Select(p => p.Select(v => v - autoCenter).ToArray()).ToArray();
        Arena = new AllianceArenaGeometry(Center, local, DungeonPolygonFill.Create(local));
        Definition = new("V20ShishuChochin", "六根山·紫州提灯",
            0x3EFC, 0, Center, Arena,
            [
                new("Lanterns", [], BozjaRuleKind.Artillery),
                new("Illume", [33618u], BozjaRuleKind.Aoe, new FanTemplate(6f, MathF.PI / 2f)),
            ], PullRadius: float.PositiveInfinity, SampleRadius: sampleRadius, Territory: TerritoryId);
    }
}
