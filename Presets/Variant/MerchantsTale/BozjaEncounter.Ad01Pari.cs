using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAd01Pari => Definition.PrimaryOid == 0x4A6D;
    internal bool IsAd01MerchantsTale => IsAd01Pari || IsAd01Darya || IsAd01Sword;
    internal bool HasAd01MerchantsTaleDrawing => IsAd01MerchantsTale && Primary != null && !Completed;

    private static readonly GeometryTemplate Ad01PariDonut = new DonutTemplate(7.7f, 60f);
    private static readonly GeometryTemplate Ad01PariCone = new FanTemplate(60f, MathF.PI);
    private static readonly GeometryTemplate Ad01PariWheelCone = new FanTemplate(40f, MathF.PI);
    private static readonly GeometryTemplate Ad01PariPuddleCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate Ad01PariVictoryCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate Ad01PariVictoryNavCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate Ad01PariFireWellCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate Ad01PariCurseCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate Ad01PariCurseNavCircle = new CircleTemplate(16f);

    private readonly List<BozjaCast> ad01PariFireFlight = [];
    private Vector3 ad01PariFireLanding;
    private DateTime ad01PariFireFirst;
    private bool ad01PariFireLeft;
    private BozjaActor? ad01PariFireWho;
    private bool ad01PariFireActive;

    private readonly List<BozjaCast> ad01PariFactFlight = [];
    private Vector3 ad01PariFactLanding;
    private DateTime ad01PariFactFirst;
    private bool ad01PariFactLeft;
    private BozjaActor? ad01PariFactReal;
    private bool ad01PariFactActive;

    private readonly List<BozjaCast> ad01PariDoubleCasters = [];
    private DateTime ad01PariDoubleFirst;
    private bool ad01PariDoubleLeft;
    private bool ad01PariDoubleActive;

    private readonly List<BozjaCast> ad01PariWheel = [];
    private float ad01PariWheelRot;
    private uint ad01PariWheelPrevIcon;
    private bool ad01PariWheelStartLeft;

    private readonly BozjaActor?[] ad01PariPartners = new BozjaActor?[64];
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> ad01PariSparkTethers = [];
    private ulong ad01PariSparkTetheredMask;
    private ulong ad01PariSparkStatusMask;
    private ulong ad01PariSparkInAnyMask;

    private readonly List<(BozjaActor Target, DateTime Activation)> ad01PariCurseStacks = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01PariCurseSpreads = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01PariVictorySpreads = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ad01PariWellStacks = [];

    private void ClearAd01Pari()
    {
        ad01PariFireFlight.Clear();
        ad01PariFireLanding = default;
        ad01PariFireFirst = default;
        ad01PariFireLeft = false;
        ad01PariFireWho = null;
        ad01PariFireActive = false;

        ad01PariFactFlight.Clear();
        ad01PariFactLanding = default;
        ad01PariFactFirst = default;
        ad01PariFactLeft = false;
        ad01PariFactReal = null;
        ad01PariFactActive = false;

        ad01PariDoubleCasters.Clear();
        ad01PariDoubleFirst = default;
        ad01PariDoubleLeft = false;
        ad01PariDoubleActive = false;

        ad01PariWheel.Clear();
        ad01PariWheelRot = 0f;
        ad01PariWheelPrevIcon = 0;
        ad01PariWheelStartLeft = false;

        Array.Clear(ad01PariPartners);
        ad01PariSparkTethers.Clear();
        ad01PariSparkTetheredMask = 0;
        ad01PariSparkStatusMask = 0;
        ad01PariSparkInAnyMask = 0;

        ad01PariCurseStacks.Clear();
        ad01PariCurseSpreads.Clear();
        ad01PariVictorySpreads.Clear();
        ad01PariWellStacks.Clear();
    }

    private void BeginAd01PariRule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.ObservedTether.Target != 0 && rule.Component is "FireFlight" or "CharmedChains" or "FellSpark" or "DoubleFableFlight" or "FireFlightFactOrFiction")
            Ad01PariTether(actor, actor.ObservedTether, false, rule);
        if (rule.Component is "FellSpark" or "CurseOfCompanionshipSolitude")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                Ad01PariStatus(actor, status, true, rule);
        if (actor.Cast != null)
            Start(actor, rule);
    }

    private static bool IsAd01CarpetRide(uint action)
        => action is 45430 or 45432 or 45431 or 45433 or 45425 or 46949 or 46951 or 47021 or 46948 or 46950 or 47020;

    private bool StartAd01Pari(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAd01Pari)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "FireFlight":
                if (aid == 45427)
                {
                    ad01PariFireLeft = true;
                    ad01PariFireWho = actor;
                    ad01PariFireActive = true;
                }
                else if (aid == 45426)
                {
                    ad01PariFireLeft = false;
                    ad01PariFireWho = actor;
                    ad01PariFireActive = true;
                }
                return true;
            case "WheelOfFireflight":
                if (aid == 45462) ad01PariWheelStartLeft = true;
                else if (aid == 45461) ad01PariWheelStartLeft = false;
                return true;
            case "DoubleFableFlight":
                if (aid == 46947)
                {
                    ad01PariDoubleLeft = true;
                    ad01PariDoubleActive = true;
                }
                else if (aid == 46946)
                {
                    ad01PariDoubleLeft = false;
                    ad01PariDoubleActive = true;
                }
                else if (aid == 47024)
                    ad01PariDoubleActive = true;
                return true;
            case "FireFlightFactOrFiction":
                if (aid == 47026)
                {
                    ad01PariFactLeft = true;
                    ad01PariFactActive = true;
                }
                else if (aid == 47025)
                {
                    ad01PariFactLeft = false;
                    ad01PariFactActive = true;
                }
                return true;
            case "FireOfVictory":
                if (aid == 45518 && Actors.TryGetValue(spell.TargetId, out var vTarget))
                    ad01PariVictorySpreads.Add((vTarget, Activation(actor)));
                return true;
            case "FellSpark":
            case "FireWell":
                return true;
            default:
                return false;
        }
    }

    private bool FinishAd01Pari(BozjaRule rule, ReplayCast spell)
    {
        if (!IsAd01Pari)
            return false;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "FireFlight":
                if (ad01PariFireActive)
                {
                    if (IsAd01CarpetRide(aid))
                    {
                        if (ad01PariFireFlight.Count > 0)
                            ad01PariFireFlight.RemoveAt(0);
                    }
                    else if (aid == 45447)
                    {
                        ad01PariFireFlight.Clear();
                        ad01PariFireLanding = default;
                        ad01PariFireFirst = default;
                        ad01PariFireActive = false;
                    }
                }
                return true;
            case "DoubleFableFlight":
                if (ad01PariDoubleActive && IsAd01CarpetRide(aid) && ad01PariDoubleCasters.Count > 0)
                {
                    ad01PariDoubleCasters.RemoveAt(0);
                    if (ad01PariDoubleCasters.Count == 0)
                        ad01PariDoubleActive = false;
                }
                return true;
            case "FireFlightFactOrFiction":
                if (ad01PariFactActive)
                {
                    if (IsAd01CarpetRide(aid))
                    {
                        if (ad01PariFactFlight.Count > 0)
                            ad01PariFactFlight.RemoveAt(0);
                    }
                    else if (aid == 45447)
                    {
                        ad01PariFactFlight.Clear();
                        ad01PariFactLanding = default;
                        ad01PariFactFirst = default;
                        ad01PariFactActive = false;
                    }
                }
                return true;
            case "FireOfVictory":
                if (aid == 45518)
                {
                    var idx = ad01PariVictorySpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                    if (idx >= 0) ad01PariVictorySpreads.RemoveAt(idx);
                }
                return true;
            case "WheelOfFireflight":
            case "FellSpark":
            case "FireWell":
                return true;
            default:
                return false;
        }
    }

    private void Ad01PariEffect(uint action, ulong target)
    {
        if (!IsAd01Pari || !Active)
            return;
        if (action is 45463 or 45464 or 45465 or 45466 && ad01PariWheel.Count > 0)
        {
            ad01PariWheel.RemoveAt(0);
            if (ad01PariWheel.Count == 0)
            {
                ad01PariWheelRot = 0f;
                ad01PariWheelPrevIcon = 0;
            }
        }
        if (action == 45528 && ad01PariWellStacks.Count > 0)
        {
            var idx = ad01PariWellStacks.FindIndex(s => s.Target.Actor.Id == target);
            ad01PariWellStacks.RemoveAt(idx >= 0 ? idx : 0);
        }
    }

    private void Ad01PariIcon(BozjaActor actor, uint icon)
    {
        if (!IsAd01Pari || !Active)
            return;
        if (icon is 624 or 625 or 644 or 645 && Primary != null)
        {
            if (ad01PariWheelPrevIcon == 0)
            {
                ad01PariWheelRot = ad01PariWheelStartLeft
                    ? (icon is 624 or 644 ? 180f * MathConstants.DegToRad : 0f)
                    : (icon is 624 or 644 ? 0f : 180f * MathConstants.DegToRad);
            }
            else if (ad01PariWheelPrevIcon == icon)
            {
                ad01PariWheelRot += 180f * MathConstants.DegToRad;
            }
            ad01PariWheel.Add(new(++serial, Definition.Rules.Single(r => r.Component == "WheelOfFireflight"),
                Primary, Primary.Actor.Position with { Y = 0 }, ad01PariWheelRot, default)
            { ShapeOverride = Ad01PariWheelCone });
            ad01PariWheelPrevIcon = icon;
        }
        if (icon == 318)
            ad01PariWellStacks.Add((actor, Now.AddSeconds(3d)));
    }

    private void Ad01PariTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Pari || !Active)
            return;
        if (remove)
        {
            if (tether.Id == 355 && Actors.TryGetValue(tether.Target, out var target))
            {
                if (ad01PariFireActive && ad01PariFireWho != null)
                {
                    var len = ad01PariFireFlight.Count;
                    var initial = len == 0 ? ad01PariFireWho.Actor.Position with { Y = 0 } : ad01PariFireLanding;
                    ad01PariFireLanding = target.Actor.Position with { Y = 0 };
                    if (ad01PariFireFirst == default)
                        ad01PariFireFirst = Now.AddSeconds(11.25d);
                    var delta = ad01PariFireLanding - initial;
                    var rot = MathF.Atan2(delta.X, delta.Z);
                    var activation = ad01PariFireFirst.AddSeconds(2d * (len - 1));
                    var coneRot = rot + (ad01PariFireLeft ? 90f : 270f) * MathConstants.DegToRad;
                    var rule = Definition.Rules.Single(r => r.Component == "FireFlight");
                    ad01PariFireFlight.Add(new(++serial, rule, target, initial, coneRot, activation) { ShapeOverride = Ad01PariCone });
                    if (ad01PariFireFlight.Count == 3)
                        ad01PariFireFlight.Add(new(++serial, rule, target, ad01PariFireLanding, 0f, activation.AddSeconds(2.75d)) { ShapeOverride = Ad01PariDonut });
                }
                if (ad01PariDoubleActive)
                {
                    var initial = source.Actor.Position with { Y = 0 };
                    var next = target.Actor.Position with { Y = 0 };
                    if (ad01PariDoubleFirst == default)
                        ad01PariDoubleFirst = Now.AddSeconds(11.25d);
                    var delta = next - initial;
                    var rot = MathF.Atan2(delta.X, delta.Z);
                    var activation = ad01PariDoubleFirst.AddSeconds(-2d);
                    var coneRot = rot + (ad01PariDoubleLeft ? 90f : 270f) * MathConstants.DegToRad;
                    ad01PariDoubleCasters.Add(new(++serial, Definition.Rules.Single(r => r.Component == "DoubleFableFlight"),
                        source, initial, coneRot, activation) { ShapeOverride = Ad01PariCone });
                }
            }
            if (ad01PariFactActive && Primary != null)
            {
                if (ad01PariFactFlight.Count == 0)
                {
                    if (AlmostEqualTol(source.Actor.Position, Primary.Actor.Position, 0.5f))
                        ad01PariFactReal = source;
                }
                else
                {
                    if (AlmostEqualTol(source.Actor.Position, ad01PariFactLanding, 0.5f))
                        ad01PariFactReal = source;
                }
                if (ReferenceEquals(source, ad01PariFactReal) && Actors.TryGetValue(tether.Target, out var fTarget))
                {
                    var len = ad01PariFactFlight.Count;
                    var initial = len == 0 ? Primary.Actor.Position with { Y = 0 } : ad01PariFactLanding;
                    ad01PariFactLanding = fTarget.Actor.Position with { Y = 0 };
                    if (ad01PariFactFirst == default)
                        ad01PariFactFirst = Now.AddSeconds(11.25d);
                    var delta = ad01PariFactLanding - initial;
                    var rot = MathF.Atan2(delta.X, delta.Z);
                    var activation = ad01PariFactFirst.AddSeconds(2d * (len - 1));
                    var coneRot = rot + (ad01PariFactLeft ? 90f : 270f) * MathConstants.DegToRad;
                    var rule = Definition.Rules.Single(r => r.Component == "FireFlightFactOrFiction");
                    ad01PariFactFlight.Add(new(++serial, rule, fTarget, initial, coneRot, activation) { ShapeOverride = Ad01PariCone });
                    if (ad01PariFactFlight.Count == 3)
                        ad01PariFactFlight.Add(new(++serial, rule, fTarget, ad01PariFactLanding, 0f, activation.AddSeconds(2.75d)) { ShapeOverride = Ad01PariDonut });
                }
            }
            if (tether.Id == 9 && (onlyRule == null || onlyRule.Component == "CharmedChains"))
            {
                SetPartner(source.Actor.Id, null);
                SetPartner(tether.Target, null);
            }
            if (tether.Id == 84 && (onlyRule == null || onlyRule.Component == "FellSpark")
                && DetermineAd01TetherSides(source, tether.Target) is { } untetherSides)
            {
                ad01PariSparkTethers.Remove((untetherSides.Player, untetherSides.Enemy));
                if ((uint)untetherSides.Slot < 64)
                    ad01PariSparkTetheredMask &= ~(1UL << untetherSides.Slot);
            }
            return;
        }

        if (tether.Id == 9 && (onlyRule == null || onlyRule.Component == "CharmedChains")
            && Actors.TryGetValue(tether.Target, out var partnerTarget))
        {
            SetPartner(source.Actor.Id, partnerTarget);
            SetPartner(tether.Target, source);
        }
        if (tether.Id == 84 && (onlyRule == null || onlyRule.Component == "FellSpark")
            && DetermineAd01TetherSides(source, tether.Target) is { } tetherSides)
        {
            ad01PariSparkTethers.Add((tetherSides.Player, tetherSides.Enemy));
            if ((uint)tetherSides.Slot < 64)
                ad01PariSparkTetheredMask |= 1UL << tetherSides.Slot;
        }

        void SetPartner(ulong id, BozjaActor? partner)
        {
            var slot = Party.FirstOrDefault(p => p.Slot is >= 0 and < 64 && p.EntityId == id)?.Slot ?? -1;
            if ((uint)slot < 64)
                ad01PariPartners[slot] = partner;
        }
    }

    private (int Slot, BozjaActor Player, BozjaActor Enemy)? DetermineAd01TetherSides(BozjaActor source, ulong targetId)
    {
        if (!Actors.TryGetValue(targetId, out var target))
            return null;
        var sourceInRaid = Party.Any(p => p.Slot is >= 0 and < 64 && p.EntityId == source.Actor.Id);
        var (player, enemy) = sourceInRaid ? (source, target) : (target, source);
        var slot = Party.FirstOrDefault(p => p.Slot is >= 0 and < 64 && p.EntityId == player.Actor.Id)?.Slot ?? -1;
        return (slot, player, enemy);
    }

    private void Ad01PariStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!IsAd01Pari || !Active)
            return;
        if (status.Id == 3619 && (onlyRule == null || onlyRule.Component == "FellSpark"))
        {
            var slot = ViewerSlot(actor);
            if ((uint)slot < 64)
            {
                if (gain) ad01PariSparkStatusMask |= 1UL << slot;
                else ad01PariSparkStatusMask &= ~(1UL << slot);
            }
        }
        if (onlyRule == null || onlyRule.Component == "CurseOfCompanionshipSolitude")
        {
            if (status.Id == 4616)
            {
                if (gain) ad01PariCurseStacks.Add((actor, status.ExpiresAt));
                else ad01PariCurseStacks.Clear();
            }
            else if (status.Id == 4615)
            {
                if (gain) ad01PariCurseSpreads.Add((actor, status.ExpiresAt));
                else ad01PariCurseSpreads.Clear();
            }
        }
    }

    private void UpdateAd01Pari()
    {
        if (!IsAd01Pari || !Active)
            return;
        ad01PariSparkInAnyMask = 0;
        var m = ad01PariSparkTetheredMask;
        while (m != 0)
        {
            var slot = BitOperations.TrailingZeroCount(m);
            m &= m - 1;
            var pid = Party.FirstOrDefault(p => p.Slot == slot)?.EntityId ?? 0;
            if (Actors.TryGetValue(pid, out var target))
            {
                foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
                    if (p.EntityId != target.Actor.Id && Actors.TryGetValue(p.EntityId, out var other)
                        && DistanceSquared(other.Actor.Position, target.Actor.Position) <= 0f)
                        ad01PariSparkInAnyMask |= 1UL << p.Slot;
            }
        }
        for (var i = ad01PariVictorySpreads.Count - 1; i >= 0; --i)
            if (ad01PariVictorySpreads[i].Target.Actor.Dead)
                ad01PariVictorySpreads.RemoveAt(i);
        for (var i = ad01PariWellStacks.Count - 1; i >= 0; --i)
            if (ad01PariWellStacks[i].Target.Actor.Dead)
                ad01PariWellStacks.RemoveAt(i);
    }

    private static bool AlmostEqualTol(Vector3 a, Vector3 b, float eps)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return MathF.Abs(dx) <= eps && MathF.Abs(dz) <= eps && dx * dx + dz * dz <= eps * eps;
    }

    private IEnumerable<BozjaActor> Ad01PariPuddles()
        => Actors.Values.Where(a => a.Actor.Oid == 0x1EBF20 && !a.Destroyed && a.Actor.EventState != 7);

    internal IEnumerable<BozjaActor> Ad01PariFalseFlames()
        => IsAd01Pari && Active ? Actors.Values.Where(a => a.Actor.Oid == 0x4A6E && !a.Destroyed) : [];

    internal int? Ad01PariTargetPriority(ReplayActorState actor)
        => IsAd01Pari && Active && actor.Oid == 0x4A6E ? -1 : null;

    internal BozjaActor? Ad01PariChainPartner(BozjaActor viewer)
    {
        if (!IsAd01Pari || !Active)
            return null;
        var slot = ViewerSlot(viewer);
        return (uint)slot < 64 ? ad01PariPartners[slot] : null;
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Danger)> Ad01PariSparkLines()
    {
        if (!IsAd01Pari || !Active)
            yield break;
        foreach (var (player, enemy) in ad01PariSparkTethers)
        {
            var slot = ViewerSlot(player);
            var danger = (uint)slot < 64 && (ad01PariSparkStatusMask & (1UL << slot)) != 0;
            yield return (enemy.Actor.Position, player.Actor.Position, danger);
        }
    }

    internal IEnumerable<Vector3> Ad01PariSparkOutlines()
        => IsAd01Pari && Active ? ad01PariSparkTethers.Select(t => t.Player.Actor.Position) : [];

    internal IEnumerable<(Vector3 Center, float Radius, bool Safe)> Ad01PariStackSpreadOutlines(BozjaActor viewer)
    {
        if (!IsAd01Pari || !Active)
            yield break;
        foreach (var (t, _) in ad01PariCurseStacks)
        {
            var danger = !ReferenceEquals(t, viewer) && (ad01PariCurseStacks.Any(s => ReferenceEquals(s.Target, viewer)) || ad01PariCurseSpreads.Any(s => ReferenceEquals(s.Target, viewer)));
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 15f, !danger);
        }
        foreach (var (t, _) in ad01PariCurseSpreads)
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 15f, false);
        foreach (var (t, _) in ad01PariVictorySpreads)
            if (!t.Actor.Dead)
                yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 4f, false);
        foreach (var (t, _) in ad01PariWellStacks)
        {
            var danger = !ReferenceEquals(t, viewer) && (ad01PariWellStacks.Any(s => ReferenceEquals(s.Target, viewer)));
            yield return (DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position), 6f, !danger);
        }
    }

    private IEnumerable<BozjaAoe> Ad01PariVisible(BozjaRule rule)
    {
        if (!IsAd01Pari || !Active)
            yield break;
        switch (rule.Component)
        {
            case "FireFlight":
                foreach (var c in ad01PariFireFlight) yield return new(c, false);
                break;
            case "WheelOfFireflight":
                foreach (var c in ad01PariWheel.Take(1)) yield return new(c, false);
                break;
            case "DoubleFableFlight":
                foreach (var c in ad01PariDoubleCasters.Take(2)) yield return new(c, false);
                break;
            case "FireFlightFactOrFiction":
                foreach (var c in ad01PariFactFlight) yield return new(c, false);
                break;
            case "SparkPuddle":
                foreach (var a in Ad01PariPuddles())
                    yield return new(new(-a.BirthOrder, rule, a, a.Actor.Position with { Y = 0 }, a.Actor.Rotation, default)
                    { ShapeOverride = Ad01PariPuddleCircle }, false);
                break;
        }
    }

    private IEnumerable<BozjaZone> Ad01PariNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Pari || !Active)
            yield break;
        switch (rule.Component)
        {
            case "FireFlight":
            case "WheelOfFireflight":
            case "DoubleFableFlight":
            case "FireFlightFactOrFiction":
            case "SparkPuddle":
            {
                var i = 0;
                foreach (var aoe in Ad01PariVisible(rule).Where(a => a.Risky))
                    yield return new($"ad01pari/{rule.Component}/{i++}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, Obstacle: rule.Component == "SparkPuddle");
                break;
            }
            case "CharmedChains":
            {
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && ad01PariPartners[slot] is { } partner)
                {
                    var dist = MathF.Sqrt(DistanceSquared(partner.Actor.Position, viewer.Actor.Position));
                    yield return new("ad01pari/chains", rule.Component, Now.AddSeconds(10d),
                        new CircleTemplate(dist + 1f), partner.Actor.Position, 0f);
                }
                break;
            }
            case "FellSpark":
            {
                var raid = Party.Where(p => p.Slot is >= 0 and < 64)
                    .OrderBy(p => p.Slot)
                    .Select(p => Actors.GetValueOrDefault(p.EntityId))
                    .Where(a => a is { Actor.Dead: false })
                    .Cast<BozjaActor>()
                    .ToArray();
                for (var i = 0; i < ad01PariSparkTethers.Count; ++i)
                {
                    var player = ad01PariSparkTethers[i].Player;
                    if (!ReferenceEquals(player, viewer))
                        yield return new($"ad01pari/spark/{i}", rule.Component, default, new CircleTemplate(0f), player.Actor.Position, 0f);
                    else
                    {
                        for (var j = 0; j < raid.Length; ++j)
                        {
                            var member = i < raid.Length ? raid[i] : null;
                            if (member != null && !ReferenceEquals(member, viewer))
                                yield return new($"ad01pari/spark/{i}/{j}", rule.Component, default, new CircleTemplate(0f), member.Actor.Position, 0f);
                        }
                    }
                }
                break;
            }
            case "CurseOfCompanionshipSolitude":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, ad01PariCurseStacks, ad01PariCurseSpreads, 15f, Ad01PariCurseNavCircle))
                    yield return z;
                break;
            case "FireOfVictory":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, [], ad01PariVictorySpreads, 0f, Ad01PariVictoryNavCircle))
                    yield return z;
                break;
            case "FireWell":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, ad01PariWellStacks, [], 6f, null))
                    yield return z;
                break;
        }
    }

    private IEnumerable<BozjaZone> UniformStackSpreadNavigation(BozjaActor viewer, string component,
        List<(BozjaActor Target, DateTime Activation)> stacks,
        List<(BozjaActor Target, DateTime Activation)> spreads,
        float stackRadius, GeometryTemplate? spreadNavCircle)
    {
        var activeSpreads = spreads.Where(s => !s.Target.Actor.Dead).ToArray();
        var activeStacks = stacks.Where(s => !s.Target.Actor.Dead).ToArray();
        if (activeStacks.Length == 0 && activeSpreads.Length == 0)
            yield break;
        var members = Party.Where(p => p.Slot is >= 0 and < 64)
            .OrderBy(p => p.Slot)
            .Select(p => Actors.GetValueOrDefault(p.EntityId))
            .Where(a => a is { Actor.Dead: false })
            .Cast<BozjaActor>()
            .ToArray();
        if (members.Length < 2)
            yield break;

        var isSpreadTarget = false;
        for (var i = 0; i < activeSpreads.Length; ++i)
        {
            var s = activeSpreads[i];
            if (!ReferenceEquals(s.Target, viewer))
            {
                yield return new($"ad01/uss/{component}/spread/{i}", component, s.Activation, spreadNavCircle!,
                    DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position), 0f);
            }
            else
            {
                isSpreadTarget = true;
                for (var j = 0; j < members.Length; ++j)
                {
                    var p = members[j];
                    if (activeSpreads.Any(sp => ReferenceEquals(sp.Target, p)))
                        continue;
                    yield return new($"ad01/uss/{component}/spread/{i}/{j}", component, s.Activation, spreadNavCircle!,
                        DungeonEncounter.QuantizedDungeonPosition(p.Actor.Position), 0f);
                }
            }
        }

        var isStackTarget = false;
        for (var i = 0; i < activeStacks.Length; ++i)
        {
            var s = activeStacks[i];
            if (ReferenceEquals(s.Target, viewer))
            {
                isStackTarget = true;
                var candidates = members
                    .Where(a => !ReferenceEquals(a, viewer)
                        && !activeSpreads.Any(sp => ReferenceEquals(sp.Target, a))
                        && !activeStacks.Any(st => ReferenceEquals(st.Target, a)))
                    .Select(a => a.Actor.Position)
                    .ToArray();
                if (candidates.Length > 0)
                    yield return new($"ad01/uss/{component}/stacktarget/{i}", component, s.Activation, null, default, 0f,
                        candidates, JoinRadius: stackRadius * 0.5f);
            }
        }

        var joinCenters = new List<Vector3>();
        for (var i = 0; i < activeStacks.Length; ++i)
        {
            var s = activeStacks[i];
            if (ReferenceEquals(s.Target, viewer))
                continue;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            if (!isSpreadTarget)
            {
                joinCenters.Add(tPos);
                continue;
            }
            yield return new($"ad01/uss/{component}/stackavoid/{i}", component, s.Activation,
                new CircleTemplate(isStackTarget ? 2f * stackRadius : stackRadius), tPos, 0f);
        }
        if (joinCenters.Count > 0)
            yield return new($"ad01/uss/{component}/join", component, activeStacks[0].Activation, null, default, 0f,
                joinCenters.ToArray(), JoinRadius: stackRadius, ExclusiveJoin: true);
    }

    private IEnumerable<BozjaHint> UniformStackSpreadHints(BozjaActor viewer,
        List<(BozjaActor Target, DateTime Activation)> stacks,
        List<(BozjaActor Target, DateTime Activation)> spreads,
        float stackRadius, float spreadRadius, int minStackSize = 2)
    {
        var activeSpreads = spreads.Where(s => !s.Target.Actor.Dead).ToArray();
        var activeStacks = stacks.Where(s => !s.Target.Actor.Dead).ToArray();
        var spreadTarget = activeSpreads.FirstOrDefault(s => ReferenceEquals(s.Target, viewer));
        if (spreadTarget.Target != null)
        {
            var inDanger = false;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position);
            var rSq = spreadRadius * spreadRadius;
            foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
            {
                if (Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer)
                    && DistanceSquared(a.Actor.Position, tPos) <= rSq)
                {
                    inDanger = true;
                    break;
                }
            }
            yield return new("Spread!", inDanger);
            goto gtfoCheck;
        }

        var ownStack = activeStacks.FirstOrDefault(s => ReferenceEquals(s.Target, viewer));
        if (ownStack.Target != null)
        {
            var numStacked = 1;
            var stackedWithOther = false;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position);
            var rSq = stackRadius * stackRadius;
            foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
            {
                if (Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead && !ReferenceEquals(a, viewer)
                    && DistanceSquared(a.Actor.Position, tPos) <= rSq)
                {
                    ++numStacked;
                    if (activeStacks.Any(s => ReferenceEquals(s.Target, a)))
                        stackedWithOther = true;
                }
            }
            yield return new("Stack!", stackedWithOther || numStacked < minStackSize);
            goto gtfoCheck;
        }

        var numParticipating = 0;
        var numUnsatisfied = 0;
        var activeParty = Party.Where(pm => pm.Slot is >= 0 and < 64)
            .Select(pm => Actors.GetValueOrDefault(pm.EntityId))
            .Where(a => a is { Actor.Dead: false })
            .Cast<BozjaActor>()
            .ToArray();
        var sRSq = stackRadius * stackRadius;
        for (var i = 0; i < activeStacks.Length; ++i)
        {
            var t = activeStacks[i].Target;
            var tPos = DungeonEncounter.QuantizedDungeonPosition(t.Actor.Position);
            if (DistanceSquared(viewer.Actor.Position, tPos) <= sRSq)
            {
                ++numParticipating;
                continue;
            }
            var numInside = 1;
            foreach (var p in activeParty)
                if (!ReferenceEquals(p, t) && DistanceSquared(p.Actor.Position, tPos) <= sRSq)
                    ++numInside;
            if (numInside < minStackSize)
                ++numUnsatisfied;
        }
        if (numParticipating > 1) yield return new("Stack!");
        else if (numParticipating == 1) yield return new("Stack!", false);
        else if (numUnsatisfied > 0) yield return new("Stack!");

    gtfoCheck:
        var spRSq = spreadRadius * spreadRadius;
        foreach (var s in activeSpreads)
            if (!ReferenceEquals(s.Target, viewer)
                && DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)) <= spRSq)
            {
                yield return new("GTFO from spreads!");
                yield break;
            }
    }

    private IEnumerable<BozjaHint> Ad01PariHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAd01Pari || !Active)
            yield break;
        switch (rule.Component)
        {
            case "CharmedChains":
            {
                var slot = ViewerSlot(viewer);
                if ((uint)slot < 64 && ad01PariPartners[slot] != null)
                    yield return new("Break the chains!");
                break;
            }
            case "FellSpark":
            {
                if (ad01PariSparkTethers.Count == 0)
                    yield break;
                var slot = ViewerSlot(viewer);
                var tethered = (uint)slot < 64 && (ad01PariSparkTetheredMask & (1UL << slot)) != 0;
                var status = (uint)slot < 64 && (ad01PariSparkStatusMask & (1UL << slot)) != 0;
                if (!tethered && !status)
                {
                    yield return new("Grab the tether!");
                    yield break;
                }
                foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
                    if (Actors.TryGetValue(p.EntityId, out var other) && !other.Actor.Dead && !ReferenceEquals(other, viewer)
                        && DistanceSquared(other.Actor.Position, viewer.Actor.Position) <= 0f)
                    {
                        yield return new("GTFO from raid!");
                        break;
                    }
                if (tethered && !status) yield return new("Hit by baited AOE");
                if (tethered && status) yield return new("Give tether away!");
                if ((uint)slot < 64 && (ad01PariSparkInAnyMask & (1UL << slot)) != 0)
                    yield return new("GTFO from baited AOE!");
                break;
            }
            case "CurseOfCompanionshipSolitude":
                foreach (var h in UniformStackSpreadHints(viewer, ad01PariCurseStacks, ad01PariCurseSpreads, 15f, 15f))
                    yield return h;
                break;
            case "FireOfVictory":
                foreach (var h in UniformStackSpreadHints(viewer, [], ad01PariVictorySpreads, 0f, 4f))
                    yield return h;
                break;
            case "FireWell":
                foreach (var h in UniformStackSpreadHints(viewer, ad01PariWellStacks, [], 6f, 0f))
                    yield return h;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ad01PariDamage(BozjaRule rule)
    {
        if (!IsAd01Pari || !Active)
            yield break;
        switch (rule.Component)
        {
            case "CurseOfCompanionshipSolitude":
                foreach (var d in UniformStackSpreadDamage(ad01PariCurseStacks, ad01PariCurseSpreads))
                    yield return d;
                break;
            case "FireWell":
                foreach (var d in UniformStackSpreadDamage(ad01PariWellStacks, []))
                    yield return d;
                break;
        }
    }

    private IEnumerable<BozjaDamage> UniformStackSpreadDamage(
        List<(BozjaActor Target, DateTime Activation)> stacks,
        List<(BozjaActor Target, DateTime Activation)> spreads)
    {
        if (spreads.Count != 0)
        {
            ulong spreadMask = 0;
            var first = DateTime.MaxValue;
            foreach (var (t, act) in spreads)
            {
                if (t.Actor.Dead) continue;
                var slot = ViewerSlot(t);
                if ((uint)slot < 64) spreadMask |= 1UL << slot;
                if (act < first) first = act;
            }
            if (spreadMask != 0)
                yield return new(spreadMask, first, "Raidwide");
        }
    }
}
