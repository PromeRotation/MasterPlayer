using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate Drs7RapidBoltsCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate Drs7RapidBoltsNavCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate Drs7FoeSplitterCone = new FanTemplate(9f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs7ViciousSwipeCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate Drs7CrushingHoofCircle = new CircleTemplate(25f);

    private bool drs7BorderActive;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> drs7RapidBoltBaits = [];
    private readonly List<(Vector3 Position, int NumCasts)> drs7RapidBoltVoidzones = [];
    private (Vector3 Origin, DateTime Activation)? drs7ViciousSwipe;
    private (Vector3 Origin, DateTime Activation)? drs7CrushingHoof;
    private readonly int[] drs7FatefulMechanics = new int[8]; // 0=None, 1=AwayFromOrigin (WanderersFate 2430), 2=TowardsOrigin (SacrificesFate 2431)

    private void ClearDrs7()
    {
        drs7BorderActive = false;
        drs7RapidBoltBaits.Clear();
        drs7RapidBoltVoidzones.Clear();
        drs7ViciousSwipe = null;
        drs7CrushingHoof = null;
        Array.Clear(drs7FatefulMechanics);
    }

    private void ClearDrs7Rule(string name)
    {
        switch (name)
        {
            case "Border":
                drs7BorderActive = false;
                break;
            case "RapidBoltsBait":
                drs7RapidBoltBaits.Clear();
                break;
            case "RapidBoltsAOE":
                drs7RapidBoltVoidzones.Clear();
                break;
            case "ViciousSwipe":
                drs7ViciousSwipe = null;
                break;
            case "CrushingHoof":
                drs7CrushingHoof = null;
                break;
            case "FatefulWords":
                Array.Clear(drs7FatefulMechanics);
                break;
        }
    }

    private void BeginDrs7ViciousSwipe(BozjaRule rule)
    {
        if (Primary == null)
            return;
        var dur = DrsPart1Timeline?.CurrentExpected ?? 0f;
        drs7ViciousSwipe = (Primary.Actor.Position, Now.AddSeconds(dur));
    }

    private void TransitionDrs7Phase(int nextPhase)
    {
        DrsPart1Timeline?.Stop();
        drsPart1ActiveRules.Clear();
        drsPart1Counts.Clear();
        Casts.Clear();
        ResetAllStacks();
        if (DrsPart1Phase == 1)
        {
            Arena = DrsPart1Catalog.Drs7DefaultArena;
            Center = DrsPart1Catalog.Drs7DefaultCenter;
            drsPart1SampleRadius = DrsPart1Catalog.Drs7DefaultRadius;
            drs7BorderActive = false;
        }
        DrsPart1Phase = nextPhase;
        DrsPart1Timeline = new(this);
        DrsPart1Timeline.Begin();
    }

    private void UpdateDrs7()
    {
        if (Primary == null || Primary.Destroyed || (DrsPart1Phase == 2 && (Primary.Actor.Dead || Primary.Actor.Hp == 0)))
        {
            Active = false;
            Completed = true;
            DrsPart1Timeline?.Stop();
            Casts.Clear();
            return;
        }

        if (DrsPart1Phase == 0 && !Primary.Actor.Targetable)
            TransitionDrs7Phase(1);
        else if (DrsPart1Phase == 1 && Primary.Actor.Targetable)
            TransitionDrs7Phase(2);
    }

    private void Drs7Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (onlyRule != null && onlyRule.Component != "FatefulWords")
            return;
        if (onlyRule == null && !DrsPart1Has("FatefulWords"))
            return;
        var kind = status.Id switch
        {
            2430u => 1, // WanderersFate -> AwayFromOrigin
            2431u => 2, // SacrificesFate -> TowardsOrigin
            _ => 0,
        };
        if (kind == 0)
            return;
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        if (slot is >= 0 and < 8)
            drs7FatefulMechanics[slot] = gain ? kind : 0;
    }

    private void Drs7Icon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (icon != 160u || !DrsPart1Has("RapidBoltsBait"))
            return;
        var target = Actors.GetValueOrDefault(targetId) ?? actor;
        drs7RapidBoltBaits.Add((target, target, default));
    }

    private bool StartDrs7Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!DrsPart1IsActive(rule.Component))
            return true;
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "CrushingHoof":
                drs7CrushingHoof = (cast.Location == default ? Center : cast.Location, Activation(actor, 1d));
                return true;
            case "Whack":
            case "ThousandTonzeSwing":
            case "DevastatingBoltOuter":
            case "DevastatingBoltInner":
            case "Electrocution":
                return false;
            default:
                return true;
        }
    }

    private bool FinishDrs7Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!DrsPart1IsActive(rule.Component))
            return true;
        switch (rule.Component)
        {
            case "Border":
                if (spell.ActionId == 22467u)
                {
                    drs7BorderActive = true;
                    Arena = DrsPart1Catalog.Drs7LabArena;
                    Center = DrsPart1Catalog.Drs7LabCenter;
                    drsPart1SampleRadius = DrsPart1Catalog.Drs7LabRadius;
                }
                return true;
            case "Whack":
            case "ThousandTonzeSwing":
            case "DevastatingBoltOuter":
            case "DevastatingBoltInner":
            case "Electrocution":
                IncDrsPart1Count(rule.Component);
                return false;
            default:
                return true;
        }
    }

    private void Drs7Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        switch (action)
        {
            case 22478u when DrsPart1Has("RapidBoltsAOE"):
            {
                var pos = position ?? (caster.Cast is { Location: var cp } && cp != default ? cp : Actors.GetValueOrDefault(target)?.Actor.Position ?? caster.Actor.Position);
                var idx = drs7RapidBoltVoidzones.FindIndex(z => DistanceSquared(z.Position, pos) < 1f);
                if (idx >= 0)
                {
                    var vz = drs7RapidBoltVoidzones[idx];
                    if (vz.NumCasts + 1 < 11)
                        drs7RapidBoltVoidzones[idx] = (pos, vz.NumCasts + 1);
                    else
                        drs7RapidBoltVoidzones.RemoveAt(idx);
                }
                else
                {
                    drs7RapidBoltVoidzones.Add((pos, 0));
                }
                IncDrsPart1Count("RapidBoltsAOE");
                break;
            }
            case 22487u when DrsPart1Has("FoeSplitter"):
                IncDrsPart1Count("FoeSplitter");
                break;
            case 21842u when DrsPart1Has("ViciousSwipe"):
                IncDrsPart1Count("ViciousSwipe");
                break;
            case 23352u when DrsPart1Has("ThunderousDischarge"):
                IncDrsPart1Count("ThunderousDischarge");
                break;
            case 22486u when DrsPart1Has("CrushingHoof"):
                IncDrsPart1Count("CrushingHoof");
                drs7CrushingHoof = null;
                break;
            case 22474u when DrsPart1Has("FatefulWords"):
                IncDrsPart1Count("FatefulWords");
                break;
        }
    }

    private BozjaCast? Drs7FoeSplitterCast(BozjaRule rule, bool quantizedOrigin = true)
    {
        if (Primary == null || Primary.Actor.Dead || !Primary.Actor.Targetable || Primary.Actor.TargetId == 0)
            return null;
        var target = Actors.GetValueOrDefault(Primary.Actor.TargetId);
        if (target == null)
            return null;
        var delta = target.Actor.Position - Primary.Actor.Position;
        var rot = ReferenceEquals(Primary, target) ? Primary.Actor.Rotation : MathF.Atan2(delta.X, delta.Z);
        var origin = quantizedOrigin ? DungeonEncounter.QuantizedDungeonPosition(Primary.Actor.Position) : Primary.Actor.Position;
        return new(-(long)Primary.Actor.Id, rule, Primary, origin, rot, default)
            { Target = target, ShapeOverride = Drs7FoeSplitterCone };
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> Drs7ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrs7 || !Active || !DrsPart1Has(rule.Component) || Primary == null)
            yield break;
        if (rule.Component == "FoeSplitter")
        {
            if (Drs7FoeSplitterCast(rule) is { } cleave)
                yield return (cleave, false);
        }
        else if (rule.Component == "ViciousSwipe" && drs7ViciousSwipe != null)
        {
            yield return (new(-(long)Primary.Actor.Id, rule, Primary, Primary.Actor.Position, 0f, Now)
                { ShapeOverride = Drs7ViciousSwipeCircle }, false);
        }
        else if (rule.Component == "RapidBoltsBait")
        {
            foreach (var b in drs7RapidBoltBaits)
                if (ReferenceEquals(b.Target, viewer))
                    yield return (new(-(long)b.Target.Actor.Id, rule, b.Target,
                        DungeonEncounter.QuantizedDungeonPosition(b.Target.Actor.Position), 0f, b.Activation)
                        { ShapeOverride = Drs7RapidBoltsCircle }, false);
        }
    }

    private IEnumerable<BozjaAoe> Drs7Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component) || Primary == null)
            yield break;
        switch (rule.Component)
        {
            case "Border":
                if (!drs7BorderActive)
                    yield return new(new(-1, rule, Primary, Center, 0f, default)
                        { ShapeOverride = DrsPart1Catalog.Drs7BorderTemplate }, false, true);
                break;
            case "RapidBoltsAOE":
                for (var i = 0; i < drs7RapidBoltVoidzones.Count; ++i)
                    yield return new(new(-(i + 1), rule, Primary, drs7RapidBoltVoidzones[i].Position, 0f, default)
                        { ShapeOverride = Drs7RapidBoltsCircle }, false, true);
                break;
            case "CrushingHoof":
                if (drs7CrushingHoof is { } ch)
                    yield return new(new(-1, rule, Primary, ch.Origin, 0f, ch.Activation)
                        { ShapeOverride = Drs7CrushingHoofCircle }, false, true);
                break;
            case "Whack":
            case "ThousandTonzeSwing":
            case "DevastatingBoltOuter":
            case "DevastatingBoltInner":
            case "Electrocution":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false, true);
                break;
        }
    }

    private IEnumerable<BozjaHint> Drs7Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "FoeSplitter":
                if (Drs7FoeSplitterCast(rule, quantizedOrigin: false) is { } cleave && cleave.Target != null
                    && !ReferenceEquals(cleave.Target, viewer) && cleave.Contains(DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position)))
                    yield return new("GTFO from cleave!");
                break;
            case "RapidBoltsBait":
            {
                var own = drs7RapidBoltBaits.FirstOrDefault(b => ReferenceEquals(b.Target, viewer));
                if (own.Target != null)
                {
                    var tp = DungeonEncounter.QuantizedDungeonPosition(own.Target.Actor.Position);
                    var inDanger = Members().Any(m => !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, tp) <= 25f);
                    yield return new("Spread!", inDanger);
                    yield break;
                }
                foreach (var b in drs7RapidBoltBaits)
                {
                    if (!ReferenceEquals(b.Target, viewer)
                        && DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(b.Target.Actor.Position)) <= 25f)
                    {
                        yield return new("GTFO from spreads!");
                        yield break;
                    }
                }
                break;
            }
            case "ViciousSwipe":
                if (Drs7Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                break;
            case "FatefulWords":
                if (Drs7Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)
                    || Casts.Any(c => (c.Rule.Component is "Electrocution" or "DevastatingBoltOuter" or "DevastatingBoltInner") && c.Contains(m.To))))
                    yield return new("About to be knocked into danger!");
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, float Direction)> Drs7Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "ViciousSwipe" && drs7ViciousSwipe is { } vs && !WindImmune(viewer, vs.Activation)
            && DistanceSquared(viewer.Actor.Position, vs.Origin) <= 64f)
        {
            var delta = viewer.Actor.Position - vs.Origin;
            var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (len > 0f)
            {
                var to = viewer.Actor.Position + new Vector3(delta.X / len * 15f, 0f, delta.Z / len * 15f);
                yield return (viewer.Actor.Position, to, MathF.Atan2(delta.X, delta.Z));
            }
        }
        else if (rule.Component == "FatefulWords")
        {
            var slot = Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1;
            var mech = slot is >= 0 and < 8 ? drs7FatefulMechanics[slot] : 0;
            if (mech != 0)
            {
                var delta = mech == 1 ? viewer.Actor.Position - Center : Center - viewer.Actor.Position;
                var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                var dist = mech == 1 ? 6f : MathF.Min(6f, len);
                if (dist > 0.01f)
                {
                    var to = viewer.Actor.Position + new Vector3(delta.X / len * dist, 0f, delta.Z / len * dist);
                    yield return (viewer.Actor.Position, to, MathF.Atan2(delta.X, delta.Z));
                }
            }
        }
    }

    private IEnumerable<BozjaZone> Drs7Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "Border":
            case "RapidBoltsAOE":
            case "CrushingHoof":
            case "Whack":
            case "ThousandTonzeSwing":
            case "DevastatingBoltOuter":
            case "DevastatingBoltInner":
            case "Electrocution":
            {
                var idx = 0;
                foreach (var a in Drs7Visible(viewer, rule))
                    if (a.Risky)
                        yield return new($"drs7/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "FoeSplitter":
                if (Drs7FoeSplitterCast(rule) is { } cleave)
                {
                    if (!ReferenceEquals(cleave.Target, viewer))
                    {
                        yield return new("drs7/foesplitter", rule.Component, cleave.Activation, cleave.Shape!, cleave.Origin, cleave.Rotation);
                    }
                    else
                    {
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer))
                                continue;
                            var delta = m.Actor.Position - cleave.Source.Actor.Position;
                            yield return new($"drs7/foesplitter/{m.BirthOrder}", rule.Component, cleave.Activation,
                                new FanTemplate(100f, 90f * MathConstants.DegToRad), cleave.Origin, MathF.Atan2(delta.X, delta.Z));
                        }
                    }
                }
                break;
            case "RapidBoltsBait":
            {
                var party = Members().ToArray();
                if (party.Length < 2)
                    break;
                for (var i = 0; i < drs7RapidBoltBaits.Count; ++i)
                {
                    var b = drs7RapidBoltBaits[i];
                    if (!ReferenceEquals(b.Target, viewer))
                    {
                        yield return new($"drs7/bolts/{i}", rule.Component, b.Activation, Drs7RapidBoltsNavCircle,
                            DungeonEncounter.QuantizedDungeonPosition(b.Target.Actor.Position), 0f);
                    }
                    else
                    {
                        foreach (var m in party)
                        {
                            if (drs7RapidBoltBaits.Any(x => ReferenceEquals(x.Target, m)))
                                continue;
                            yield return new($"drs7/bolts/{m.BirthOrder}", rule.Component, b.Activation, Drs7RapidBoltsNavCircle,
                                DungeonEncounter.QuantizedDungeonPosition(m.Actor.Position), 0f);
                        }
                    }
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> Drs7Damage(BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        if (rule.Component == "RapidBoltsBait" && drs7RapidBoltBaits.Count > 0)
        {
            var mask = PartyMask(p => drs7RapidBoltBaits.Any(b => b.Target.Actor.Id == p.Actor.Id));
            if (mask != 0)
                yield return new(mask, drs7RapidBoltBaits[0].Activation, "Raidwide");
        }
    }
}
