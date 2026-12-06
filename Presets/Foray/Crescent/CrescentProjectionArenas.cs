using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal static class CrescentProjectionArenas
{
    // Actual source arena export SHA256 9e7ae499e44a0f78224bbaa685a74c76db0f2b66e055e11cb95fb27390c3edcf
    internal static readonly Vector3 SharkCenter = new(-117.0f, 0, -850.3371f);
    internal const float SharkRadius = 19.5f;
    internal static readonly AllianceArenaGeometry Shark = new(SharkCenter,
    [
        [new Vector2(1.9113312f, -19.06903f), new Vector2(3.8042603f, -18.788208f), new Vector2(5.660553f, -18.323242f), new Vector2(7.462326f, -17.678528f), new Vector2(9.19223f, -16.860352f), new Vector2(10.833618f, -15.876587f), new Vector2(12.3706665f, -14.736633f), new Vector2(13.788582f, -13.451477f), new Vector2(15.073708f, -12.033569f), new Vector2(16.213654f, -10.496521f), new Vector2(17.197464f, -8.855164f), new Vector2(18.015648f, -7.125244f), new Vector2(18.66034f, -5.3234253f), new Vector2(19.125313f, -3.467163f), new Vector2(19.406097f, -1.5742188f), new Vector2(19.5f, 0.33709717f), new Vector2(19.406097f, 2.248413f), new Vector2(19.125313f, 4.1413574f), new Vector2(18.66034f, 5.9976196f), new Vector2(18.015648f, 7.7994385f), new Vector2(17.197464f, 9.529358f), new Vector2(16.213654f, 11.170715f), new Vector2(15.0737f, 12.707764f), new Vector2(13.788582f, 14.125671f), new Vector2(12.3706665f, 15.410828f), new Vector2(10.833618f, 16.550781f), new Vector2(9.192238f, 17.534546f), new Vector2(7.462326f, 18.352722f), new Vector2(5.660553f, 18.997437f), new Vector2(5.0f, 19.162903f), new Vector2(5.0f, 19.087097f), new Vector2(-5.0f, 19.087097f), new Vector2(-5.0f, 19.162903f), new Vector2(-5.6605453f, 18.997437f), new Vector2(-7.462326f, 18.352722f), new Vector2(-9.19223f, 17.534546f), new Vector2(-10.833618f, 16.550781f), new Vector2(-12.3706665f, 15.410828f), new Vector2(-13.788574f, 14.125671f), new Vector2(-15.0737f, 12.707764f), new Vector2(-16.213654f, 11.170715f), new Vector2(-17.197464f, 9.529358f), new Vector2(-18.015656f, 7.7994385f), new Vector2(-18.66034f, 5.9976807f), new Vector2(-19.125305f, 4.1413574f), new Vector2(-19.406097f, 2.248413f), new Vector2(-19.5f, 0.33709717f), new Vector2(-19.406097f, -1.5742188f), new Vector2(-19.125305f, -3.467163f), new Vector2(-18.66034f, -5.3234253f), new Vector2(-18.015656f, -7.125244f), new Vector2(-17.197464f, -8.855164f), new Vector2(-16.213654f, -10.496521f), new Vector2(-15.0737f, -12.033569f), new Vector2(-13.7885895f, -13.451477f), new Vector2(-12.3706665f, -14.736633f), new Vector2(-10.833618f, -15.876587f), new Vector2(-9.192238f, -16.860352f), new Vector2(-7.462326f, -17.678528f), new Vector2(-5.660553f, -18.323242f), new Vector2(-3.804268f, -18.788208f), new Vector2(-1.9113388f, -19.06903f), new Vector2(0.0f, -19.162903f)],
    ], null);
    // Actual source arena export SHA256 52f3d0d98d83c0ae3dccd1a9d4ffc32b2b35e2b9368f0af5c2879af5220becd9
    internal static readonly Vector3 WatchCenter = new(870.1f, 0, 180.0f);
    internal const float WatchRadius = 24.5f;
    internal static readonly AllianceArenaGeometry Watch = new(WatchCenter,
    [
        [new Vector2(4.779724f, -24.029236f), new Vector2(9.375732f, -22.635056f), new Vector2(13.61145f, -20.371002f), new Vector2(17.324097f, -17.324112f), new Vector2(20.371033f, -13.611481f), new Vector2(22.63507f, -9.375748f), new Vector2(24.029236f, -4.779709f), new Vector2(24.5f, 0.0f), new Vector2(24.029236f, 4.779709f), new Vector2(22.63507f, 9.375748f), new Vector2(20.371033f, 13.611465f), new Vector2(17.324097f, 17.324112f), new Vector2(13.61145f, 20.371002f), new Vector2(9.375732f, 22.63504f), new Vector2(4.779724f, 24.029236f), new Vector2(0.0f, 24.5f), new Vector2(-4.779724f, 24.029236f), new Vector2(-9.375732f, 22.635056f), new Vector2(-13.61145f, 20.371002f), new Vector2(-17.324097f, 17.324127f), new Vector2(-20.370972f, 13.611481f), new Vector2(-22.63507f, 9.375748f), new Vector2(-24.029236f, 4.779709f), new Vector2(-24.5f, 0.0f), new Vector2(-24.029236f, -4.779709f), new Vector2(-22.63507f, -9.375732f), new Vector2(-20.371033f, -13.611465f), new Vector2(-17.324097f, -17.324112f), new Vector2(-13.61145f, -20.371002f), new Vector2(-9.375732f, -22.63504f), new Vector2(-4.779724f, -24.029236f), new Vector2(0.0f, -24.5f)],
    ], null);
}
