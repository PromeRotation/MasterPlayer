using System.Numerics;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record SilkieBorderTemplate(Vector3 Center) : RectBorderTemplate(Center, SharedBounds)
{
    private static readonly RectBorderBounds SharedBounds = new(30f, 30f, 20f, 20f);
}
