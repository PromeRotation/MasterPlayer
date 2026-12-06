using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsForkedNormalNecrophobia => Definition.Key == "FTMN3Necrophobia";
    internal bool HasForkedNormalDrawing => IsForkedNormalNecrophobia && Primary != null;
    private CrescentValidatedAoes forkedNormalAoes = new();
    private readonly List<SuperiorFlightAoe> forkedNormalTreads = [];
    private readonly Dictionary<SuperiorFlightAoe, BozjaCast> forkedNormalViews = [];

    private void ClearForkedNormal()
    {
        forkedNormalAoes = new();
        forkedNormalTreads.Clear();
        forkedNormalViews.Clear();
    }

    private bool StartForkedNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsForkedNormalNecrophobia) return false;
        var cast = actor.Cast!;
        if (rule.Component == "NecrophobiaAOEs" && ForkedNormalNecrophobiaCatalog.Shape(cast.ActionId) is { } shape)
            forkedNormalAoes.Start(cast.ActionId, actor.Actor.Id, shape, actor.Actor.Position,
                cast.Rotation ?? 0, Activation(actor), cast.EffectSeen, Now);
        if (rule.Component == "DarkCurrentTreadPreview" && cast.ActionId == 47477 && !cast.EffectSeen)
        {
            forkedNormalTreads.Clear();
            var point = Primary!.Actor.Position with { Y = 0 };
            var rotation = cast.Rotation ?? 0;
            var activation = Activation(actor);
            var (sin, cos) = Math.SinCos(rotation + MathF.PI / 2);
            var side = new Vector3((float)sin, 0, (float)cos);
            forkedNormalTreads.Add(new(ForkedNormalNecrophobiaCatalog.Tread, point, rotation, activation));
            for (var wave = 0; wave < 2; ++wave)
            {
                var clock = Activation(actor, 2.1d + wave * 2.1d);
                var offset = 10f * (wave + 1);
                forkedNormalTreads.Add(new(ForkedNormalNecrophobiaCatalog.Tread, point + side * offset, rotation, clock));
                forkedNormalTreads.Add(new(ForkedNormalNecrophobiaCatalog.Tread, point - side * offset, rotation, clock));
            }
            forkedNormalTreads.Sort((a,b) => a.Activation.CompareTo(b.Activation));
        }
        return true;
    }

    private bool FinishForkedNormal(BozjaActor actor, BozjaRule rule, uint action)
    {
        if (!IsForkedNormalNecrophobia) return false;
        if (rule.Component == "NecrophobiaAOEs" && rule.Actions.Contains(action))
            forkedNormalAoes.Finish(action, actor.Actor.Id, Activation(actor), actor.Cast!.EffectSeen, Now);
        return true;
    }

    private void ForkedNormalEffect(BozjaActor actor, uint action, uint sequence)
    {
        if (!IsForkedNormalNecrophobia) return;
        if (ForkedNormalNecrophobiaCatalog.Shape(action) != null)
            forkedNormalAoes.Effect(action, actor.Actor.Id, sequence, Now);
        if (action is 47477 or 47478 && forkedNormalTreads.Count != 0)
            forkedNormalTreads.RemoveAll(a => a.Activation <= Now.AddSeconds(1.25d));
    }

    private void ForkedNormalDeath(ulong id)
    {
        if (IsForkedNormalNecrophobia) forkedNormalAoes.RemoveActor(id);
    }

    private void UpdateForkedNormal()
    {
        if (!IsForkedNormalNecrophobia) return;
        forkedNormalAoes.Prune(Now);
        forkedNormalTreads.RemoveAll(a => Now > a.Activation.AddSeconds(1d));
    }

    private IEnumerable<BozjaAoe> ForkedNormalVisible(BozjaRule rule)
    {
        if (!IsForkedNormalNecrophobia) yield break;
        UpdateForkedNormal();
        IEnumerable<SuperiorFlightAoe> aoes = rule.Component switch
        {
            "NecrophobiaAOEs" => forkedNormalAoes.Visible(Now, double.PositiveInfinity),
            "DarkCurrentTreadPreview" => forkedNormalTreads,
            _ => [],
        };
        var first = forkedNormalTreads.Count == 0 ? DateTime.MaxValue : forkedNormalTreads[0].Activation;
        foreach (var aoe in aoes)
        {
            if (!forkedNormalViews.TryGetValue(aoe, out var cast))
                forkedNormalViews.Add(aoe, cast = new(++serial, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation)
                    { ShapeOverride = aoe.Shape });
            var tread = rule.Component == "DarkCurrentTreadPreview";
            var risky = !tread || aoe.Activation <= first.AddSeconds(.5d);
            yield return new(cast, tread && risky, risky);
        }
    }
}
