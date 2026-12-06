namespace MasterPlayer.Mechanics.Bozja;

internal sealed record BozjaAoe(BozjaCast Cast, bool Danger, bool Risky = true, bool SafeColor = false, bool FutureColor = false, bool TrapColor = false, bool BrightSafeColor = false);
