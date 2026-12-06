using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsHalone => Definition.Key == "A23Halone";
    internal bool HasHaloneDrawing => IsHalone && Primary != null && !Completed;
    internal int HalonePhase { get; private set; }
    internal BozjaDelubrumTimeline? HaloneTimeline { get; private set; }
    internal HaloneTetrapagos HaloneTetrapagos { get; private set; } = new();
    internal HaloneLochos HaloneLochos { get; private set; } = new(10.9d);
    internal HaloneThousandfoldThrust HaloneThrust { get; private set; } = new();
    internal HaloneWillOfTheFury HaloneWill { get; private set; } = new();
    internal HaloneOctagons HaloneOctagons { get; private set; } = new();
    private readonly List<BozjaRule> haloneRules = [];
    private readonly Dictionary<string, int> haloneCounts = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> haloneViews = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<uint, List<BozjaActor>> haloneAdds = [];

    internal IReadOnlyList<BozjaActor> HaloneAdds(uint oid)
    {
        if (!haloneAdds.TryGetValue(oid, out var list))
            haloneAdds[oid] = list = Actors.Values.Where(a => a.Actor.Oid == oid).ToList();
        return list;
    }
    internal bool HaloneAddsActive(uint oid) => HaloneAdds(oid).Any(a => a.Actor.Targetable && !a.Actor.Dead);
    internal bool HaloneHas(string component) => component == "Lochos"
        ? haloneRules.Any(r => r.Component is "Lochos1" or "Lochos2")
        : haloneRules.Any(r => r.Component == component);
    internal int HaloneCount(string component) => component switch
    {
        "Tetrapagos" => HaloneTetrapagos.NumCasts,
        "Lochos" => HaloneLochos.NumCasts,
        "ThousandfoldThrust" => HaloneThrust.NumCasts,
        "WillOfTheFury" => HaloneWill.NumCasts,
        _ => haloneCounts.GetValueOrDefault(component),
    };
    internal int HaloneCasters(string component) => Casts.Count(c => c.Rule.Component == component);

    private void BeginHalone()
    {
        HalonePhase = 0;
        HaloneTimeline = new(this);
        HaloneTimeline.Begin();
    }

    internal void ActivateHalone(string component)
    {
        DeactivateHalone(component);
        var rule = Definition.Rules.Single(r => r.Component == component);
        if (rule.EnemyOid != 0) _ = HaloneAdds(rule.EnemyOid);
        switch (component)
        {
            case "Tetrapagos": HaloneTetrapagos = new(); break;
            case "Lochos1": HaloneLochos = new(10.9d); break;
            case "Lochos2": HaloneLochos = new(14.8d); break;
            case "ThousandfoldThrust": HaloneThrust = new(); break;
            case "WillOfTheFury": HaloneWill = new(); break;
            case "Octagons": HaloneOctagons = new(); break;
        }
        haloneRules.Add(rule);
        foreach (var actor in Actors.Values)
            if (actor.NativeNpc && actor.Cast != null) Start(actor, rule);
    }

    internal void DeactivateHalone(string component)
    {
        foreach (var rule in haloneRules.Where(r => r.Component == component
            || component == "Lochos" && r.Component is "Lochos1" or "Lochos2").ToArray())
        {
            haloneRules.Remove(rule);
            Casts.RemoveAll(c => c.Rule == rule);
            haloneCounts.Remove(rule.Component);
            ResetStacks(rule);
            foreach (var key in haloneViews.Where(p => p.Value.Rule == rule).Select(p => p.Key).ToArray()) haloneViews.Remove(key);
        }
    }

    private void ClearHalone()
    {
        HaloneTimeline?.Stop();
        HaloneTimeline = null;
        foreach (var rule in haloneRules.ToArray()) DeactivateHalone(rule.Component);
        haloneCounts.Clear();
        haloneViews.Clear();
        haloneAdds.Clear();
        HaloneTetrapagos.Clear();
        HaloneLochos.Clear();
        HaloneThrust.Clear();
        HaloneWill.Clear();
        HaloneOctagons = new();
        HalonePhase = 0;
    }

    private bool StartHalone(BozjaActor actor, BozjaRule rule)
    {
        if (!IsHalone) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "Tetrapagos":
                HaloneTetrapagos.Start(spell.ActionId, spell.Location, actor.Actor.Rotation, Activation(actor, 7.3d));
                return true;
            case "ThousandfoldThrust":
                HaloneThrust.Start(spell.ActionId, spell.Location, spell.Rotation ?? 0, Activation(actor));
                return true;
            case "WillOfTheFury":
                HaloneWill.Start(spell.ActionId, spell.Location, Activation(actor));
                return true;
            case "DoomSpear":
                Casts.Add(new(++serial, rule, actor, spell.Location, 0, Activation(actor)));
                return true;
        }
        return rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.CastCounter;
    }

    private bool FinishHalone(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsHalone) return false;
        if (actor.NativeNpc)
        {
            if (rule.Component == "Tetrapagos") HaloneTetrapagos.Finish(spell.ActionId, spell.Location);
            if (rule.Component == "WillOfTheFury") HaloneWill.Finish(spell.ActionId, spell.Location, Now);
            if (rule.Component == "DoomSpear" && rule.Actions.Contains(spell.ActionId))
            {
                haloneCounts[rule.Component] = HaloneCount(rule.Component) + 1;
                var index = Casts.FindIndex(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                if (index >= 0) Casts.RemoveAt(index);
            }
            if (rule.Kind == BozjaRuleKind.Spread && rule.Actions.Contains(spell.ActionId))
            {
                var index = Casts.FindIndex(c => c.Rule == rule && c.Target?.Actor.Id == spell.TargetId);
                if (index >= 0)
                {
                    Casts.RemoveAt(index);
                    haloneCounts[rule.Component] = HaloneCount(rule.Component) + 1;
                }
            }
        }
        return rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.CastCounter or BozjaRuleKind.Tower or BozjaRuleKind.Spread;
    }

    private void HaloneEffect(uint action)
    {
        if (!IsHalone) return;
        foreach (var rule in haloneRules)
        {
            if (!rule.Actions.Contains(action)) continue;
            if (rule.Component is "Lochos1" or "Lochos2") HaloneLochos.Effect(action);
            else if (rule.Component == "ThousandfoldThrust") HaloneThrust.Effect(action);
            else if (rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.CastCounter or BozjaRuleKind.CircleBait)
                haloneCounts[rule.Component] = HaloneCount(rule.Component) + 1;
        }
    }

    private void HaloneMap(byte index, uint state)
    {
        if (!IsHalone || !Active) return;
        foreach (var rule in haloneRules)
            if (rule.Component is "Lochos1" or "Lochos2") HaloneLochos.Map(index, state, Center, Now);
            else if (rule.Component == "Octagons")
            {
                HaloneOctagons.Map(index, state, Now);
                if (HaloneOctagons.Arena is { } arena) { Arena = arena; Center = arena.Position; }
            }
    }

    internal void RestoreHaloneArena()
    {
        Center = Definition.Center;
        Arena = new CircleGeometry(Center, 29.5f);
    }

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> HalonePriorityPlayers(BozjaActor viewer)
    {
        if (!IsHalone || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Spread && ReferenceEquals(c.Target, actor));
            var interesting = Casts.Any(c => c.Rule.Kind == BozjaRuleKind.Stack && ReferenceEquals(c.Target, actor)
                || c.Rule.Kind == BozjaRuleKind.CircleBait && !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor));
            if (danger || interesting) yield return (member.Slot, actor, danger);
        }
    }

    internal Vector3 HaloneMarkerPoint(Vector3 point)
    {
        if (Arena is AllianceArenaGeometry custom) return custom.MarkerPoint(point);
        var offset = point - Center;
        offset.Y = 0;
        var length = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
        return Center + (length > SampleRadius ? offset * SampleRadius / length : offset);
    }

    internal IEnumerable<BozjaActor> HaloneDrawAdds(BozjaRule rule)
        => IsHalone && Active && rule.Component is "GlacialSpearSmall" or "GlacialSpearLarge"
            ? HaloneAdds(rule.EnemyOid).Where(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable) : [];

    private IEnumerable<BozjaAoe> HaloneVisible(BozjaRule rule)
    {
        if (!IsHalone) yield break;
        IEnumerable<SuperiorFlightAoe> list = rule.Component switch
        {
            "Tetrapagos" => HaloneTetrapagos.Visible(),
            "Lochos1" or "Lochos2" => HaloneLochos.Aoes,
            "ThousandfoldThrust" => HaloneThrust.Aoes,
            "WillOfTheFury" => HaloneWill.Aoes,
            "Octagons" => HaloneOctagons.Aoes,
            _ => [],
        };
        foreach (var aoe in list)
        {
            if (!haloneViews.TryGetValue(aoe, out var cast))
                haloneViews[aoe] = cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation) { ShapeOverride = aoe.Shape };
            yield return new(cast, aoe.Danger, aoe.Risky);
        }
    }

    private void UpdateHalone()
    {
        if (!IsHalone || !Active || Primary == null) return;
        if (PrimaryPhaseComplete(Primary))
        {
            Active = false; Completed = true;
            ClearHalone(); Casts.Clear();
            return;
        }
        if (HalonePhase == 0 && !Primary.Actor.Targetable)
        {
            HaloneTimeline?.Stop();
            foreach (var rule in haloneRules.ToArray()) DeactivateHalone(rule.Component);
            HalonePhase = 1;
            HaloneTimeline = new(this);
            HaloneTimeline.Begin();
        }
        HaloneTimeline?.Update();
        HaloneTetrapagos.Update();
        HaloneWill.Update();
    }
}
