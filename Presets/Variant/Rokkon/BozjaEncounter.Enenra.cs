using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsEnenra => Definition.Key == "V25Enenra";
    internal bool HasEnenraDrawing => IsEnenra && Primary != null && !Completed;
    internal readonly List<(BozjaCast Cast, int Stage)> EnenraSequences = [];
    private readonly List<BozjaAoe> enenraSequenceViews = [];
    internal int EnenraStringCasts { get; private set; }
    private int enenraLastCount;
    private int enenraLastVersion;
    private DateTime enenraTetherActivation;
    private static readonly GeometryTemplate[] enenraShapes =
    [
        new CircleTemplate(6), new DonutTemplate(6, 12), new DonutTemplate(12, 18), new DonutTemplate(18, 24),
    ];

    private void ClearEnenra()
    {
        EnenraSequences.Clear();
        enenraSequenceViews.Clear();
        EnenraStringCasts = enenraLastCount = enenraLastVersion = 0;
        enenraTetherActivation = default;
    }

    private bool StartEnenra(BozjaActor actor, BozjaRule rule)
    {
        if (!IsEnenra) return false;
        if (rule.Component == "ArenaChange")
        {
            if (SampleRadius > 20)
            {
                Casts.RemoveAll(c => c.Rule == rule);
                Casts.Add(new(++serial, rule, actor, Center, 0, Activation(actor, 2.9d)));
            }
            return true;
        }
        if (rule.Component == "IntoTheFire") return true;
        if (rule.Component != "StringRock") return false;
        if (actor.Cast!.ActionId == 32840)
            EnenraSequences.Add((new(++serial, rule, actor, actor.Cast.Location with { Y = 0 }, 0, Activation(actor)), 0));
        return true;
    }

    private bool FinishEnenra(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsEnenra) return false;
        if (rule.Component == "ArenaChange") return true;
        if (rule.Component == "IntoTheFire")
        {
            if (spell.ActionId == 32856)
            {
                var index = Casts.FindIndex(c => c.Rule == rule);
                if (index >= 0) Casts.RemoveAt(index);
            }
            return true;
        }
        if (rule.Component != "StringRock") return false;
        if (EnenraSequences.Count == 0 || spell.ActionId is < 32840 or > 32843) return true;
        var stage = (int)spell.ActionId - 32840;
        ++EnenraStringCasts;
        var point = spell.Location;
        var first = EnenraSequences.FindIndex(s => s.Stage == stage
            && MathF.Abs(s.Cast.Origin.X - point.X) <= 1 && MathF.Abs(s.Cast.Origin.Z - point.Z) <= 1);
        if (first >= 0)
        {
            if (stage == 3) EnenraSequences.RemoveAt(first);
            else EnenraSequences[first] = (EnenraSequences[first].Cast with { Activation = Now.AddSeconds(2d) }, stage + 1);
        }
        return true;
    }

    private void UpdateEnenra()
    {
        if (!IsEnenra || !Active || enenraLastCount == EnenraSequences.Count && enenraLastVersion == EnenraStringCasts) return;
        enenraLastCount = EnenraSequences.Count;
        enenraLastVersion = EnenraStringCasts;
        enenraSequenceViews.Clear();
        foreach (var sequence in EnenraSequences)
            enenraSequenceViews.Add(new(sequence.Cast with { ShapeOverride = enenraShapes[sequence.Stage] }, false));
    }

    private IEnumerable<BozjaAoe> EnenraVisible(BozjaRule rule)
        => IsEnenra && rule.Component == "StringRock" ? enenraSequenceViews : [];

    private void EnenraMap(byte index, uint state)
    {
        if (!IsEnenra || !Active || index != 0x28 || state != 0x00020001) return;
        Arena = new CircleGeometry(Center, 20);
        Casts.RemoveAll(c => c.Rule.Component == "ArenaChange");
    }

    private void EnenraAnimation(ulong source, uint state)
    {
        if (!IsEnenra || !Active || state != 0x00010002 || !Actors.TryGetValue(source, out var actor)) return;
        var rotation = actor.Actor.Rotation;
        var (offsetAngle, distance, facing) = actor.Actor.Oid switch
        {
            0x1EB88F => (rotation - MathF.PI / 4, 15.556349f, rotation + MathF.PI / 2),
            0x1EB890 => (rotation + MathF.PI / 4, 15.556349f, rotation - MathF.PI / 2),
            0x1EB891 => (rotation, 22f, rotation + MathF.PI),
            _ => (0f, 0f, 0f),
        };
        if (distance == 0) return;
        var point = actor.Actor.Position + distance * new Vector3((float)Math.Sin(offsetAngle), 0, (float)Math.Cos(offsetAngle));
        point = DungeonEncounter.QuantizedDungeonPosition(new(MathF.Round(point.X), 0, MathF.Round(point.Z)));
        Casts.Add(new(++serial, Definition.Rules[5], actor, point, facing, Now.AddSeconds(16.6d)));
    }

    private void EnenraTether(BozjaActor actor, (uint Id, ulong Target) tether, bool remove)
    {
        if (!IsEnenra || !Active || tether.Id != 17 || !Actors.TryGetValue(tether.Target, out var other)) return;
        static bool Player(BozjaActor a) => a.Actor.Kind == 1 || a.Actor.Kind == 2 && a.Actor.SubKind == 9;
        var player = Player(actor) ? actor : other;
        var enemy = Player(actor) ? other : actor;
        if (!Player(player) || Player(enemy)) return;
        var rule = Definition.Rules[1];
        if (remove)
        {
            var index = SeekerBaits.FindIndex(b => b.Rule == rule && b.Source.Actor.Id == enemy.Actor.Id && b.Target.Actor.Id == player.Actor.Id);
            if (index >= 0) SeekerBaits.RemoveAt(index);
        }
        else
        {
            if (enenraTetherActivation == default) enenraTetherActivation = Now;
            SeekerBaits.Add(new(++serial, rule, enemy, player, 0, enenraTetherActivation));
        }
    }

    private IEnumerable<BozjaZone> EnenraNavigation(BozjaRule rule)
    {
        if (!IsEnenra) yield break;
        foreach (var aoe in EnenraVisible(rule))
            yield return new($"enenra/string/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, 0);
        if (rule.Component == "ClearingSmoke" && Casts.FirstOrDefault(c => c.Rule == rule) is { } kb
            && Casts.Any(c => c.Rule.Component == "Smoldering"))
            yield return new("enenra/clearing", rule.Component, kb.Activation, null, Center, 0, Join: [Center], JoinRadius: 4);
    }

    internal IEnumerable<BozjaActor> EnenraDrawEnemies()
    {
        if (!HasEnenraDrawing) yield break;
        if (Primary != null) yield return Primary;
        foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == 0x3EAE)) yield return actor;
    }

    internal IEnumerable<(int Slot, BozjaActor Actor)> EnenraPriorityPlayers(BozjaActor viewer)
    {
        if (!IsEnenra || !Active) yield break;
        foreach (var member in Party)
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            if (SeekerBaits.Any(b => b.Rule.Component == "PipeCleaner" && !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor))
                || Casts.Any(c => c.Rule.Component == "Snuff" && !c.Source.Actor.Dead && ReferenceEquals(c.Target, actor)))
                yield return (member.Slot, actor);
        }
    }
}
