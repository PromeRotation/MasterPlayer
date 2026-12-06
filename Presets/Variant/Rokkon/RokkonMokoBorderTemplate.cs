using System.Numerics;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record RokkonMokoBorderTemplate(Vector3 Center) : RectBorderTemplate(Center, SharedBounds)
{
    private static readonly RectBorderBounds SharedBounds = new(25f, 25f, 20f, 20f);
}
