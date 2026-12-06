using System.Numerics;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RokkonYozakuraBorderTemplate(Vector3 Center) : RectBorderTemplate(Center, SharedBounds)
{
    private static readonly RectBorderBounds SharedBounds = new(23f, 23f, 20f, 20f);
}
