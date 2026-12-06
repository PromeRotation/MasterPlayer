using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate Drs2TrapCircle = new CircleTemplate(2.5f);
    private static readonly GeometryTemplate Drs2FlailingBaitCone = new FanTemplate(40f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs2FlailingCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);

    private readonly record struct Drs2TrapPattern(ulong Normal, ulong Toad, ulong Ice, ulong Mini);

    private static ulong Drs2Mask(params int[] bits)
    {
        var m = 0UL;
        foreach (var b in bits)
            m |= 1UL << b;
        return m;
    }

    private static readonly Drs2TrapPattern[] Drs2NormalPatterns =
    [
        new(Drs2Mask( 8,  9, 10, 11, 12, 13, 18, 20, 34, 35, 36, 37, 38, 40, 42, 45), 0, 0, 0),
        new(Drs2Mask( 8,  9, 11, 16, 19, 20, 21, 22, 26, 30, 32, 36, 40, 41, 42, 45), 0, 0, 0),
        new(Drs2Mask( 9, 11, 12, 13, 14, 16, 17, 27, 28, 32, 33, 38, 41, 42, 43, 44), 0, 0, 0),
        new(Drs2Mask( 9, 11, 12, 13, 14, 16, 17, 27, 28, 32, 33, 38, 41, 42, 44, 46), 0, 0, 0),
        new(Drs2Mask(10, 11, 13, 14, 19, 20, 21, 24, 25, 30, 33, 34, 35, 36, 44, 45), 0, 0, 0),
    ];

    private static readonly Drs2TrapPattern[] Drs2InescapablePatterns =
    [
        new(Drs2Mask(3, 4,  5,  8, 20, 25, 38, 43, 46, 49, 52), Drs2Mask(10, 50, 54), Drs2Mask(40), Drs2Mask(29)),
        new(Drs2Mask(2, 5,  8, 11, 14, 16, 25, 29, 46, 49, 51), Drs2Mask( 0,  4, 44), Drs2Mask(50), Drs2Mask(34)),
        new(Drs2Mask(5, 8, 11, 16, 18, 22, 24, 29, 43, 49, 53), Drs2Mask( 6, 33, 38), Drs2Mask( 4), Drs2Mask(48)),
        new(Drs2Mask(5, 8, 11, 25, 30, 32, 38, 43, 49, 50, 54), Drs2Mask(16, 21, 48), Drs2Mask(36), Drs2Mask( 1)),
    ];

    private DateTime? drs2UnrelentingAct;
    private DateTime? drs2AttractAct;

    // 0=Normal(none), 1=Toad, 2=Ice, 3=Mini
    private int drs2TrapToTake;
    private bool drs2TrapNormalMode;
    private bool drs2TrapInitialized;
    private bool drs2TrapDirty;
    private ulong drs2TrapPossible;
    private ulong drs2TrapUncovered;
    private ulong drs2TrapExploded;
    private Drs2TrapPattern drs2CurPattern;
    private Drs2TrapPattern drs2PotentiallyUnsafe;

    private bool drs2SmallTremorsRisky;
    private readonly List<(BozjaActor Source, BozjaActor Target, uint TetherId, DateTime Activation)> drs2FlailingBaits = [];
    internal bool Drs2HasFlailingBait => drs2FlailingBaits.Count > 0;

    private sealed class Drs2FlailingRotation
    {
        public Vector3 Origin;
        public float Rotation;
        public DateTime NextActivation;
        public DateTime Stamp;
        public int Remaining;
    }

    private readonly List<Drs2FlailingRotation> drs2FlailingRotations = [];
    private readonly Dictionary<ulong, (List<(float Dir, float Speed, DateTime Activation)> Pending, (float Dir, float Speed, DateTime Expire)? Active)> drs2MarchStates = [];
    internal int Drs2ActiveForcedMarches => drs2MarchStates.Values.Count(v => v.Active != null);

    private void ClearDrs2()
    {
        drs2UnrelentingAct = null;
        drs2AttractAct = null;
        ClearDrs2TrapState();
        drs2SmallTremorsRisky = false;
        drs2FlailingBaits.Clear();
        drs2FlailingRotations.Clear();
        drs2MarchStates.Clear();
    }

    private void ClearDrs2TrapState()
    {
        drs2TrapToTake = 0;
        drs2TrapNormalMode = false;
        drs2TrapInitialized = false;
        drs2TrapDirty = false;
        drs2TrapPossible = 0;
        drs2TrapUncovered = 0;
        drs2TrapExploded = 0;
        drs2CurPattern = default;
        drs2PotentiallyUnsafe = default;
    }

    private void ClearDrs2Rule(string name)
    {
        switch (name)
        {
            case "UnrelentingCharge":
                drs2UnrelentingAct = null;
                break;
            case "EntrapmentAttract":
                drs2AttractAct = null;
                break;
            case "EntrapmentNormal":
            case "EntrapmentInescapable":
                ClearDrs2TrapState();
                break;
            case "FocusedTremorSmall":
                drs2SmallTremorsRisky = false;
                break;
            case "FlailingStrikeBait":
                drs2FlailingBaits.Clear();
                break;
            case "FlailingStrike":
                drs2FlailingRotations.Clear();
                break;
            case "Coerce":
                drs2MarchStates.Clear();
                break;
        }
    }

    internal void ActivateDrs2SmallTremors() => drs2SmallTremorsRisky = true;

    internal void InitDrs2Traps(bool normalMode)
    {
        drs2TrapNormalMode = normalMode;
        var patterns = normalMode ? Drs2NormalPatterns : Drs2InescapablePatterns;
        if (!drs2TrapInitialized)
        {
            drs2TrapInitialized = true;
            drs2TrapPossible = (1UL << patterns.Length) - 1UL;
            UpdateDrs2PotentiallyUnsafe(patterns);
        }
    }

    private void UpdateDrs2()
    {
        if ((DrsPart1Has("EntrapmentNormal") || DrsPart1Has("EntrapmentInescapable")) && drs2TrapDirty)
        {
            drs2TrapDirty = false;
            if (DrsPart1PlayerActor() is { } pa)
                for (var z = 0; z < 7; ++z)
                    for (var x = 0; x < 7; ++x)
                        if (DistanceSquared(pa.Actor.Position, Drs2CellCenter(x, z)) <= 100f)
                            drs2TrapUncovered |= 1UL << ((z << 3) | x);
            UpdateDrs2TrapPatterns();
        }

        if (DrsPart1Has("Coerce"))
        {
            foreach (var key in drs2MarchStates.Keys.ToArray())
            {
                var st = drs2MarchStates[key];
                var active = st.Active;
                while (st.Pending.Count > 0 && st.Pending[0].Activation <= Now)
                {
                    var cur = st.Pending[0];
                    st.Pending.RemoveAt(0);
                    active = (cur.Dir, cur.Speed, cur.Activation.AddSeconds(4f));
                }
                if (active is { } a && a.Expire <= Now)
                    active = null;
                drs2MarchStates[key] = (st.Pending, active);
            }
        }
    }

    private Vector3 Drs2CellCenter(int x, int z) => Center + new Vector3(5f * (x - 3), 0f, 5f * (z - 3));

    private int Drs2IndexFromPos(Vector3 pos)
    {
        var x = (int)Math.Round((pos.X - Center.X) / 5f) + 3;
        var z = (int)Math.Round((pos.Z - Center.Z) / 5f) + 3;
        return x is >= 0 and <= 6 && z is >= 0 and <= 6 ? ((z << 3) | x) : -1;
    }

    private void Drs2AddTrap(int type, Vector3 pos, bool exploded)
    {
        var index = Drs2IndexFromPos(pos);
        if (index < 0)
            return;
        var bit = 1UL << index;
        drs2CurPattern = type switch
        {
            0 => drs2CurPattern with { Normal = drs2CurPattern.Normal | bit },
            1 => drs2CurPattern with { Toad = drs2CurPattern.Toad | bit },
            2 => drs2CurPattern with { Ice = drs2CurPattern.Ice | bit },
            3 => drs2CurPattern with { Mini = drs2CurPattern.Mini | bit },
            _ => drs2CurPattern,
        };
        drs2UncoveredSet(bit, exploded);
    }

    private void drs2UncoveredSet(ulong bit, bool exploded)
    {
        drs2TrapUncovered |= bit;
        if (exploded)
            drs2TrapExploded |= bit;
        drs2TrapDirty = true;
    }

    private void UpdateDrs2TrapPatterns()
    {
        var patterns = drs2TrapNormalMode ? Drs2NormalPatterns : Drs2InescapablePatterns;
        if (!drs2TrapInitialized)
        {
            drs2TrapInitialized = true;
            drs2TrapPossible = (1UL << patterns.Length) - 1UL;
        }
        var stillPossible = 0UL;
        for (var i = 0; i < patterns.Length; ++i)
        {
            if ((drs2TrapPossible & (1UL << i)) == 0)
                continue;
            var p = patterns[i];
            var diff = (p.Normal ^ drs2CurPattern.Normal)
                | (p.Toad ^ drs2CurPattern.Toad)
                | (p.Ice ^ drs2CurPattern.Ice)
                | (p.Mini ^ drs2CurPattern.Mini);
            if ((diff & drs2TrapUncovered) == 0)
                stillPossible |= 1UL << i;
        }
        drs2TrapPossible = stillPossible;
        UpdateDrs2PotentiallyUnsafe(patterns);
    }

    private void UpdateDrs2PotentiallyUnsafe(Drs2TrapPattern[] patterns)
    {
        drs2PotentiallyUnsafe = default;
        var numMatches = BitOperations.PopCount(drs2TrapPossible);
        if (numMatches == 0)
        {
            drs2PotentiallyUnsafe = new(0x7f7f7f7f7f7f7fUL & ~drs2TrapUncovered, 0, 0, 0);
        }
        else if (numMatches == 1)
        {
            var idx = BitOperations.TrailingZeroCount(drs2TrapPossible);
            var p = patterns[idx];
            drs2PotentiallyUnsafe = new(
                p.Normal & ~drs2TrapUncovered,
                p.Toad & ~drs2TrapUncovered,
                p.Ice & ~drs2TrapUncovered,
                p.Mini & ~drs2TrapUncovered);
        }
        else
        {
            var union = 0UL;
            for (var i = 0; i < patterns.Length; ++i)
            {
                if ((drs2TrapPossible & (1UL << i)) == 0)
                    continue;
                var p = patterns[i];
                union |= p.Normal | p.Toad | p.Ice | p.Mini;
            }
            drs2PotentiallyUnsafe = new(union & ~drs2TrapUncovered, 0, 0, 0);
        }
    }

    private void Drs2TrapCreated(BozjaActor actor, string component)
    {
        InitDrs2Traps(component == "EntrapmentNormal");
        var type = actor.Actor.Oid switch
        {
            0x1EB0E3u => 0,
            0x1EB0E4u => 1,
            0x1EB0E5u => 2,
            0x1EB0E6u => 3,
            _ => -1,
        };
        if (type >= 0)
            Drs2AddTrap(type, actor.Actor.Position, false);
    }

    private void Drs2ActorCreated(BozjaActor actor)
    {
        if (DrsPart1Has("EntrapmentNormal"))
            Drs2TrapCreated(actor, "EntrapmentNormal");
        if (DrsPart1Has("EntrapmentInescapable"))
            Drs2TrapCreated(actor, "EntrapmentInescapable");
    }

    private void Drs2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (onlyRule != null && onlyRule.Component != "Coerce")
            return;
        if (onlyRule == null && !DrsPart1Has("Coerce"))
            return;
        if (status.Id is not (1293u or 1294u or 1295u or 1296u or 1257u))
            return;
        if (ViewerSlot(actor) < 0)
            return;
        if (!drs2MarchStates.TryGetValue(actor.Actor.Id, out var st))
            drs2MarchStates[actor.Actor.Id] = st = ([], null);

        if (status.Id == 1257u)
        {
            if (gain)
            {
                var dirOffset = status.Param switch { 1 => 0f, 2 => MathF.PI, 4 => MathF.PI * 0.5f, 8 => -MathF.PI * 0.5f, _ => float.NaN };
                if (!float.IsNaN(dirOffset))
                {
                    st.Pending.Clear();
                    drs2MarchStates[actor.Actor.Id] = (st.Pending, (WrapAngleDrs(actor.Actor.Rotation + dirOffset), 6.6f, status.ExpiresAt));
                }
            }
            else
            {
                drs2MarchStates[actor.Actor.Id] = (st.Pending, null);
            }
            return;
        }

        if (!gain)
            return;
        var offset = status.Id switch { 1293u => 0f, 1294u => MathF.PI, 1295u => MathF.PI * 0.5f, 1296u => -MathF.PI * 0.5f, _ => 0f };
        var duration = Math.Max(0d, (status.ExpiresAt - Now).TotalSeconds);
        st.Pending.Clear();
        st.Pending.Add((WrapAngleDrs(offset), 6.6f, Now.AddSeconds(duration)));
    }

    private void Drs2Tether(BozjaActor actor, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (tether.Id != 17u)
            return;
        if (onlyRule != null && onlyRule.Component != "FlailingStrikeBait")
            return;
        if (onlyRule == null && !DrsPart1Has("FlailingStrikeBait"))
            return;
        if (remove)
            drs2FlailingBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
        else if (Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            drs2FlailingBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
            drs2FlailingBaits.Add((actor, target, tether.Id, Now));
        }
    }

    private bool StartDrs2Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!DrsPart1IsActive(rule.Component))
            return true;
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "UnrelentingCharge":
                drs2UnrelentingAct = Activation(actor, 0.3d);
                return true;
            case "EntrapmentAttract":
                drs2AttractAct = Activation(actor, 0.8d);
                return true;
            case "EntrapmentNormal":
                InitDrs2Traps(true);
                return true;
            case "EntrapmentInescapable":
                InitDrs2Traps(false);
                var trap = cast.ActionId switch { 22401u => 2, 22403u => 1, 22405u => 3, _ => 0 };
                if (trap != 0)
                    drs2TrapToTake = trap;
                return true;
            case "FlailingStrike":
                if (cast.ActionId == 22412u)
                    drs2FlailingRotations.Add(new()
                    {
                        Origin = cast.Location == default ? Center : cast.Location,
                        Rotation = cast.Rotation ?? actor.Actor.Rotation,
                        NextActivation = Activation(actor),
                        Stamp = Now,
                        Remaining = 6,
                    });
                return true;
            case "Devour":
            case "LethalBlow":
            case "ViciousSwipe":
            case "CrazedRampage":
            case "FocusedTremorLarge":
            case "ForcefulStrike":
            case "FocusedTremorSmall":
                return false;
            default:
                return true;
        }
    }

    private bool FinishDrs2Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!DrsPart1IsActive(rule.Component))
            return true;
        switch (rule.Component)
        {
            case "FocusedTremorLarge":
            case "FocusedTremorSmall":
            case "Devour":
            case "LethalBlow":
            case "ViciousSwipe":
            case "CrazedRampage":
            case "ForcefulStrike":
                IncDrsPart1Count(rule.Component);
                return false;
            default:
                return true;
        }
    }

    private void Drs2Effect(BozjaActor caster, uint action, Vector3? position)
    {
        var pos = position ?? caster.Actor.Position;
        switch (action)
        {
            case 22426u when DrsPart1Has("UnrelentingCharge"):
                IncDrsPart1Count("UnrelentingCharge");
                drs2UnrelentingAct = Now.AddSeconds(1.6d);
                break;
            case 22398u when DrsPart1Has("EntrapmentAttract"):
                IncDrsPart1Count("EntrapmentAttract");
                drs2AttractAct = null;
                break;
            case 22430u when DrsPart1Has("EntrapmentNormal") || DrsPart1Has("EntrapmentInescapable"):
                Drs2AddTrap(0, pos, true);
                if (DrsPart1Has("EntrapmentNormal")) IncDrsPart1Count("EntrapmentNormal");
                if (DrsPart1Has("EntrapmentInescapable")) IncDrsPart1Count("EntrapmentInescapable");
                break;
            case 22432u when DrsPart1Has("EntrapmentInescapable"):
                Drs2AddTrap(1, pos, true);
                IncDrsPart1Count("EntrapmentInescapable");
                break;
            case 22431u when DrsPart1Has("EntrapmentInescapable"):
                Drs2AddTrap(2, pos, true);
                IncDrsPart1Count("EntrapmentInescapable");
                break;
            case 22433u when DrsPart1Has("EntrapmentInescapable"):
                Drs2AddTrap(3, pos, true);
                IncDrsPart1Count("EntrapmentInescapable");
                break;
            case 22411u when DrsPart1Has("LeapingSpark"):
                IncDrsPart1Count("LeapingSpark");
                break;
            case 22424u when DrsPart1Has("CrazedRampage"):
                IncDrsPart1Count("CrazedRampage");
                break;
            case 22413u when DrsPart1Has("FlailingStrike"):
                if (drs2FlailingRotations.Count > 0)
                {
                    var s = drs2FlailingRotations[0];
                    s.Rotation = WrapAngleDrs(s.Rotation + 60f * MathConstants.DegToRad);
                    s.NextActivation = Now.AddSeconds(1.6f);
                    s.Stamp = Now;
                    if (--s.Remaining <= 0)
                        drs2FlailingRotations.RemoveAt(0);
                    IncDrsPart1Count("FlailingStrike");
                }
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Drs2TrapCircles(BozjaRule rule, Drs2TrapPattern p)
    {
        var idx = 0;
        foreach (var (mask, safe) in new[]
        {
            (p.Normal & ~drs2TrapExploded, false),
            (p.Toad & ~drs2TrapExploded, drs2TrapToTake == 1),
            (p.Ice & ~drs2TrapExploded, drs2TrapToTake == 2),
            (p.Mini & ~drs2TrapExploded, drs2TrapToTake == 3),
        })
        {
            var m = mask;
            while (m != 0)
            {
                var bit = BitOperations.TrailingZeroCount(m);
                m &= m - 1;
                var cellPos = Drs2CellCenter(bit & 7, bit >> 3);
                yield return (new(-(++idx), rule, Primary!, cellPos, 0f, Now) { ShapeOverride = Drs2TrapCircle }, safe);
            }
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> Drs2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrs2 || !Active || !DrsPart1Has(rule.Component))
            yield break;
        if (rule.Component is "EntrapmentNormal" or "EntrapmentInescapable")
        {
            foreach (var item in Drs2TrapCircles(rule, drs2PotentiallyUnsafe))
                yield return item;
        }
        else if (rule.Component == "FlailingStrikeBait")
        {
            foreach (var b in drs2FlailingBaits)
            {
                if (b.Source.Actor.Dead || !ReferenceEquals(b.Target, viewer))
                    continue;
                var d = b.Target.Actor.Position - b.Source.Actor.Position;
                var rot = ReferenceEquals(b.Source, b.Target) ? b.Source.Actor.Rotation : MathF.Atan2(d.X, d.Z);
                yield return (new(-(long)b.Source.Actor.Id, rule, b.Source, b.Source.Actor.Position, rot, b.Activation)
                    { ShapeOverride = Drs2FlailingBaitCone }, false);
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> Drs2TetherLines(BozjaRule rule)
    {
        if (!IsDrs2 || !Active || rule.Component != "FlailingStrikeBait" || !DrsPart1Has(rule.Component))
            yield break;
        foreach (var b in drs2FlailingBaits)
            yield return (b.Source.Actor.Position, b.Target.Actor.Position);
    }

    private IEnumerable<BozjaAoe> Drs2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component) || Primary == null)
            yield break;
        switch (rule.Component)
        {
            case "EntrapmentNormal":
            case "EntrapmentInescapable":
                foreach (var (cast, safe) in Drs2TrapCircles(rule, drs2CurPattern))
                    yield return new(cast, Danger: false, Risky: false, SafeColor: safe);
                break;
            case "FocusedTremorSmall":
            {
                var list = Casts.Where(c => c.Rule == rule).ToArray();
                var max = Math.Min(drs2SmallTremorsRisky ? 3 : 1, list.Length);
                for (var i = 0; i < max; ++i)
                    yield return new(list[i], Danger: false, Risky: drs2SmallTremorsRisky, SafeColor: !drs2SmallTremorsRisky);
                break;
            }
            case "FlailingStrike":
                for (var i = 0; i < drs2FlailingRotations.Count; ++i)
                {
                    var s = drs2FlailingRotations[i];
                    if (s.Remaining <= 0)
                        continue;
                    var num = Math.Min(s.Remaining, 3);
                    var rot = s.Rotation;
                    var futAct = s.NextActivation > s.Stamp ? s.NextActivation : s.Stamp;
                    for (var k = 1; k < num; ++k)
                    {
                        rot = WrapAngleDrs(rot + 60f * MathConstants.DegToRad);
                        futAct = futAct.AddSeconds(1.6f);
                        yield return new(new(-(i * 4 + k), rule, Primary, s.Origin, rot, futAct)
                            { ShapeOverride = Drs2FlailingCone }, Danger: false, Risky: true);
                    }
                    yield return new(new(-(i * 4 + 3), rule, Primary, s.Origin, s.Rotation, s.NextActivation)
                        { ShapeOverride = Drs2FlailingCone }, Danger: s.Remaining > 1, Risky: true);
                }
                break;
            case "FocusedTremorLarge":
                foreach (var c in Casts.Where(c => c.Rule == rule).Take(2))
                    yield return new(c, false, true);
                break;
            case "Devour":
            case "LethalBlow":
            case "ViciousSwipe":
            case "ForcefulStrike":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false, true);
                break;
        }
    }

    private IEnumerable<string> Drs2GlobalHints(BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        if (rule.Component is "EntrapmentNormal" or "EntrapmentInescapable")
        {
            var indices = new List<int>();
            var m = drs2TrapPossible;
            while (m != 0)
            {
                indices.Add(BitOperations.TrailingZeroCount(m));
                m &= m - 1;
            }
            yield return $"Matching patterns: {(indices.Count > 0 ? string.Join(", ", indices) : "none")}";
        }
    }

    private IEnumerable<BozjaHint> Drs2Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "UnrelentingCharge":
                if (Drs2Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                break;
            case "Coerce":
            {
                var moves = Drs2Movements(viewer, rule).ToArray();
                if (moves.Length > 0 && moves[^1].From != moves[^1].To
                    && (!Arena.Contains(moves[^1].To, 0) || Casts.Any(c => c.Rule.Component == "FocusedTremorLarge" && c.Contains(moves[^1].To))))
                    yield return new("Aim for safe spot!");
                break;
            }
            case "FlailingStrikeBait":
            {
                var baits = drs2FlailingBaits.Where(b => !b.Source.Actor.Dead).Select(b =>
                {
                    var d = b.Target.Actor.Position - b.Source.Actor.Position;
                    var rot = ReferenceEquals(b.Source, b.Target) ? b.Source.Actor.Rotation : MathF.Atan2(d.X, d.Z);
                    return (b, Cast: new BozjaCast(-(long)b.Source.Actor.Id, rule, b.Source, b.Source.Actor.Position, rot, b.Activation) { ShapeOverride = Drs2FlailingBaitCone });
                }).ToArray();
                if (baits.Any(x => ReferenceEquals(x.b.Target, viewer) && Members().Any(m => !ReferenceEquals(m, viewer) && x.Cast.Contains(m.Actor.Position))))
                    yield return new("Bait away from raid!");
                if (baits.Any(x => !ReferenceEquals(x.b.Target, viewer) && x.Cast.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, float Direction)> Drs2Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "UnrelentingCharge" && drs2UnrelentingAct is { } act && Primary != null && !WindImmune(viewer, act))
        {
            var delta = viewer.Actor.Position - Primary.Actor.Position;
            var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (len > 0f)
            {
                var to = viewer.Actor.Position + new Vector3(delta.X / len * 10f, 0f, delta.Z / len * 10f);
                yield return (viewer.Actor.Position, to, MathF.Atan2(delta.X, delta.Z));
            }
        }
        else if (rule.Component == "EntrapmentAttract" && drs2AttractAct != null)
        {
            var dest = Center + new Vector3(0f, 0f, 17.5f);
            var delta = dest - viewer.Actor.Position;
            var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            var dist = MathF.Min(60f, len);
            if (dist > 0.01f)
            {
                var to = viewer.Actor.Position + new Vector3(delta.X / len * dist, 0f, delta.Z / len * dist);
                yield return (viewer.Actor.Position, to, MathF.Atan2(delta.X, delta.Z));
            }
        }
        else if (rule.Component == "Coerce" && drs2MarchStates.TryGetValue(viewer.Actor.Id, out var st))
        {
            var from = viewer.Actor.Position;
            if (st.Active is { } a)
            {
                var d = a.Speed * (float)Math.Max(0d, (a.Expire - Now).TotalSeconds);
                var (s, c) = MathF.SinCos(a.Dir);
                var to = from + new Vector3(d * s, 0f, d * c);
                yield return (from, to, a.Dir);
                from = to;
            }
            foreach (var p in st.Pending)
            {
                var d = p.Speed * 4f;
                var (s, c) = MathF.SinCos(p.Dir);
                var to = from + new Vector3(d * s, 0f, d * c);
                yield return (from, to, p.Dir);
                from = to;
            }
        }
    }

    private IEnumerable<BozjaZone> Drs2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "Devour":
            case "LethalBlow":
            case "ViciousSwipe":
            case "FocusedTremorLarge":
            case "ForcefulStrike":
            case "FocusedTremorSmall":
            case "FlailingStrike":
            {
                var idx = 0;
                foreach (var a in Drs2Visible(viewer, rule))
                    if (a.Risky)
                        yield return new($"drs2/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "FlailingStrikeBait":
                for (var i = 0; i < drs2FlailingBaits.Count; ++i)
                {
                    var b = drs2FlailingBaits[i];
                    if (b.Source.Actor.Dead)
                        continue;
                    var delta = b.Target.Actor.Position - b.Source.Actor.Position;
                    var rot = ReferenceEquals(b.Source, b.Target) ? b.Source.Actor.Rotation : MathF.Atan2(delta.X, delta.Z);
                    if (!ReferenceEquals(b.Target, viewer))
                        yield return new($"drs2/bait/{i}", rule.Component, b.Activation, Drs2FlailingBaitCone, b.Source.Actor.Position, rot);
                    else
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer))
                                continue;
                            var md = m.Actor.Position - b.Source.Actor.Position;
                            yield return new($"drs2/bait/{i}/{m.BirthOrder}", rule.Component, b.Activation,
                                new FanTemplate(100f, 60f * MathConstants.DegToRad), b.Source.Actor.Position, MathF.Atan2(md.X, md.Z));
                        }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> Drs2Damage(BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        if (rule.Component == "FlailingStrikeBait")
        {
            var active = drs2FlailingBaits.Where(b => !b.Source.Actor.Dead).ToArray();
            if (active.Length > 0)
            {
                var mask = PartyMask(p => active.Any(b => b.Target.Actor.Id == p.Actor.Id));
                if (mask != 0)
                    yield return new(mask, active[0].Activation, "Tankbuster");
            }
        }
    }
}
