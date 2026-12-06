using System.Numerics;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record ZelessBorderTemplate(Vector3 Center) : RectBorderTemplate(Center, SharedBounds)
{
    private static readonly RectBorderBounds SharedBounds = new(25f, 30f, 15f, 20f);
}
