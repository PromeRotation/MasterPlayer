using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal static class VariantDrakesCatalog
{
    // Resolved source contour exported to .tmp/variant-drakes-20261202/arena.json.
    internal static readonly Vector3 Center = new(272.09f, 0f, 55.15f);
    internal const float RADIUS = 17.429993f;
    internal static readonly BozjaDefinition Definition = new("V10Drakes", "希拉狄哈水道·忘却火蛟一家",
        0x3CD8, 0, Center, new AllianceArenaGeometry(Center,
    [
        [
            new Vector2(3.399994f, -17f), new Vector2(4.0500183f, -16.830002f), new Vector2(9.529999f, -14.07f),
            new Vector2(10.529999f, -13.030003f), new Vector2(11.670013f, -12.260002f), new Vector2(13.940002f, -8.990002f),
            new Vector2(14.179993f, -8.380001f), new Vector2(14.670013f, -6.4000015f), new Vector2(14.589996f, -5.760002f),
            new Vector2(14.709991f, -5.1000023f), new Vector2(14.950012f, -4.420002f), new Vector2(15.630005f, -3.3700027f),
            new Vector2(16.119995f, -3.460003f), new Vector2(16.369995f, -2.9099998f), new Vector2(16.830017f, -2.4700012f),
            new Vector2(17.330017f, -0.6100006f), new Vector2(17.429993f, 0.02999878f), new Vector2(17.309998f, 0.5699997f),
            new Vector2(17.140015f, 1.079998f), new Vector2(16.920013f, 1.5599976f), new Vector2(16.559998f, 2.1599998f),
            new Vector2(15.170013f, 3.709999f), new Vector2(15.380005f, 4.2599983f), new Vector2(16.5f, 4.6299973f),
            new Vector2(16.619995f, 5.239998f), new Vector2(15.940002f, 8.399998f), new Vector2(15.709991f, 9.019997f),
            new Vector2(14.410004f, 11.379997f), new Vector2(14.209991f, 11.919998f), new Vector2(14.080017f, 12.580002f),
            new Vector2(13.690002f, 13.18f), new Vector2(13.110016f, 13.610001f), new Vector2(10.700012f, 13.159996f),
            new Vector2(10.209991f, 12.619995f), new Vector2(9.76001f, 11.43f), new Vector2(9.5f, 10.82f),
            new Vector2(8.929993f, 10.479996f), new Vector2(8.320007f, 10.57f), new Vector2(7.8399963f, 10.769997f),
            new Vector2(4.76001f, 11.389999f), new Vector2(3.3900146f, 11.879997f), new Vector2(3.119995f, 12.360001f),
            new Vector2(2.7799988f, 12.739998f), new Vector2(1.5800171f, 13.260002f), new Vector2(1.3600159f, 13.919998f),
            new Vector2(1.0400085f, 14.419998f), new Vector2(0.5299988f, 14.839996f), new Vector2(-0.6999817f, 15.199997f),
            new Vector2(-1.0499878f, 15.849998f), new Vector2(-1.1900024f, 16.479996f), new Vector2(-1.5100098f, 17.010002f),
            new Vector2(-2.0100098f, 16.879997f), new Vector2(-3.380005f, 16.739998f), new Vector2(-9.459991f, 14.809998f),
            new Vector2(-9.880005f, 14.299995f), new Vector2(-10.350006f, 13.220001f), new Vector2(-10.380005f, 12.639999f),
            new Vector2(-11.769989f, 12.470001f), new Vector2(-12.269989f, 12.559998f), new Vector2(-13.470001f, 10.970001f),
            new Vector2(-13.98999f, 10.75f), new Vector2(-14.630005f, 10.729996f), new Vector2(-16.119995f, 9.369995f),
            new Vector2(-16.279999f, 8.879997f), new Vector2(-16.410004f, 8.149998f), new Vector2(-16.919998f, 2.699997f),
            new Vector2(-17.429993f, 2.209999f), new Vector2(-15.059998f, 0.9599991f), new Vector2(-15.01001f, 0.29999924f),
            new Vector2(-15.839996f, -1.5900002f), new Vector2(-15.579987f, -2.2300034f), new Vector2(-14.970001f, -2.5900002f),
            new Vector2(-12.309998f, -3.6800003f), new Vector2(-11.130005f, -4.460003f), new Vector2(-11.51001f, -4.91f),
            new Vector2(-13.709991f, -6.6100006f), new Vector2(-13.269989f, -6.9800034f), new Vector2(-13.160004f, -8.190002f),
            new Vector2(-13f, -8.850002f), new Vector2(-12.149994f, -9.84f), new Vector2(-9.600006f, -10.880001f),
            new Vector2(-8.899994f, -10.890003f), new Vector2(-8.220001f, -10.800003f), new Vector2(-7.5899963f, -10.91f),
            new Vector2(-7.0899963f, -11.330002f), new Vector2(-6.8599854f, -11.890003f), new Vector2(-6.919983f, -12.530003f),
            new Vector2(-6.6799927f, -13.140003f), new Vector2(-5.350006f, -14.690002f), new Vector2(-3.6999817f, -15.880001f),
            new Vector2(-1.019989f, -16.32f), new Vector2(-0.38998413f, -16.510002f), new Vector2(0.1000061f, -16.460003f),
            new Vector2(1.4899902f, -16.16f), new Vector2(2.0599976f, -16.330002f), new Vector2(2.5500183f, -16.800003f),
            new Vector2(3.1700134f, -17.010002f),
        ],
    ], null),
    [
        new("BurningCyclone", [30678], BozjaRuleKind.Aoe, new FanTemplate(8, 2f * (60f * (MathF.PI / 180f)))),
    ], PullRadius: float.PositiveInfinity, SampleRadius: RADIUS, Territory: 1069);
}
