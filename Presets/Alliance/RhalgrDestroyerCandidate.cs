using MasterPlayer.Mechanics.Bozja;
using MasterPlayer.Scripting;

namespace MasterPlayer.Scripts.Alliance;

// Pending: the default solver safety margin closes Beacon's source one-yalm
// channels. Keep this candidate undiscovered and retain BMR ownership until
// the default-margin integration contract is resolved and fully verified.
public sealed class RhalgrDestroyer : BozjaScript
{
    internal RhalgrDestroyer() : base(1054, "A12Rhalgr") { }
}
