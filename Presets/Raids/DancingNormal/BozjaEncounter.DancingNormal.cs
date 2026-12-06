using System.Numerics;
using System.Runtime.InteropServices;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDancingNormal => Definition == DancingNormalCatalog.Definition;
    private readonly List<BozjaCast> dancingSpots = [], dancingFloor = [], dancingSteps = [], dancingWaves = [], dancingTwists = [];
    private bool dancingSpotActive, dancingFirstFloor = true;
    private bool? dancingFloorSet;
    private int dancingFloorCount, dancingWaveCount, dancingWavesStarted;
    private int? dancingSafeWave;

    private BozjaRule DancingRule(string component) => Definition.Rules.Single(r => r.Component == component);
    private BozjaCast DancingCast(string component, BozjaActor actor, GeometryTemplate shape, Vector3 point, float rotation, DateTime at)
        => new(++serial, DancingRule(component), actor, point, rotation, at) { ShapeOverride = shape };

    private void ClearDancingNormal()
    {
        dancingSpots.Clear();
        dancingFloor.Clear();
        dancingSteps.Clear();
        dancingWaves.Clear();
        dancingTwists.Clear();
        dancingSpotActive = false;
        dancingFirstFloor = true;
        dancingFloorSet = null;
        dancingSafeWave = null;
        dancingFloorCount = dancingWaveCount = dancingWavesStarted = 0;
    }

    private static Vector3 DancingDirection(float rotation)
    {
        var (sin, cos) = Math.SinCos(rotation);
        return new((float)sin, 0, (float)cos);
    }

    private bool StartDancingNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDancingNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component != "TwoFourSnapTwist") return true;
        var spell = actor.Cast!;
        var rotation = spell.Rotation ?? actor.Actor.Rotation;
        var point = spell.Location with { Y = 0 };
        var shape = RayRectangleTemplate.Symmetric(40, 20);
        dancingTwists.Add(DancingCast(rule.Component, actor, shape, point, rotation, Activation(actor)));
        dancingTwists.Add(DancingCast(rule.Component, actor, shape, point - 5 * DancingDirection(rotation),
            rotation + 180 * (MathF.PI / 180), Activation(actor, 3.5d)));
        return true;
    }

    private bool FinishDancingNormal(BozjaRule rule, ReplayCast spell)
    {
        if (!IsDancingNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        if (rule.Component == "TwoFourSnapTwist" && dancingTwists.Count != 0
            && spell.ActionId is 42705 or 42706 or 42724 or 42725)
        {
            var count = dancingTwists.Count;
            dancingTwists.RemoveAt(0);
            if (count == 2)
            {
                var next = dancingTwists[0];
                dancingTwists[0] = next with { Origin = next.Origin - 5 * DancingDirection(next.Rotation) };
            }
        }
        return true;
    }

    private void DancingTimeline(BozjaActor actor, ushort id)
    {
        if (!IsDancingNormal) return;
        if (dancingSpotActive && id is 0x2FCF or 0x2FD0)
        {
            var first = Party.Select(p => Actors.GetValueOrDefault(p.EntityId)).OfType<BozjaActor>()
                .Any(a => a.Statuses.Any(s => s?.Id == 4460));
            if (first && dancingSpots.Count == 6) dancingSpots.RemoveRange(0, 3);
            else if (!first) dancingSpots.Clear();
            dancingSpotActive = false;
        }
        else if (dancingSpots.Count == 0 && id == 0x11DC)
        {
            Vector3[] three =
            [
                new(87.48f, 0, 112.474f), new(112.474f, 0, 99.992f), new(99.992f, 0, 87.48f),
                new(112.474f, 0, 87.48f), new(87.48f, 0, 99.992f), new(99.992f, 0, 112.474f),
            ];
            var pos = actor.Actor.Position with { Y = 0 };
            Vector3[] positions = [];
            if (pos == new Vector3(112.5f, 0, 87.5f)) positions = three;
            else if (pos == new Vector3(87.5f, 0, 112.5f)) positions = three.Reverse().ToArray();
            else if (pos == new Vector3(95, 0, 87.5f))
                positions = [new(94.987f, 0, 87.48f), new(104.997f, 0, 112.474f), new(112.474f, 0, 94.987f), new(87.48f, 0, 104.997f)];
            else if (pos == new Vector3(95, 0, 112.5f))
                positions = [new(104.997f, 0, 87.48f), new(87.48f, 0, 94.987f), new(112.474f, 0, 104.997f), new(94.987f, 0, 112.474f)];
            foreach (var point in positions)
                dancingSpots.Add(DancingCast("Spotlight", actor, new CircleTemplate(2.5f), point, 0, default));
        }
    }

    private void DancingIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (!IsDancingNormal || !Active) return;
        if (icon == 601)
        {
            dancingSpotActive = true;
            for (var i = 0; i < dancingSpots.Count; ++i)
                dancingSpots[i] = dancingSpots[i] with { Activation = Now.AddSeconds(8d) };
        }
        if (icon == 471 && Primary != null)
            SeekerBaits.Add(new(++serial, DancingRule("DeepCut"), Primary,
                Actors.GetValueOrDefault(targetId) ?? actor, 0, Now.AddSeconds(5d)));
    }

    private void DancingModel(BozjaActor actor, byte model)
    {
        if (!IsDancingNormal || !Active || actor.IsPet || actor.Actor.Oid != 0x47B7 || model is not (5 or 7)) return;
        var count = dancingSteps.Count;
        var act = count == 0 ? Now.AddSeconds(18.2d) : dancingSteps[0].Activation.AddSeconds(count * 2d);
        var rotation = (model == 5 ? 89.999f : -90.004f) * (MathF.PI / 180);
        var point = DungeonEncounter.QuantizedDungeonPosition(Center);
        if (count == 1) point += 5 * DancingDirection(rotation);
        dancingSteps.Add(DancingCast("LetsDance", actor, RayRectangleTemplate.Symmetric(90, 25), point, rotation, act));
    }

    private void DancingMap(byte index, uint state)
    {
        if (!IsDancingNormal || !Active || Primary == null) return;
        if (index == 3 && dancingFloorSet == null)
        {
            for (var offset = 0; offset < 2; ++offset)
                for (var row = 0; row < 8; ++row)
                    for (var col = (row + offset) & 1; col < 8; col += 2)
                        dancingFloor.Add(DancingCast("FunkyFloor", Primary, new RectangleTemplate(5, 5),
                            new(82.5f + col * 5f, 0, 82.5f + row * 5), 0, Now.AddSeconds(3.2d)));
            dancingFloorSet = state switch { 0x20001 => true, 0x200010 => false, _ => dancingFloorSet };
        }
        if (index != 4) return;
        int? safe = state switch
        {
            0x04000400 => 1,
            0x00020002 or 0x08000800 => 2,
            0x10001000 or 0x00100010 => 3,
            0x20002000 or 0x00200020 => 4,
            0x00400040 or 0x40004000 => 5,
            0x80008000 => 6,
            _ => null,
        };
        if (state == 0x80004) ++dancingWavesStarted;
        if (safe is not { } value) return;
        dancingSafeWave = value;
        for (var col = 0; col < 8; ++col)
            if (col != value)
                dancingWaves.Add(DancingCast("RideTheWaves", Primary, RayRectangleTemplate.Symmetric(5, 15),
                    new(82.5f + col * 5f, 0, 70), 0, Now.AddSeconds(3d)));
    }

    private void DancingEffect(uint action)
    {
        if (!IsDancingNormal) return;
        if (action == 42695)
        {
            var first = SeekerBaits.FindIndex(b => b.Rule.Component == "DeepCut");
            if (first >= 0) SeekerBaits.RemoveAt(first);
        }
        if (action == 39900 && dancingSteps.Count > 0)
        {
            var count = dancingSteps.Count;
            dancingSteps.RemoveAt(0);
            if (count > 1)
            {
                var first = dancingSteps[0];
                dancingSteps[0] = first with { Origin = first.Origin - 5 * DancingDirection(first.Rotation) };
                if (count > 2)
                {
                    var second = dancingSteps[1];
                    dancingSteps[1] = second with { Origin = second.Origin + 5 * DancingDirection(second.Rotation) };
                }
            }
        }
        if (action == 42742)
        {
            ++dancingFloorCount;
            if (dancingFirstFloor && dancingFloorCount == 5 || !dancingFirstFloor && dancingFloorCount == 6)
            {
                dancingFloor.Clear();
                dancingFloorCount = 0;
                dancingFirstFloor = false;
                dancingFloorSet = null;
            }
            else
            {
                dancingFloorSet = !dancingFloorSet;
                var aoes = CollectionsMarshal.AsSpan(dancingFloor);
                var start = dancingFloorSet == true ? 0 : 32;
                for (var i = 0; i < 32; ++i)
                    aoes[start + i] = aoes[start + i] with { Activation = Now.AddSeconds(4d) };
            }
        }
        if (action == 42744)
        {
            ++dancingWaveCount;
            if (dancingWaves.Count > 6 && dancingWaveCount is 10 or 16)
            {
                dancingWaves.RemoveRange(0, 7);
                --dancingWavesStarted;
            }
            if (dancingWaveCount is 3 or 7) dancingSafeWave = null;
            if (dancingWaves.Count == 0) { dancingWaveCount = 0; return; }
            var aoes = CollectionsMarshal.AsSpan(dancingWaves);
            var max = dancingWavesStarted == 1 ? 7 : 14;
            for (var i = 0; i < max; ++i)
                aoes[i] = aoes[i] with { Origin = aoes[i].Origin + new Vector3(0, 0, 5), Activation = Now.AddSeconds(2d) };
        }
    }

    private void UpdateDancingNormal()
    {
        if (IsDancingNormal) SeekerBaits.RemoveAll(b => b.Target.Actor.Dead);
    }

    private IEnumerable<BozjaAoe> DancingVisible(BozjaRule rule)
    {
        if (!IsDancingNormal) yield break;
        IEnumerable<BozjaCast> list = rule.Component switch
        {
            "Spotlight" when dancingSpotActive => dancingSpots.Count == 6 ? dancingSpots.Take(3) : dancingSpots,
            "FunkyFloor" when dancingFloorSet is { } set => set ? dancingFloor.Take(32) : dancingFloor.Skip(32),
            "LetsDance" => dancingSteps.Take(2),
            "RideTheWaves" => dancingWaves,
            "TwoFourSnapTwist" => dancingTwists.Take(2),
            _ => [],
        };
        foreach (var cast in list)
            yield return new(cast, false, rule.Component != "Spotlight", rule.Component == "Spotlight");
    }

    private IEnumerable<BozjaZone> DancingNavigation(BozjaRule rule)
    {
        if (!IsDancingNormal || rule.Kind != BozjaRuleKind.Artillery) yield break;
        if (rule.Component == "Spotlight" && dancingSpotActive && dancingSpots.Count >= 2)
            yield return new("dancing/spot", rule.Component, dancingSpots[0].Activation, null, default, 0,
                Join: dancingSpots.Take(dancingSpots.Count == 6 ? 3 : dancingSpots.Count).Select(c => c.Origin).ToArray(), JoinRadius: 2.5f);
        foreach (var aoe in DancingVisible(rule).Where(a => a.Risky))
            yield return new($"dancing/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape,
                aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component == "RideTheWaves" && DancingWaveSafe is { } safe)
            yield return new("dancing/wave/safe", rule.Component,
                dancingWaves[dancingWavesStarted <= 1 ? 0 : 7].Activation.AddSeconds(1d),
                new MerchantSwordInvertedTemplate(new RectangleTemplate(5, 5), safe.Origin + new Vector3(0, 0, 2.5f), 0), default, 0);
    }

    internal BozjaCast? DancingWaveSafe => IsDancingNormal && Active && dancingSafeWave is { } index && Primary != null
        ? new(0, DancingRule("RideTheWaves"), Primary, new(82.5f + index * 5f, 0, 80), 0, default)
            { ShapeOverride = RayRectangleTemplate.Symmetric(5, 5) } : null;

    private IEnumerable<BozjaHint> DancingHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsDancingNormal && rule.Component == "Spotlight" && dancingSpotActive)
            yield return new("Go into a spotlight!", !DancingVisible(rule).Any(a => a.Cast.Contains(viewer.Actor.Position)));
    }
}
