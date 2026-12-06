using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMerchantDarya => Definition.PrimaryOid == 0x4A8F;
    internal MerchantDaryaEchoes DaryaEchoes { get; } = new();
    private readonly List<BozjaCast> daryaHydro = [], daryaSpears = [], daryaTreasure = [], daryaTides = [], daryaWaves = [];
    private readonly List<Vector3> daryaBalls = [];
    private readonly Dictionary<ulong, BozjaMarchState> daryaMarch = [];
    private DateTime daryaBallActivation;

    private void ClearMerchantDarya()
    {
        DaryaEchoes.Clear();
        daryaHydro.Clear();
        daryaSpears.Clear();
        daryaTreasure.Clear();
        daryaTides.Clear();
        daryaWaves.Clear();
        daryaBalls.Clear();
        daryaMarch.Clear();
        daryaBallActivation = default;
    }

    private void DaryaCreated(BozjaActor actor, BozjaRule? rule = null)
    {
        if (!IsMerchantDarya || !Active) return;
        if (actor.NativeNpc && (rule == null || rule.Component == "EchoedSerenade")) DaryaEchoes.Created(actor);
        if (actor.NativeNpc && actor.Actor.Oid == 0x1EBF1B && (rule == null || rule.Component == "Hydrofall"))
            daryaHydro.Add(new(++serial, Definition.Rules.Single(r => r.Component == "Hydrofall"),
                actor, actor.Actor.Position with { Y = 0 }, 0, default) { ShapeOverride = new CircleTemplate(12) });
    }

    private void DaryaDestroyed(BozjaActor actor)
    {
        if (!IsMerchantDarya || !Active) return;
        DaryaEchoes.Destroyed(actor);
        if (actor.Actor.Oid == 0x1EBF1E) daryaSpears.Clear();
    }

    internal void TargetVfx(ulong source, uint id)
    {
        if (!IsMerchantDarya || !Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        DaryaEchoes.Vfx(actor, id, Definition.Rules.Single(r => r.Component == "EchoedSerenade"), () => ++serial);
    }

    private bool StartMerchantDarya(BozjaActor actor, BozjaRule rule)
    {
        if (!IsMerchantDarya) return false;
        var cast = actor.Cast!;
        var position = actor.Actor.Position with { Y = 0 };
        switch (rule.Component)
        {
            case "EchoedSerenade":
                // CastFinishAt uses NPCRemainingTime (+0.3), not AdjustedTotalTime.
                if (cast.ActionId is 45772 or 45773) DaryaEchoes.CastFinished = Activation(actor);
                return true;
            case "NearFarTide":
                if (cast.ActionId is 45794 or 45797)
                {
                    GeometryTemplate circle = new CircleTemplate(10), donut = new DonutTemplate(10, 40);
                    daryaTides.Add(new(++serial, rule, actor, position, 0, Activation(actor))
                        { ShapeOverride = cast.ActionId == 45794 ? circle : donut });
                    daryaTides.Add(new(++serial, rule, actor, position, 0, Activation(actor).AddSeconds(3d))
                        { ShapeOverride = cast.ActionId == 45794 ? donut : circle });
                }
                return true;
            case "CeaselessCurrent":
                if (cast.ActionId == 45789)
                {
                    var angle = MathF.Round(actor.Actor.Rotation * (180 / MathF.PI)) * (MathF.PI / 180);
                    merchantsExas.Add(new(new(++serial, rule, actor, position, cast.Rotation ?? actor.Actor.Rotation, Activation(actor))
                        { ShapeOverride = new RectangleTemplate(40, 8) },
                        8 * new Vector3((float)Math.Sin(angle), 0, (float)Math.Cos(angle)), 5, 2, 2.1d));
                }
                return true;
            case "BigWave":
                if (cast.ActionId == 45786)
                    daryaWaves.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                else if (cast.ActionId == 45787)
                {
                    daryaBalls.Add(position);
                    daryaBallActivation = Activation(actor);
                }
                return true;
            case "AquaSpear":
                daryaSpears.Add(new(++serial, rule, actor, position, 0, default) { ShapeOverride = new RectangleTemplate(8, 8) });
                return true;
            case "Hydrofall":
            case "SunkenTreasure":
            case "AlluringOrder":
            case "SirenSphere":
                return true;
            default:
                return false;
        }
    }

    private bool FinishMerchantDarya(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (!IsMerchantDarya) return false;
        switch (rule.Component)
        {
            case "EchoedSerenade":
                if (cast.ActionId is 45774 or 45775) DaryaEchoes.Finish();
                return true;
            case "Hydrofall":
                if (cast.ActionId == 45777) daryaHydro.Clear();
                return true;
            case "SunkenTreasure":
                if (cast.ActionId == 45779 && daryaTreasure.Count > 0) daryaTreasure.RemoveAt(0);
                return true;
            case "BigWave":
                if (cast.ActionId == 45786)
                {
                    var index = daryaWaves.FindIndex(c => ReferenceEquals(c.Source, actor));
                    if (index >= 0) daryaWaves.RemoveAt(index);
                }
                else if (cast.ActionId == 45787) { daryaBalls.Clear(); daryaBallActivation = default; }
                return true;
            case "NearFarTide":
            case "CeaselessCurrent":
            case "AlluringOrder":
            case "AquaSpear":
            case "SirenSphere":
                return true;
            default:
                return false;
        }
    }

    private void DaryaEffect(BozjaActor caster, uint action)
    {
        if (!IsMerchantDarya || !Active) return;
        if (action is 45794 or 45795 or 45797 or 45798 && daryaTides.Count > 0) daryaTides.RemoveAt(0);
        if (action == 45802)
        {
            var index = SeekerBaits.FindIndex(b => b.Rule.Component == "Hydrocannon");
            if (index >= 0) SeekerBaits.RemoveAt(index);
        }
        if (action is not (45789 or 45790)) return;
        var position = caster.Actor.Position with { Y = 0 };
        var lineIndex = merchantsExas.FindIndex(l => AlmostEqual(l.Cast.Origin, position));
        if (lineIndex < 0) return;
        var line = merchantsExas[lineIndex];
        line.Cast = line.Cast with { Origin = position + line.Advance, Activation = Now.AddSeconds(line.Interval) };
        --line.Left;
        if (line.Left == 0) merchantsExas.RemoveAt(lineIndex);
        ++merchantsExaVersion;
    }

    private void DaryaAnimation(ulong source, uint state)
    {
        if (!IsMerchantDarya || !Active || state != 0x00100020
            || Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EBF1C } actor) return;
        daryaTreasure.Add(new(++serial, Definition.Rules.Single(r => r.Component == "SunkenTreasure"),
            actor, actor.Actor.Position with { Y = 0 }, 0, Now.AddSeconds(7.7d)) { ShapeOverride = new CircleTemplate(18) });
    }

    private void DaryaStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsMerchantDarya || !Active || status.Id is not (2161 or 1257 or 3629)) return;
        if (!daryaMarch.TryGetValue(actor.Actor.Id, out var march)) daryaMarch.Add(actor.Actor.Id, march = new());
        march.Apply(status.Id == 2161 ? 0 : 4, gain, status.ExpiresAt, 3f);
    }

    private void DaryaIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsMerchantDarya || !Active || Primary == null || icon != 471) return;
        SeekerBaits.Add(new(++serial, Definition.Rules.Single(r => r.Component == "Hydrocannon"),
            Primary, Actors.GetValueOrDefault(target) ?? actor, 0, Now.AddSeconds(5.1d)));
    }

    private IEnumerable<BozjaActor> DaryaSpheres()
        => Actors.Values.Where(a => a.Actor.Oid == 0x4A93 && !a.Destroyed && !a.Actor.Dead
            && a.Actor.RenderFlags.GetValueOrDefault() == 0 && a.Actor.EventState != 7);

    private IEnumerable<BozjaAoe> DaryaVisible(BozjaRule rule)
    {
        if (!IsMerchantDarya || !Active) yield break;
        var casts = rule.Component switch
        {
            "EchoedSerenade" => DaryaEchoes.Visible(),
            "Hydrofall" => daryaHydro,
            "SunkenTreasure" => daryaTreasure.Count == 0 ? [] : daryaTreasure.Where(c => c.Activation == daryaTreasure[0].Activation),
            "NearFarTide" => daryaTides.Take(1),
            "AquaSpear" => daryaSpears,
            _ => Enumerable.Empty<BozjaCast>(),
        };
        foreach (var cast in casts) yield return new(cast, false);
        if (rule.Component == "CeaselessCurrent")
            foreach (var aoe in merchantsExaViews) yield return aoe;
        if (rule.Component == "SirenSphere")
            foreach (var actor in DaryaSpheres())
                yield return new(new(-actor.BirthOrder, rule, actor, actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, default)
                    { ShapeOverride = new BozjaCapsuleTemplate(2, 3) }, false);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> DaryaMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantDarya || !Active) yield break;
        if (rule.Component == "AlluringOrder" && daryaMarch.TryGetValue(viewer.Actor.Id, out var march))
            foreach (var move in march.Movements(viewer.Actor.Position with { Y = 0 }, viewer.Actor.Rotation, Now)) yield return move;
        if (rule.Component != "BigWave") yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var cast in daryaWaves)
        {
            if (WindImmune(viewer, cast.Activation)) continue;
            var to = from + 36 * new Vector3((float)Math.Sin(cast.Rotation), 0, (float)Math.Cos(cast.Rotation));
            yield return (from, to, viewer.Actor.Rotation);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> DaryaHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsMerchantDarya || !Active) yield break;
        var moves = DaryaMovements(viewer, rule).ToArray();
        if (rule.Component == "AlluringOrder" && moves.Length > 0 && moves[^1].From != moves[^1].To && !Arena.Contains(moves[^1].To, 0))
            yield return new("Aim for safe spot!");
        if (rule.Component != "BigWave" || daryaWaves.Count == 0) yield break;
        var first = daryaWaves[0];
        var raw = viewer.Actor.Position + 36 * new Vector3((float)Math.Sin(first.Rotation), 0, (float)Math.Cos(first.Rotation));
        if (daryaBalls.Any(p => DistanceSquared(p, raw) <= 25) || moves.Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
    }

    private IEnumerable<BozjaZone> DaryaNavigation(BozjaRule rule)
    {
        if (!IsMerchantDarya || !Active) yield break;
        if (rule.Component == "BigWave")
        {
            if (daryaWaves.Count > 0)
            {
                var rotation = daryaWaves[0].Rotation;
                yield return new("darya/wave", rule.Component, daryaBallActivation,
                    new MerchantDaryaWaveTemplate(Center, 36 * new Vector3((float)Math.Sin(rotation), 0, (float)Math.Cos(rotation)), daryaBalls.ToArray()), Center, 0);
            }
            yield break;
        }
        if (rule.Component != "SirenSphere") yield break;
        foreach (var actor in DaryaSpheres())
        {
            float[] lengths = [1.5f, 3, 6, 9];
            DateTime[] times = [Now.AddSeconds(1.1d), Now.AddSeconds(3d), Now.AddSeconds(10d), DateTime.MaxValue];
            for (var i = 0; i < 4; ++i)
                yield return new($"darya/sphere/{actor.BirthOrder}/{i}", rule.Component, times[i],
                    new BozjaCapsuleTemplate(2, lengths[i]), actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation);
            yield return new($"darya/sphere/{actor.BirthOrder}/obstacle", rule.Component, default, new CircleTemplate(2),
                actor.Actor.Position with { Y = 0 }, 0, Obstacle: true);
        }
    }
}
